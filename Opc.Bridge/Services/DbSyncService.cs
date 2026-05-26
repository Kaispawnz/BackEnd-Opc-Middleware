using Newtonsoft.Json;
using Opc.Bridge.Helpers;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace Opc.Bridge.Services
{
    public class DbSyncService
    {
        private readonly string _connectionString;

        public DbSyncService()
        {
            _connectionString = IniHelper.GetValue("ConnectionString");
            if (string.IsNullOrEmpty(_connectionString))
            {
                throw new Exception("Database ConnectionString is not configured in config.ini.");
            }

            SyncDevicesFromOpcConfig();
        }

        public void SyncDevicesFromOpcConfig()
        {
            string mdbPath = @"C:\ProgramData\MELSOFT\MX OPC Server\MXConfigurator.mdb";
            if (!System.IO.File.Exists(mdbPath))
            {
                LogHelper.LogDebug($"[DbSync] MXConfigurator.mdb not found at {mdbPath}");
                return;
            }

            try
            {
                // Access Jet OLEDB connection string (requires running in 32-bit process)
                string connStr = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={mdbPath};";
                var devices = new List<(string Name, string DisplayName, string IpAddress)>();

                using (var accessConn = new System.Data.OleDb.OleDbConnection(connStr))
                {
                    accessConn.Open();
                    string query = "SELECT Name, PRM_Comment, PRM_HostAddress FROM MX_Channel_Devices WHERE Enable <> 0";
                    using (var cmd = new System.Data.OleDb.OleDbCommand(query, accessConn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string name = reader["Name"]?.ToString() ?? "";
                            string comment = reader["PRM_Comment"]?.ToString() ?? "";
                            string hostAddress = reader["PRM_HostAddress"]?.ToString() ?? "";

                            if (!string.IsNullOrEmpty(name))
                            {
                                devices.Add((name, comment, hostAddress));
                            }
                        }
                    }
                }

                // Sync to SQL Server
                using (var sqlConn = new SqlConnection(_connectionString))
                {
                    sqlConn.Open();
                    foreach (var dev in devices)
                    {
                        // UPDATE เฉพาะ device ที่มีอยู่แล้วในตาราง (whitelist จาก Seed SQL)
                        // ไม่ INSERT device ใหม่ เพื่อป้องกัน device จาก MX Configurator โผล่เกิน
                        string sql = @"
                            UPDATE opc.opc_devices
                            SET display_name = @DisplayName,
                                ip_address   = @IpAddress
                            WHERE device_name = @DeviceName;";

                        using (var cmd = new SqlCommand(sql, sqlConn))
                        {
                            cmd.Parameters.AddWithValue("@DeviceName", dev.Name);
                            cmd.Parameters.AddWithValue("@DisplayName", string.IsNullOrEmpty(dev.DisplayName) ? dev.Name : dev.DisplayName);
                            cmd.Parameters.AddWithValue("@IpAddress", string.IsNullOrEmpty(dev.IpAddress) || dev.IpAddress == "0.0.0.0" ? DBNull.Value : (object)dev.IpAddress);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                LogHelper.LogDebug($"[DbSync] Successfully synced {devices.Count} devices from MXConfigurator.mdb");
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[DbSync] SyncDevicesFromOpcConfig failed: {ex.Message}");
            }
        }

        public HashSet<string> GetActiveDeviceNames()
        {
            var devices = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "SELECT device_name FROM opc.opc_devices";
                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string name = reader.GetString(0);
                            if (!string.IsNullOrEmpty(name))
                            {
                                devices.Add(name);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[DbSync] GetActiveDeviceNames failed: {ex.Message}");
            }
            return devices;
        }

        public void UpdateTagCache(string tag, object? value, string quality, DateTime timestamp)
        {
            try
            {
                string jsonValue = value != null ? JsonConvert.SerializeObject(value) : "null";
                string deviceName = DeviceHelper.GetDeviceName(tag);

                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // If it is a connection status tag, update the master device table
                    if (tag.EndsWith("_Connected", StringComparison.OrdinalIgnoreCase) || tag.Contains("_Connected"))
                    {
                        UpdateDeviceOnlineStatus(conn, deviceName, value, timestamp);
                    }

                    string query = @"
                        MERGE opc.opc_tag_cache AS target
                        USING (SELECT @Tag AS tag) AS source
                        ON (target.tag = source.tag)
                        WHEN MATCHED THEN
                            UPDATE SET device_name = @DeviceName, value = @Value, quality = @Quality, timestamp = @Timestamp
                        WHEN NOT MATCHED THEN
                            INSERT (tag, device_name, value, quality, timestamp)
                            VALUES (@Tag, @DeviceName, @Value, @Quality, @Timestamp);";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Tag", tag);
                        cmd.Parameters.AddWithValue("@DeviceName", deviceName);
                        cmd.Parameters.AddWithValue("@Value", jsonValue);
                        cmd.Parameters.AddWithValue("@Quality", quality ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Timestamp", timestamp);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[DbSync] UpdateTagCache error for {tag}: {ex.Message}");
            }
        }

        private void UpdateDeviceOnlineStatus(SqlConnection conn, string deviceName, object? value, DateTime timestamp)
        {
            try
            {
                bool isOnline = false;
                if (value != null)
                {
                    if (value is bool b) isOnline = b;
                    else if (int.TryParse(value.ToString(), out int val)) isOnline = val != 0;
                }

                string query = @"
                    UPDATE opc.opc_devices 
                    SET is_online = @IsOnline, 
                        last_seen = @LastSeen 
                    WHERE device_name = @DeviceName;";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@DeviceName", deviceName);
                    cmd.Parameters.AddWithValue("@IsOnline", isOnline);
                    cmd.Parameters.AddWithValue("@LastSeen", timestamp);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[DbSync] UpdateDeviceOnlineStatus error for {deviceName}: {ex.Message}");
            }
        }

        private void UpdateDeviceIpAddress(SqlConnection conn, string deviceName, string? ipAddress)
        {
            try
            {
                string query = @"
                    UPDATE opc.opc_devices 
                    SET ip_address = @IpAddress 
                    WHERE device_name = @DeviceName;";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@DeviceName", deviceName);
                    cmd.Parameters.AddWithValue("@IpAddress", (object?)ipAddress ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[DbSync] UpdateDeviceIpAddress error for {deviceName}: {ex.Message}");
            }
        }

        public void InsertEvent(string tag, object? value, DateTime timestamp)
        {
            try
            {
                string jsonValue = value != null ? JsonConvert.SerializeObject(value) : "null";
                string deviceName = DeviceHelper.GetDeviceName(tag);

                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        INSERT INTO opc.opc_event_queue (tag, device_name, value, timestamp, is_processed)
                        VALUES (@Tag, @DeviceName, @Value, @Timestamp, 0);";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Tag", tag);
                        cmd.Parameters.AddWithValue("@DeviceName", deviceName);
                        cmd.Parameters.AddWithValue("@Value", jsonValue);
                        cmd.Parameters.AddWithValue("@Timestamp", timestamp);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[DbSync] InsertEvent error for {tag}: {ex.Message}");
            }
        }

        public List<OpcCommandDto> GetPendingCommands()
        {
            var list = new List<OpcCommandDto>();
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT command_id, tag, value 
                        FROM opc.opc_command_queue 
                        WHERE status = 'Pending'
                        ORDER BY command_id ASC;";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new OpcCommandDto
                            {
                                CommandId = reader.GetInt64(0),
                                Tag = reader.GetString(1),
                                ValueJson = reader.IsDBNull(2) ? null : reader.GetString(2)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[DbSync] GetPendingCommands error: {ex.Message}");
            }
            return list;
        }

        public void UpdateCommandStatus(long commandId, string status, string? errorMessage = null)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        UPDATE opc.opc_command_queue 
                        SET status = @Status, 
                            processed_timestamp = @ProcessedTimestamp,
                            error_message = @ErrorMessage
                        WHERE command_id = @CommandId;";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CommandId", commandId);
                        cmd.Parameters.AddWithValue("@Status", status);
                        cmd.Parameters.AddWithValue("@ProcessedTimestamp", DateTime.Now);
                        cmd.Parameters.AddWithValue("@ErrorMessage", (object?)errorMessage ?? DBNull.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[DbSync] UpdateCommandStatus error for Command {commandId}: {ex.Message}");
            }
        }
    }

    public class OpcCommandDto
    {
        public long CommandId { get; set; }
        public string Tag { get; set; } = string.Empty;
        public string? ValueJson { get; set; }
    }
}
