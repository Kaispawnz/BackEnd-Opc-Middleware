using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using OPCApiService.Helpers;
using OPCApiService.Hubs;

namespace OPCApiService.Controllers
{
    [ApiController]
    [Route("api/opc/update")]
    public class OpcUpdateController : ControllerBase
    {
        private readonly IHubContext<OpcHub> _hub;
        private readonly Services.TagAliasService _alias;

        public OpcUpdateController(IHubContext<OpcHub> hub, Services.TagAliasService alias)
        {
            _hub = hub;
            _alias = alias;
        }

        /// <summary>
        /// รับข้อมูลอัปเดตของ Tag จาก OPC Bridge (Internal use)
        /// </summary>
        /// <param name="dto">ข้อมูล Tag และ Value ที่อัปเดต</param>
        /// <returns>HTTP Status 200</returns>
        [HttpPost]
        public async Task<IActionResult> Receive([FromBody] OpcUpdateDto dto)
        {
            if (dto.Tag == null)
            {
                LogHelper.LogWarning("[UPDATE] Received update with null Tag");
                return BadRequest("Tag is required.");
            }

            // [DEBUG LOG] Trace updates from Bridge
            // LogHelper.LogDebug($"[UPDATE] Received: {dto.Tag} = {dto.Value}");

            string? channel = null;
            string? suffix = null;
            string? mainGroup = null;
            string? subGroup = null;

            try 
            {
                if (dto.Tag.Contains("\\"))
                {
                    // Format: SHU4W_01\_Connected
                    var parts = dto.Tag.Split('\\');
                    channel = parts[0];
                    suffix = dto.Tag.Substring(channel.Length); 
                }
                else if (dto.Tag.Contains("."))
                {
                    // Format: SHU4W_01.Plc.Memory5.WcsReadFromPlc
                    var parts = dto.Tag.Split('.');
                    channel = parts[0];
                    suffix = dto.Tag.Substring(channel.Length + 1);
                    
                    mainGroup = $"{parts[0]}.{parts[1]}";
                    subGroup = (parts.Length >= 3) ? $"{parts[0]}.{parts[1]}.{parts[2]}" : null;
                }
                else 
                {
                    LogHelper.LogWarning($"[UPDATE] Received tag with unknown format: {dto.Tag}");
                    return BadRequest("Tag format invalid.");
                }
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[UPDATE] Error parsing tag '{dto.Tag}': {ex.Message}");
                return BadRequest("Error parsing tag");
            }

            // Normalize Value (if it's a JsonElement from some source, but usually it's object)
            object? finalValue = dto.Value;
            if (finalValue is System.Text.Json.JsonElement elem)
            {
                finalValue = ConvertJsonValue(elem);
            }

            // ===================================
            // CUSTOM LOGIC: IP Address Formatting
            // ===================================
            if (dto.Tag.EndsWith("Plc.Internal.IPAddress") || suffix.Equals("Plc.Internal.IPAddress", StringComparison.OrdinalIgnoreCase))
            {
                finalValue = TryFormatIpAddress(finalValue);
            }

            // ---------------------------------------------------------
            // Resolve ALIAS (Reverse Lookup)
            // ---------------------------------------------------------
            string? tagAlias = _alias.GetAliasBySuffix(suffix);
            
            // Create Client-Friendly Payload
            var updates = new 
            {
                tag = tagAlias ?? dto.Tag, // Use Alias if found, else FullTag
                channel = channel,
                value = finalValue,
                timestamp = dto.Time
            };

            // ---------------------------------------------------------
            // 1) Broadcast → Channel listeners
            // ---------------------------------------------------------
            if (channel != null)
                await _hub.Clients.Group(channel).SendAsync("opcUpdate", updates);

            // ---------------------------------------------------------
            // 2) Broadcast → Group/Tag listeners
            // ---------------------------------------------------------
            if (mainGroup != null)
                await _hub.Clients.Group(mainGroup).SendAsync("opcUpdate", updates);

            if (subGroup != null)
                await _hub.Clients.Group(subGroup).SendAsync("opcUpdate", updates);

            // Send to FullTag group and Alias group
            await _hub.Clients.Group(dto.Tag).SendAsync("opcUpdate", updates);
            
            if (tagAlias != null)
            {
                // Note: Frontend mostly subscribes to FullTag via SubscribeAlias,
                // but some might subscribe to alias name directly.
                await _hub.Clients.Group(tagAlias).SendAsync("opcUpdate", updates);
            }
            
            return Ok();
        }

        private object? ConvertJsonValue(System.Text.Json.JsonElement elem)
        {
            switch (elem.ValueKind)
            {
                case System.Text.Json.JsonValueKind.String: return elem.GetString();
                case System.Text.Json.JsonValueKind.Number:
                    if (elem.TryGetInt32(out int i)) return i;
                    if (elem.TryGetInt64(out long l)) return l;
                    return elem.GetDouble();
                case System.Text.Json.JsonValueKind.True: return true;
                case System.Text.Json.JsonValueKind.False: return false;
                case System.Text.Json.JsonValueKind.Null: return null;
                case System.Text.Json.JsonValueKind.Array: return elem; // Keep as JsonElement for array processing
                default: return elem.ToString();
            }
        }

        private object TryFormatIpAddress(object? val)
        {
            if (val == null) return "N/A";

            try
            {
                // 1. Handle stringified JSON array (e.g. "[28351,48916]")
                if (val is string str)
                {
                    string trimmed = str.Trim();
                    if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
                    {
                        try
                        {
                            using var doc = System.Text.Json.JsonDocument.Parse(trimmed);
                            return TryFormatIpAddress(doc.RootElement);
                        }
                        catch { /* fall through to return str */ }
                    }
                    return str;
                }

                // 2. Handle JsonElement (from System.Text.Json)
                if (val is System.Text.Json.JsonElement elem)
                {
                    if (elem.ValueKind == System.Text.Json.JsonValueKind.Array)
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

                // 3. Handle Primitive Array / List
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
    }

    public class OpcUpdateDto
    {
        public string? Tag { get; set; }
        public object? Value { get; set; }
        public DateTime Time { get; set; }
    }
}
