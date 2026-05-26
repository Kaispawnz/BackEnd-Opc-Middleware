using Opc.Bridge.Helpers;
using SharedModels;
using System;
using System.Collections.Generic;
using System.Linq;
using TitaniumAS.Opc.Client.Common;
using TitaniumAS.Opc.Client.Da;

namespace Opc.Bridge.Services
{
    public class OpcClientManager
    {
        private OpcDaServer? _server;

        public bool IsConnected => _server != null && _server.IsConnected;

        public bool IsOpcConnected()
        {
            return _server != null && _server.IsConnected;
        }

        public void Connect(string progId)
        {
            if (IsConnected) return;

            Uri url = UrlBuilder.Build(progId);
            _server = new OpcDaServer(url);
            _server.Connect();

            LogHelper.LogDebug($"[Client] ProgId Connected");
        }

        public void Disconnect()
        {
            if (!IsConnected || _server == null) return;

            _server.Disconnect();
            LogHelper.LogDebug("[Client] ProgId Disconnected");
        }

        public OpcReadResult ReadItemDetail(string tag)
        {
            if (!IsConnected || _server == null)
                throw new Exception("OPC is not connected.");

            OpcDaGroup group = _server.AddGroup("ReadGroup");
            group.IsActive = true;

            var def = new OpcDaItemDefinition
            {
                ItemId = tag,
                IsActive = true
            };

            var results = group.AddItems(new[] { def });

            if (results[0].Error.Failed)
            {
                _server.RemoveGroup(group);
                throw new Exception("AddItems failed: " + results[0].Error);
            }

            OpcDaItemValue[] values = group.Read(group.Items, OpcDaDataSource.Device);

            if (values[0].Error.Failed)
            {
                _server.RemoveGroup(group);
                throw new Exception("Read failed: " + values[0].Error);
            }

            var item = values[0];

            var result = new OpcReadResult
            {
                Tag = tag,
                Value = item.Value,
                Quality = item.Quality.ToString(),
                Timestamp = item.Timestamp.LocalDateTime,
                Datatype = item.Value?.GetType().Name
            };

            _server.RemoveGroup(group);

            return result;
        }

        public object ReadItem(string tag)
        {
            if (!IsConnected || _server == null)
                throw new Exception("OPC is not connected.");

            OpcDaGroup group = _server.AddGroup("ReadGroup");
            group.IsActive = true;

            OpcDaItemDefinition def = new OpcDaItemDefinition
            {
                ItemId = tag,
                IsActive = true
            };

            OpcDaItemResult[] results = group.AddItems(new[] { def });

            if (results[0].Error.Failed)
            {
                _server.RemoveGroup(group);
                throw new Exception("AddItems failed: " + results[0].Error);
            }

            OpcDaItemValue[] values = group.Read(group.Items, OpcDaDataSource.Device);

            if (values[0].Error.Failed)
            {
                _server.RemoveGroup(group);
                throw new Exception("Read failed: " + values[0].Error);
            }

            object val = values[0].Value;

            _server.RemoveGroup(group);

            return val;
        }

        public OpcWriteResult WriteItemDetail(string tag, object value)
        {
            if (!IsConnected || _server == null)
                throw new Exception("OPC is not connected.");

            OpcDaGroup group = _server.AddGroup("WriteGroup");
            group.IsActive = true;

            var def = new OpcDaItemDefinition
            {
                ItemId = tag,
                IsActive = true
            };

            var addResults = group.AddItems(new[] { def });

            if (addResults[0].Error.Failed)
            {
                _server.RemoveGroup(group);
                throw new Exception("AddItems failed: " + addResults[0].Error);
            }

            OpcDaItem item = group.Items[0];

            var oldValueRead = group.Read(group.Items, OpcDaDataSource.Device)[0];
            var oldValue = oldValueRead.Value;
            var type = oldValue?.GetType();

            if (type == null)
            {
                _server.RemoveGroup(group);
                throw new Exception("Cannot detect OPC data type.");
            }

            object convertedValue = Convert.ChangeType(value, type);

            HRESULT[] writeResults = group.Write(new[] { item }, new[] { convertedValue });

            if (writeResults[0].Failed)
            {
                _server.RemoveGroup(group);
                throw new Exception("Write failed: " + writeResults[0]);
            }

            var newValueRead = group.Read(group.Items, OpcDaDataSource.Device)[0];

            var result = new OpcWriteResult
            {
                Tag = tag,
                ValueWritten = convertedValue,
                OldValue = oldValue,
                NewValue = newValueRead.Value,
                Quality = newValueRead.Quality.ToString(),
                Timestamp = newValueRead.Timestamp.LocalDateTime,
                Datatype = convertedValue.GetType().Name
            };

            _server.RemoveGroup(group);
            return result;
        }

        public void WriteItem(string tag, object? value)
        {
            if (!IsConnected || _server == null)
                throw new Exception("OPC is not connected.");

            OpcDaGroup group = _server.AddGroup("WriteGroup");
            group.IsActive = true;

            OpcDaItemDefinition def = new OpcDaItemDefinition
            {
                ItemId = tag,
                IsActive = true
            };

            var results = group.AddItems(new[] { def });

            if (results[0].Error.Failed)
            {
                _server.RemoveGroup(group);
                throw new Exception("AddItems failed: " + results[0].Error);
            }

            OpcDaItem item = group.Items[0];

            var current = group.Read(group.Items, OpcDaDataSource.Device)[0];
            var type = current.Value?.GetType();

            if (type == null)
            {
                _server.RemoveGroup(group);
                throw new Exception("Cannot detect OPC data type.");
            }

            object? converted = value != null ? Convert.ChangeType(value, type) : null;

            HRESULT[] writeResults = group.Write(new[] { item }, new[] { converted });

            if (writeResults[0].Failed)
            {
                _server.RemoveGroup(group);
                throw new Exception("Write failed: " + writeResults[0]);
            }

            _server.RemoveGroup(group);
        }

        public List<OpcReadResult> ReadBatch(List<string> tags)
        {
            if (!IsConnected || _server == null)
                throw new Exception("OPC is not connected.");

            OpcDaGroup group = _server.AddGroup("ReadBatchGroup");
            group.IsActive = true;

            var defs = tags.Select(t => new OpcDaItemDefinition
            {
                ItemId = t,
                IsActive = true
            }).ToArray();

            var add = group.AddItems(defs);

            var items = group.Items;
            var values = group.Read(items, OpcDaDataSource.Device);

            var result = new List<OpcReadResult>();

            for (int i = 0; i < values.Length; i++)
            {
                result.Add(new OpcReadResult
                {
                    Tag = defs[i].ItemId,
                    Value = values[i].Value,
                    Quality = values[i].Quality.ToString(),
                    Timestamp = values[i].Timestamp.LocalDateTime,
                    Datatype = values[i].Value?.GetType().Name
                });
            }

            _server.RemoveGroup(group);
            return result;
        }

        public List<OpcWriteResult> WriteBatch(Dictionary<string, object> items)
        {
            if (!IsConnected || _server == null)
                throw new Exception("OPC is not connected.");

            OpcDaGroup group = _server.AddGroup("WriteBatchGroup");
            group.IsActive = true;

            var defs = items.Keys.Select(tag => new OpcDaItemDefinition
            {
                ItemId = tag,
                IsActive = true
            }).ToArray();

            var add = group.AddItems(defs);

            var opcItems = group.Items;
            var current = group.Read(opcItems, OpcDaDataSource.Device);

            object[] converted = new object[current.Length];

            for (int i = 0; i < current.Length; i++)
            {
                try
                {
                    var oldVal = current[i].Value;
                    var type = oldVal?.GetType();

                    if (type != null)
                    {
                        converted[i] = ConvertOpcValue(items[defs[i].ItemId], type);
                    }
                    else
                    {
                        converted[i] = items[defs[i].ItemId];
                    }
                }
                catch (Exception ex)
                {
                    LogHelper.LogError($"[BatchWrite Error] Conversion error for {defs[i].ItemId}: {ex.Message}");
                    converted[i] = items[defs[i].ItemId];
                }
            }

            var writeResults = group.Write(opcItems, converted);
            var output = new List<OpcWriteResult>();

            for (int i = 0; i < writeResults.Length; i++)
            {
                var newVal = group.Read(new[] { opcItems[i] }, OpcDaDataSource.Device)[0];

                output.Add(new OpcWriteResult
                {
                    Tag = defs[i].ItemId,
                    OldValue = current[i].Value,
                    ValueWritten = converted[i],
                    NewValue = newVal.Value,
                    Timestamp = newVal.Timestamp.LocalDateTime,
                    Quality = newVal.Quality.ToString()
                });
            }

            _server.RemoveGroup(group);
            return output;
        }

        private object? ConvertOpcValue(object input, Type canonicalType)
        {
            try
            {
                if (input is string s && string.IsNullOrWhiteSpace(s))
                {
                    if (canonicalType == typeof(short)) return (short)0;
                    if (canonicalType == typeof(int)) return (int)0;
                    if (canonicalType == typeof(long)) return (long)0;
                    if (canonicalType == typeof(float)) return 0.0f;
                    if (canonicalType == typeof(double)) return 0.0d;
                    if (canonicalType == typeof(bool)) return false;
                }

                if (canonicalType == typeof(string))
                    return input.ToString();

                if (canonicalType == typeof(short))
                    return Convert.ToInt16(input);

                if (canonicalType == typeof(int))
                    return Convert.ToInt32(input);

                if (canonicalType == typeof(long))
                    return Convert.ToInt64(input);

                if (canonicalType == typeof(bool))
                    return Convert.ToBoolean(input);

                if (canonicalType == typeof(float))
                    return Convert.ToSingle(input);

                if (canonicalType == typeof(double))
                    return Convert.ToDouble(input);

                return Convert.ChangeType(input, canonicalType);
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[ConvertOpcValue] Failed to convert '{input}' to {canonicalType.Name}. Returning default. Error: {ex.Message}");

                if (canonicalType == typeof(int)) return 0;
                if (canonicalType == typeof(short)) return (short)0;
                if (canonicalType == typeof(long)) return (long)0;
                if (canonicalType == typeof(float)) return 0.0f;
                if (canonicalType == typeof(double)) return 0.0d;
                if (canonicalType == typeof(decimal)) return 0m;
                if (canonicalType == typeof(bool)) return false;
                if (canonicalType == typeof(string)) return null;

                return null;
            }
        }

        public OpcDaServer? GetServer() => _server;
    }
}
