using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Opc.ApiGateway.Data;
using Opc.ApiGateway.Data.Entities;
using Opc.ApiGateway.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Opc.ApiGateway.Controllers
{
    [ApiController]
    [Route("api/device")]
    public class DeviceCommandController : ControllerBase
    {
        private readonly OpcGatewayDbContext _db;
        private readonly TagAliasService _alias;

        public DeviceCommandController(OpcGatewayDbContext db, TagAliasService alias)
        {
            _db = db;
            _alias = alias;
        }

        [HttpPost("command")]
        public async Task<IActionResult> SendCommand([FromBody] DeviceCommandRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.DeviceName))
            {
                return BadRequest(new { error = "DeviceName is required." });
            }

            if (request.Payload == null || request.Payload.Count == 0)
            {
                return BadRequest(new { error = "Payload cannot be empty." });
            }

            // Verify device exists
            var device = await _db.Devices.FirstOrDefaultAsync(d => d.DeviceName == request.DeviceName);
            if (device == null)
            {
                return NotFound(new { error = $"Device '{request.DeviceName}' not found in registered devices." });
            }

            try
            {
                // Serialize directly using Newtonsoft.Json since AddNewtonsoftJson() is configured in Program.cs
                string jsonPayload = JsonConvert.SerializeObject(request.Payload);
                
                var userCommand = new OpcUserCommand
                {
                    DeviceName = request.DeviceName,
                    PayloadJson = jsonPayload,
                    Status = "Pending",
                    CreatedTimestamp = DateTime.Now
                };

                _db.UserCommands.Add(userCommand);
                await _db.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    commandId = userCommand.CommandId,
                    deviceName = userCommand.DeviceName,
                    status = userCommand.Status
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Failed to register user command: {ex.Message}" });
            }
        }

        [HttpPost("confirm-event")]
        public async Task<IActionResult> ConfirmEvent([FromBody] ConfirmEventRequest request)
        {
            if (request == null || request.EventId <= 0 || string.IsNullOrWhiteSpace(request.DeviceName))
            {
                return BadRequest(new { error = "EventId and DeviceName are required." });
            }

            // Find event in database
            var ev = await _db.EventQueues.FirstOrDefaultAsync(e => e.EventId == request.EventId);
            if (ev == null)
            {
                return NotFound(new { error = $"Event ID {request.EventId} not found." });
            }

            if (ev.IsProcessed || !ev.IsPendingConfirm)
            {
                return BadRequest(new { error = "Event is already processed or is not pending confirmation." });
            }

            // Validate that current state from opc_tag_cache is STILL valid
            // Check JobStatus and Mode
            string jobStatusTag = ev.Tag;
            string modeTag = $"{request.DeviceName}.Plc.Data.Mode";

            var jobStatusCache = await _db.TagCaches.FirstOrDefaultAsync(c => c.Tag == jobStatusTag);
            var modeCache = await _db.TagCaches.FirstOrDefaultAsync(c => c.Tag == modeTag);

            string curJobStatus = jobStatusCache?.Value?.Trim('"') ?? string.Empty;
            string curMode = modeCache?.Value?.Trim('"') ?? string.Empty;

            if (curJobStatus != "2101" || curMode != "2")
            {
                // Reject confirmation since the machine state is stale!
                // Also update the database to reflect that it is no longer pending/valid
                ev.IsProcessed = true;
                ev.IsPendingConfirm = false;
                await _db.SaveChangesAsync();

                return BadRequest(new 
                { 
                    error = "Machine state has changed. Event is no longer valid for confirmation.", 
                    currentJobStatus = curJobStatus, 
                    currentMode = curMode 
                });
            }

            // Process WritePayload (if any)
            if (request.WritePayload != null && request.WritePayload.Count > 0)
            {
                try
                {
                    // Fetch device to resolve device_type
                    var device = await _db.Devices.FirstOrDefaultAsync(d => d.DeviceName == request.DeviceName);
                    if (device == null || string.IsNullOrEmpty(device.DeviceType))
                    {
                        return NotFound(new { error = $"Device '{request.DeviceName}' not found or does not have a DeviceType configured." });
                    }

                    // Load mappings for this device_type
                    var mappings = await _db.TagMappings
                        .Where(m => m.DeviceType == device.DeviceType)
                        .ToListAsync();

                    // Sort keys to ensure triggers (e.g. WriteTrigger, Command, or tags ending with WriteToPlc) are written last
                    var sortedKeys = new List<string>(request.WritePayload.Keys);
                    sortedKeys = sortedKeys
                        .OrderBy(k => k.Equals("WriteTrigger", System.StringComparison.OrdinalIgnoreCase) || 
                                       k.Equals("Command", System.StringComparison.OrdinalIgnoreCase) ||
                                       k.EndsWith("WriteToPlc", System.StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                        .ToList();

                    foreach (var key in sortedKeys)
                    {
                        string physicalTagPath;
                        var mapping = mappings.FirstOrDefault(m => m.LogicalKey.Equals(key, System.StringComparison.OrdinalIgnoreCase));
                        if (mapping != null)
                        {
                            physicalTagPath = $"{request.DeviceName}{mapping.TagSuffix}";
                        }
                        else
                        {
                            // Fallback to TagAliasService
                            physicalTagPath = _alias.ResolveAlias(request.DeviceName, key);
                        }

                        var val = request.WritePayload[key];
                        string jsonVal = val != null ? JsonConvert.SerializeObject(val) : "null";

                        _db.CommandQueues.Add(new OpcCommandQueue
                        {
                            Tag = physicalTagPath,
                            DeviceName = request.DeviceName,
                            Value = jsonVal,
                            Status = "Pending",
                            CreatedTimestamp = DateTime.Now
                        });
                    }
                }
                catch (Exception ex)
                {
                    return BadRequest(new { error = $"Failed to map payload keys to tag paths: {ex.Message}" });
                }
            }

            // Update the event
            ev.IsProcessed = true;
            ev.IsPendingConfirm = false;

            await _db.SaveChangesAsync();

            return Ok(new { success = true, eventId = ev.EventId });
        }

        [HttpGet("pending-alerts")]
        public async Task<IActionResult> GetPendingAlerts([FromQuery] string deviceName)
        {
            if (string.IsNullOrWhiteSpace(deviceName))
            {
                return BadRequest(new { error = "deviceName is required." });
            }

            var ev = await _db.EventQueues
                .Where(e => e.DeviceName == deviceName && !e.IsProcessed && e.IsPendingConfirm)
                .OrderByDescending(e => e.EventId)
                .FirstOrDefaultAsync();

            if (ev == null)
            {
                return Ok(new { hasPendingAlert = false });
            }

            return Ok(new
            {
                hasPendingAlert = true,
                alert = new
                {
                    eventId = ev.EventId,
                    deviceName = ev.DeviceName,
                    tag = ev.Tag,
                    value = ev.Value?.Trim('"'),
                    timestamp = ev.Timestamp
                }
            });
        }
    }

    public class DeviceCommandRequest
    {
        public string DeviceName { get; set; } = string.Empty;
        public Dictionary<string, object?> Payload { get; set; } = new();
    }

    public class ConfirmEventRequest
    {
        public long EventId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public Dictionary<string, object?> WritePayload { get; set; } = new();
    }
}
