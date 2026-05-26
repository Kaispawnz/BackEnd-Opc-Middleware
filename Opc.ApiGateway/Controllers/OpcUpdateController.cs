using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Opc.ApiGateway.Hubs;
using Opc.ApiGateway.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Opc.ApiGateway.Controllers
{
    [ApiController]
    [Route("api/opc/update")]
    public class OpcUpdateController : ControllerBase
    {
        private readonly IHubContext<OpcHub> _hub;
        private readonly TagAliasService _alias;

        public OpcUpdateController(IHubContext<OpcHub> hub, TagAliasService alias)
        {
            _hub = hub;
            _alias = alias;
        }

        [HttpPost]
        public async Task<IActionResult> Receive([FromBody] OpcUpdateDto dto)
        {
            if (dto.Tag == null)
            {
                return BadRequest("Tag is required.");
            }

            string? channel = null;
            string? suffix = null;
            string? mainGroup = null;
            string? subGroup = null;

            try 
            {
                if (dto.Tag.Contains("\\"))
                {
                    var parts = dto.Tag.Split('\\');
                    channel = parts[0];
                    suffix = dto.Tag.Substring(channel.Length); 
                }
                else if (dto.Tag.Contains("."))
                {
                    var parts = dto.Tag.Split('.');
                    channel = parts[0];
                    suffix = dto.Tag.Substring(channel.Length + 1);
                    
                    mainGroup = $"{parts[0]}.{parts[1]}";
                    subGroup = (parts.Length >= 3) ? $"{parts[0]}.{parts[1]}.{parts[2]}" : null;
                }
                else 
                {
                    return BadRequest("Tag format invalid.");
                }
            }
            catch
            {
                return BadRequest("Error parsing tag");
            }

            object? finalValue = dto.Value;
            if (finalValue is JsonElement elem)
            {
                finalValue = ConvertJsonValue(elem);
            }

            if (dto.Tag.EndsWith("Plc.Internal.IPAddress") || (suffix != null && suffix.Equals("Plc.Internal.IPAddress", StringComparison.OrdinalIgnoreCase)))
            {
                finalValue = TryFormatIpAddress(finalValue);
            }

            string? tagAlias = _alias.GetAliasBySuffix(suffix ?? string.Empty);
            
            var updates = new 
            {
                tag = tagAlias ?? dto.Tag,
                channel = channel,
                value = finalValue,
                timestamp = dto.Time
            };

            if (channel != null)
                await _hub.Clients.Group(channel).SendAsync("opcUpdate", updates);

            if (mainGroup != null)
                await _hub.Clients.Group(mainGroup).SendAsync("opcUpdate", updates);

            if (subGroup != null)
                await _hub.Clients.Group(subGroup).SendAsync("opcUpdate", updates);

            await _hub.Clients.Group(dto.Tag).SendAsync("opcUpdate", updates);
            
            if (tagAlias != null)
            {
                await _hub.Clients.Group(tagAlias).SendAsync("opcUpdate", updates);
            }
            
            return Ok();
        }

        private object? ConvertJsonValue(JsonElement elem)
        {
            switch (elem.ValueKind)
            {
                case JsonValueKind.String: return elem.GetString();
                case JsonValueKind.Number:
                    if (elem.TryGetInt32(out int i)) return i;
                    if (elem.TryGetInt64(out long l)) return l;
                    return elem.GetDouble();
                case JsonValueKind.True: return true;
                case JsonValueKind.False: return false;
                case JsonValueKind.Null: return null;
                default: return elem.ToString();
            }
        }

        private object TryFormatIpAddress(object? val)
        {
            if (val == null) return "N/A";
            try
            {
                if (val is string str)
                {
                    string trimmed = str.Trim();
                    if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
                    {
                        try
                        {
                            using var doc = JsonDocument.Parse(trimmed);
                            return TryFormatIpAddress(doc.RootElement);
                        }
                        catch { }
                    }
                    return str;
                }

                if (val is JsonElement elem)
                {
                    if (elem.ValueKind == JsonValueKind.Array)
                    {
                        int len = elem.GetArrayLength();
                        if (len == 2)
                        {
                            ushort lowOrder = elem[0].GetUInt16();
                            ushort highOrder = elem[1].GetUInt16();
                            return ConvertWordsToIp(lowOrder, highOrder);
                        }
                        if (len == 4)
                        {
                            var parts = new List<string>();
                            foreach (var item in elem.EnumerateArray()) parts.Add(item.ToString());
                            return string.Join(".", parts);
                        }
                    }
                    return elem.ToString();
                }

                if (val is System.Collections.IEnumerable list)
                {
                    var items = new List<object>();
                    foreach (var item in list) if (item != null) items.Add(item);

                    if (items.Count == 2)
                    {
                        ushort lowOrder = Convert.ToUInt16(items[0]);
                        ushort highOrder = Convert.ToUInt16(items[1]);
                        return ConvertWordsToIp(lowOrder, highOrder);
                    }

                    if (items.Count == 4)
                    {
                        return string.Join(".", items);
                    }
                }
                return val;
            }
            catch { return val; }
        }

        private string ConvertWordsToIp(ushort lowOrder, ushort highOrder)
        {
            byte b1 = (byte)((highOrder >> 8) & 0xFF);
            byte b2 = (byte)(highOrder & 0xFF);
            byte b3 = (byte)((lowOrder >> 8) & 0xFF);
            byte b4 = (byte)(lowOrder & 0xFF);
            return $"{b1}.{b2}.{b3}.{b4}";
        }

        [HttpPost("/api/opc/alert")]
        public async Task<IActionResult> TriggerAlert([FromBody] OpcAlertDto dto)
        {
            if (dto.DeviceName == null) return BadRequest("DeviceName is required.");
            await _hub.Clients.Group(dto.DeviceName).SendAsync("opcAlert", dto);
            return Ok();
        }

        [HttpPost("/api/opc/alert-cancel")]
        public async Task<IActionResult> CancelAlert([FromBody] OpcAlertCancelDto dto)
        {
            if (dto.DeviceName == null) return BadRequest("DeviceName is required.");
            await _hub.Clients.Group(dto.DeviceName).SendAsync("opcAlertCancel", dto);
            return Ok();
        }
    }

    public class OpcAlertDto
    {
        public long EventId { get; set; }
        public string? DeviceName { get; set; }
        public string? Tag { get; set; }
        public string? Value { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class OpcAlertCancelDto
    {
        public long EventId { get; set; }
        public string? DeviceName { get; set; }
    }

    public class OpcUpdateDto
    {
        public string? Tag { get; set; }
        public object? Value { get; set; }
        public DateTime Time { get; set; }
    }
}
