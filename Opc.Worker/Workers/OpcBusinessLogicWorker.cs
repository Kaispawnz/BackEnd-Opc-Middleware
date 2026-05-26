using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Opc.Worker.Data;
using Opc.Worker.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Opc.Worker.Workers
{
    public class OpcBusinessLogicWorker : BackgroundService
    {
        private readonly ILogger<OpcBusinessLogicWorker> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _configuration;
        private static readonly HttpClient _httpClient = new HttpClient();

        public OpcBusinessLogicWorker(ILogger<OpcBusinessLogicWorker> logger, IServiceProvider serviceProvider, IConfiguration configuration)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("[Worker] OpcBusinessLogicWorker started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessOpcEventsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[Worker] Error processing OPC events.");
                }

                try
                {
                    await ProcessUserCommandsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[Worker] Error processing User commands.");
                }

                await Task.Delay(200, stoppingToken); // Check every 200ms
            }

            _logger.LogInformation("[Worker] OpcBusinessLogicWorker stopping.");
        }

        private async Task ProcessOpcEventsAsync(CancellationToken stoppingToken)
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<OpcWorkerDbContext>();

                // Get unprocessed events (excluding those pending user confirmation)
                var events = await db.EventQueues
                    .Where(e => !e.IsProcessed && !e.IsPendingConfirm)
                    .OrderBy(e => e.EventId)
                    .Take(50)
                    .ToListAsync(stoppingToken);

                foreach (var ev in events)
                {
                    if (stoppingToken.IsCancellationRequested) break;

                    _logger.LogInformation($"[Worker] Processing event: Tag={ev.Tag}, Value={ev.Value}");

                    try
                    {
                        string cleanVal = ev.Value?.Trim('"') ?? string.Empty;

                        // ----------------------------------------------------
                        // JobStatus Alert Check (JobStatus == 2101 & Mode == 2)
                        // ----------------------------------------------------
                        if (ev.Tag.Contains("JobStatus") && cleanVal == "2101")
                        {
                            string modeTag = $"{ev.DeviceName}.Plc.Data.Mode";
                            var modeCache = await db.TagCaches.FirstOrDefaultAsync(c => c.Tag == modeTag, stoppingToken);
                            string cleanMode = modeCache?.Value?.Trim('"') ?? string.Empty;

                            if (cleanMode == "2")
                            {
                                _logger.LogInformation($"[Worker] JobStatus 2101 & Mode 2 detected for {ev.DeviceName}. Triggering alert.");
                                ev.IsPendingConfirm = true;

                                // Call ApiGateway Alert endpoint
                                var apiBase = _configuration["ApiGateway:BaseUrl"] ?? "http://localhost:5245";
                                try
                                {
                                    var alertData = new
                                    {
                                        EventId = ev.EventId,
                                        DeviceName = ev.DeviceName,
                                        Tag = ev.Tag,
                                        Value = cleanVal,
                                        Timestamp = ev.Timestamp
                                    };
                                    var json = JsonConvert.SerializeObject(alertData);
                                    var content = new StringContent(json, Encoding.UTF8, "application/json");
                                    var response = await _httpClient.PostAsync($"{apiBase}/api/opc/alert", content, stoppingToken);
                                    if (!response.IsSuccessStatusCode)
                                    {
                                        _logger.LogError($"[Worker] Failed to trigger alert on Gateway: {response.StatusCode}");
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogError(ex, "[Worker] Exception calling Gateway Alert endpoint");
                                }

                                continue; // Skip setting IsProcessed = true, let it stay pending confirmation
                            }
                            else
                            {
                                _logger.LogInformation($"[Worker] JobStatus 2101 detected for {ev.DeviceName} but Mode is {cleanMode} (not 2). Skipping.");
                                ev.IsProcessed = true;
                            }
                        }
                        // ----------------------------------------------------
                        // DEMO BUSINESS LOGIC (E.g. Handshake Process)
                        // ----------------------------------------------------
                        else if (ev.Tag.Contains("Memory5.WcsReadFromPlc") && cleanVal == "1")
                        {
                            _logger.LogInformation("[Worker] Detected Handshake Request from PLC!");

                            // 1. Read parameters of the request from tag cache
                            string barcodeTag = ev.Tag.Replace("WcsReadFromPlc", "Barcode");
                            var barcodeCache = await db.TagCaches.FirstOrDefaultAsync(c => c.Tag == barcodeTag, stoppingToken);
                            string barcode = barcodeCache?.Value ?? string.Empty;
                            _logger.LogInformation($"[Worker] Read Barcode: {barcode}");

                            // 2. Perform business logic (e.g. check station routing in DB)

                            // 3. Write command back to PLC (e.g. Route station code = 101)
                            string routeTag = ev.Tag.Replace("WcsReadFromPlc", "WcsRouteCode");
                            db.CommandQueues.Add(new OpcCommandQueue
                            {
                                Tag = routeTag,
                                DeviceName = ev.DeviceName,
                                Value = JsonConvert.SerializeObject(101),
                                Status = "Pending",
                                CreatedTimestamp = DateTime.Now
                            });

                            // 4. Set write trigger (e.g. WcsWriteToPlc = 1)
                            string writeTriggerTag = ev.Tag.Replace("WcsReadFromPlc", "WcsWriteToPlc");
                            db.CommandQueues.Add(new OpcCommandQueue
                            {
                                Tag = writeTriggerTag,
                                DeviceName = ev.DeviceName,
                                Value = JsonConvert.SerializeObject(1),
                                Status = "Pending",
                                CreatedTimestamp = DateTime.Now
                            });

                            ev.IsProcessed = true;
                        }
                        else
                        {
                            // Mark other events as processed immediately
                            ev.IsProcessed = true;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"[Worker] Failed to process event {ev.EventId} for {ev.Tag}");
                    }
                }

                // ----------------------------------------------------
                // STALE CONFIRMATION CHECK & AUTO-CANCEL
                // ----------------------------------------------------
                var pendingConfirms = await db.EventQueues
                    .Where(e => !e.IsProcessed && e.IsPendingConfirm)
                    .ToListAsync(stoppingToken);

                foreach (var pc in pendingConfirms)
                {
                    if (stoppingToken.IsCancellationRequested) break;

                    string jobStatusTag = pc.Tag;
                    string modeTag = $"{pc.DeviceName}.Plc.Data.Mode";

                    var jobStatusCache = await db.TagCaches.FirstOrDefaultAsync(c => c.Tag == jobStatusTag, stoppingToken);
                    var modeCache = await db.TagCaches.FirstOrDefaultAsync(c => c.Tag == modeTag, stoppingToken);

                    string curJobStatus = jobStatusCache?.Value?.Trim('"') ?? string.Empty;
                    string curMode = modeCache?.Value?.Trim('"') ?? string.Empty;

                    if (curJobStatus != "2101" || curMode != "2")
                    {
                        _logger.LogInformation($"[Worker] Auto-cancelling stale event {pc.EventId} for {pc.DeviceName}. Current JobStatus={curJobStatus}, Mode={curMode}");
                        pc.IsProcessed = true;
                        pc.IsPendingConfirm = false;

                        // Notify ApiGateway to cancel alert on Web UI
                        var apiBase = _configuration["ApiGateway:BaseUrl"] ?? "http://localhost:5245";
                        try
                        {
                            var cancelData = new
                            {
                                EventId = pc.EventId,
                                DeviceName = pc.DeviceName
                            };
                            var json = JsonConvert.SerializeObject(cancelData);
                            var content = new StringContent(json, Encoding.UTF8, "application/json");
                            var response = await _httpClient.PostAsync($"{apiBase}/api/opc/alert-cancel", content, stoppingToken);
                            if (!response.IsSuccessStatusCode)
                            {
                                _logger.LogError($"[Worker] Failed to post alert-cancel to Gateway: {response.StatusCode}");
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "[Worker] Exception calling Gateway alert-cancel endpoint");
                        }
                    }
                }

                if (events.Count > 0 || pendingConfirms.Count > 0)
                {
                    await db.SaveChangesAsync(stoppingToken);
                }
            }
        }

        private async Task ProcessUserCommandsAsync(CancellationToken stoppingToken)
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<OpcWorkerDbContext>();

                // Get pending user commands
                var pending = await db.UserCommands
                    .Where(c => c.Status == "Pending")
                    .OrderBy(c => c.CommandId)
                    .Take(50)
                    .ToListAsync(stoppingToken);

                foreach (var cmd in pending)
                {
                    if (stoppingToken.IsCancellationRequested) break;

                    _logger.LogInformation($"[Worker] Processing User Command {cmd.CommandId} for device {cmd.DeviceName}");

                    cmd.Status = "Processing";
                    await db.SaveChangesAsync(stoppingToken); // Update status early to prevent duplicate processing

                    try
                    {
                        // Fetch device to resolve device_type
                        var device = await db.Devices.FirstOrDefaultAsync(d => d.DeviceName == cmd.DeviceName, stoppingToken);
                        if (device == null || string.IsNullOrEmpty(device.DeviceType))
                        {
                            throw new Exception($"Device '{cmd.DeviceName}' not found or does not have a DeviceType configured.");
                        }

                        // Load mappings for this device_type
                        var mappings = await db.TagMappings
                            .Where(m => m.DeviceType == device.DeviceType)
                            .ToListAsync(stoppingToken);

                        if (mappings.Count == 0)
                        {
                            throw new Exception($"No tag mappings found for DeviceType '{device.DeviceType}'.");
                        }

                        // Parse payload
                        var payload = JsonConvert.DeserializeObject<Dictionary<string, object?>>(cmd.PayloadJson);
                        if (payload == null || payload.Count == 0)
                        {
                            throw new Exception("Payload is empty or invalid JSON.");
                        }

                        // Sort keys to ensure triggers (e.g. WriteTrigger, Command, or tags ending with WriteToPlc) are written last
                        var sortedKeys = payload.Keys
                            .OrderBy(k => k.Equals("WriteTrigger", StringComparison.OrdinalIgnoreCase) || 
                                           k.Equals("Command", StringComparison.OrdinalIgnoreCase) ||
                                           k.EndsWith("WriteToPlc", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                            .ToList();

                        foreach (var key in sortedKeys)
                        {
                            var mapping = mappings.FirstOrDefault(m => m.LogicalKey.Equals(key, StringComparison.OrdinalIgnoreCase));
                            if (mapping == null)
                            {
                                _logger.LogWarning($"[Worker] Key '{key}' not found in mappings for DeviceType '{device.DeviceType}'. Skipping.");
                                continue;
                            }

                            var value = payload[key];
                            string tagPath = $"{cmd.DeviceName}{mapping.TagSuffix}";

                            _logger.LogInformation($"[Worker] Mapping logical key '{key}' to tag '{tagPath}' with value '{value ?? "null"}'");

                            db.CommandQueues.Add(new OpcCommandQueue
                            {
                                Tag = tagPath,
                                DeviceName = cmd.DeviceName,
                                Value = value != null ? JsonConvert.SerializeObject(value) : "null",
                                Status = "Pending",
                                CreatedTimestamp = DateTime.Now
                            });
                        }

                        cmd.Status = "Completed";
                        cmd.ProcessedTimestamp = DateTime.Now;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"[Worker] Failed to process user command {cmd.CommandId}");
                        cmd.Status = "Failed";
                        cmd.ProcessedTimestamp = DateTime.Now;
                        cmd.ErrorMessage = ex.Message;
                    }

                    await db.SaveChangesAsync(stoppingToken);
                }
            }
        }
    }
}
