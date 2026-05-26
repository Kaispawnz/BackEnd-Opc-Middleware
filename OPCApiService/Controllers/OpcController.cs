using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using OPCApiService.DTOs;
using OPCApiService.Helpers;
using OPCApiService.Services;
using SharedModels;

namespace OPCApiService.Controllers
{
    [ApiController]
    [Route("api/opc")]
    public class OpcController : ControllerBase
    {
        private readonly OpcBridgeClient _bridge;
        private readonly TagAliasService _alias;

        public OpcController(OpcBridgeClient bridge, TagAliasService alias)
        {
            _bridge = bridge;
            _alias = alias;
        }

        /// <summary>
        /// ดึงรายการ Tag Alias ทั้งหมดที่มีในระบบ | (ต้องใส่ Authorization)
        /// </summary>
        /// <returns>รายการของ Tag Alias</returns>
        [HttpGet("alias")]
        public IActionResult ListAlias() => Ok(_alias.GetAll());


        // ==========================
        // GET: api/opc/read?tagAlias=qstUsername
        // ==========================
        // [HttpGet("read")]
        // public async Task<IActionResult> Read([FromQuery] string tagAlias)
        /// <summary>
        /// อ่านค่าจาก OPC โดยระบุ Tag Alias | (ต้องใส่ X-Opc-Channel และ Authorization)
        /// </summary>
        /// <param name="tagAlias">ชื่อ Alias ของ Tag ที่ต้องการอ่าน</param>
        /// <returns>ผลลัพธ์การอ่านค่า</returns>
        [HttpGet("read/{tagAlias}")]
        public async Task<IActionResult> Read([FromRoute] string tagAlias)
        {
            if (string.IsNullOrEmpty(tagAlias))
            {
                return BadRequest("TagAlias is required");
            }

            string channel = GetChannel();

            string fullTag = _alias.ResolveAlias(channel, tagAlias);

            var result = await _bridge.ReadAsync(fullTag);

            // Swap FullTag -> TagAlias & Map to Client Result
            ClientReadResult? clientResult = null;
            if (result.Data != null)
            {
                clientResult = new ClientReadResult
                {
                    Tag = tagAlias, // Use Alias directly
                    Value = result.Data.Value,
                    Timestamp = result.Data.Timestamp,
                    // Datatype = result.Data.Datatype,
                    // Quality = result.Data.Quality
                };
            }

            return Ok(ApiResponse<ClientReadResult>.Ok(clientResult!));
        }

        /// <summary>
        /// อ่านค่าหลายๆ Tag พร้อมกัน (Batch Read) โดยระบุรายการ Tag Aliases | (ต้องใส่ X-Opc-Channel และ Authorization)
        /// </summary>
        /// <param name="dto">ชุดของ Tag Aliases ที่ต้องการอ่าน</param>
        /// <returns>รายการผลลัพธ์การอ่านค่า</returns>
        [HttpPost("read-batch")]
        public async Task<IActionResult> ReadBatch([FromBody] OpcReadBatchRequest dto)
        {
            string channel = GetChannel();

            // 1. Resolve Alias -> FullTag
            var realTags = _alias.ResolveBatch(channel, dto.TagAliases);

            // 2. Create Map: FullTag -> Alias
            // Note: Since ResolveBatch returns a List matching the input order (usually), 
            // but we want robust mapping. Let's rebuild the map.
            var map = new Dictionary<string, string>();
            for (int i = 0; i < dto.TagAliases.Count; i++)
            {
                if (i < realTags.Count)
                {
                    // Key = FullTag, Value = Alias
                    // Use TryAdd in case multiple aliases point to same tag (unlikely but safe)
                    map.TryAdd(realTags[i], dto.TagAliases[i]);
                }
            }

            var resp = await _bridge.ReadBatchAsync(realTags);

            // 3. Swap FullTags -> Aliases & Map to Client Result
            var clientResults = new List<ClientReadResult>();
            if (resp.Data != null)
            {
                foreach (var item in resp.Data)
                {
                    string finalTag = item.Tag;
                    if (map.TryGetValue(item.Tag, out var alias))
                    {
                        finalTag = alias;
                    }

                    clientResults.Add(new ClientReadResult
                    {
                        Tag = finalTag,
                        Value = item.Value,
                        Timestamp = item.Timestamp
                        // Datatype = item.Datatype,
                        // Quality = item.Quality
                    });
                }
            }

            return Ok(ApiResponse<List<ClientReadResult>>.Ok(clientResults));
        }

        // ==========================
        // POST Write
        // ==========================
        /// <summary>
        /// เขียนค่าลงใน OPC โดยระบุ Tag Alias และค่าที่ต้องการเขียน | (ต้องใส่ X-Opc-Channel และ Authorization)
        /// </summary>
        /// <param name="dto">ข้อมูล Tag Alias และ Value ที่ต้องการเขียน</param>
        /// <returns>ผลลัพธ์การเขียนค่า</returns>
        [HttpPost("write")]
        public async Task<IActionResult> Write([FromBody] OpcWriteRequest dto)
        {
            string channel = GetChannel();   // ได้จาก JWT

            string fullTag = _alias.ResolveAlias(channel, dto.TagAlias);

            var result = await _bridge.WriteAsync(fullTag, dto.Value!);

            // Swap FullTag -> TagAlias & Map
            ClientWriteResult? clientResult = null;
            if (result.Data != null)
            {
                clientResult = new ClientWriteResult
                {
                    Tag = dto.TagAlias,
                    Value = result.Data.ValueWritten,
                    OldValue = result.Data.OldValue,
                    Timestamp = result.Data.Timestamp
                    // Datatype = result.Data.Datatype,
                    // Quality = result.Data.Quality
                };
            }

            return Ok(ApiResponse<ClientWriteResult>.Ok(clientResult!));
        }

        /// <summary>
        /// เขียนค่าหลายๆ Tag พร้อมกัน (Batch Write) | (ต้องใส่ X-Opc-Channel และ Authorization)
        /// </summary>
        /// <param name="json">ข้อมูล JSON ที่เก็บคู่ของ Tag Alias และ Value</param>
        /// <returns>รายการผลลัพธ์การเขียนค่าแต่ละตัว</returns>
        [HttpPost("write-batch")]
        public async Task<IActionResult> WriteBatch([FromBody] System.Text.Json.JsonElement json)
        {
            // 1. Robust Input Parsing
            Dictionary<string, object> rawItems = new Dictionary<string, object>();

            // Case A: Wrapped in "items" (e.g., { "items": { "key": "val" } })
            if (json.ValueKind == System.Text.Json.JsonValueKind.Object && json.TryGetProperty("items", out var itemsElement))
            {
                rawItems = UnwrapJsonElement(itemsElement);
            }
            // Case B: Direct Dictionary (e.g., { "key": "val" })
            else if (json.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                rawItems = UnwrapJsonElement(json);
            }

            if (rawItems.Count == 0)
            {
                return Ok(new { success = true, data = new List<object>(), message = "No items found to write" });
            }

            string channel = GetChannel();

            var realItems = _alias.ResolveBatchWrite(channel, rawItems);

            // Create Map for swapping back: FullTag -> Alias
            var map = new Dictionary<string, string>();
            foreach (var kvp in rawItems)
            {
                string alias = kvp.Key;
                string fullTag = _alias.ResolveAlias(channel, alias);
                map.TryAdd(fullTag, alias);
            }

            var resp = await _bridge.WriteBatchAsync(realItems);

            if (!resp.Success)
            {
                return Ok(ApiResponse<object>.Fail(resp.Message, "BRIDGE_WRITE_FAILED"));
            }

            // Swap Tags & Map
            var clientResults = new List<ClientWriteResult>();
            if (resp.Data != null)
            {
                foreach (var item in resp.Data)
                {
                    string finalTag = item.Tag;
                    if (map.TryGetValue(item.Tag, out var alias))
                    {
                        finalTag = alias;
                    }

                    clientResults.Add(new ClientWriteResult
                    {
                        Tag = finalTag,
                        Value = item.ValueWritten,
                        OldValue = item.OldValue,
                        Timestamp = item.Timestamp
                    });
                }
            }

            return Ok(ApiResponse<List<ClientWriteResult>>.Ok(clientResults));
        }

        private Dictionary<string, object> UnwrapJsonElement(System.Text.Json.JsonElement root)
        {
            var dict = new Dictionary<string, object>();
            foreach (var prop in root.EnumerateObject())
            {
                dict[prop.Name] = ConvertJsonValue(prop.Value);
            }
            return dict;
        }

        private object ConvertJsonValue(System.Text.Json.JsonElement elem)
        {
            switch (elem.ValueKind)
            {
                case System.Text.Json.JsonValueKind.String:
                    return elem.GetString() ?? "";

                case System.Text.Json.JsonValueKind.Number:
                    if (elem.TryGetInt32(out int i)) return i;
                    if (elem.TryGetInt64(out long l)) return l;
                    return elem.GetDouble();

                case System.Text.Json.JsonValueKind.True:
                    return true;

                case System.Text.Json.JsonValueKind.False:
                    return false;

                default:
                    return elem.ToString(); // Fallback
            }
        }

        /// <summary>
        /// ดึงข้อมูลสำหรับหน้า Monitor (เช่น Connect Status และ IP Address) ของทุก Channel 
        /// </summary>
        /// <returns>รายการข้อมูลสถานะของแต่ละ Channel</returns>
        [HttpGet("monitor/read-batch")]
        public async Task<IActionResult> MonitorReadBatch()
        {
            // 1. Get All Channels internally
            var channelsResp = await _bridge.GetChannelsAsync();
            if (channelsResp.Data == null || channelsResp.Data.Count == 0)
            {
                return Ok(new { data = new List<object>() });
            }
            var channels = channelsResp.Data;

            // Use TagAliasService to resolve tags
            var aliases = new string[] { "connect", "itnIpAddress" };
            var fullTags = new List<string>();
            var tagMap = new Dictionary<string, (string Channel, string Alias)>();

            // Generate tags and build map
            foreach (var channel in channels)
            {
                var resolvedTags = _alias.ResolveBatch(channel, aliases);
                // resolvedTags[0] is connect, [1] is itnIpAddress (assuming order is preserved by ResolveBatch)

                // Better safety to check order, but ResolveBatch returns in input order
                if (resolvedTags.Count >= 1)
                {
                    fullTags.Add(resolvedTags[0]);
                    tagMap[resolvedTags[0]] = (channel, "connect");
                }
                if (resolvedTags.Count >= 2)
                {
                    fullTags.Add(resolvedTags[1]);
                    tagMap[resolvedTags[1]] = (channel, "itnIpAddress");
                }
            }

            // Read values from Bridge
            var resp = await _bridge.ReadBatchAsync(fullTags);

            var finalResults = new List<object>();

            // Apply Data Transformation (IP Address) and Mapping
            if (resp.Data != null)
            {
                // Create Lookup for IP formatting dependency (Connect Status)
                var lookup = resp.Data.GroupBy(x => x.Tag).ToDictionary(g => g.Key, g => g.First());

                foreach (var channel in channels)
                {
                    // Resolve exact tag names for this channel to check status for IP Logic
                    string tagConn = _alias.ResolveAlias(channel, "connect");
                    string tagIp = _alias.ResolveAlias(channel, "itnIpAddress");

                    // 1. Process Connect
                    if (lookup.ContainsKey(tagConn))
                    {
                        var item = lookup[tagConn];
                        finalResults.Add(new
                        {
                            Tag = "connect",
                            Channel = channel,
                            Value = item.Value,
                            Timestamp = item.Timestamp,
                            // FullTag = item.Tag // Optional debug
                        });
                    }

                    // 2. Process IP
                    if (lookup.ContainsKey(tagIp))
                    {
                        var item = lookup[tagIp];
                        object finalVal = item.Value;

                        // Check Connect Status for "Waiting..." logic
                        bool isConnected = false;
                        if (lookup.ContainsKey(tagConn))
                        {
                            var connItem = lookup[tagConn];
                            if (connItem.Value != null && int.TryParse(connItem.Value.ToString(), out int v))
                                isConnected = (v == 1);
                        }

                        if (isConnected)
                        {
                            finalVal = TryFormatIpAddress(item.Value);
                        }
                        else
                        {
                            finalVal = "Waiting...";
                        }

                        finalResults.Add(new
                        {
                            Tag = "itnIpAddress",
                            Channel = channel,
                            Value = finalVal,
                            Timestamp = item.Timestamp
                        });
                    }
                }
            }

            return Ok(ApiResponse<List<object>>.Ok(finalResults));
        }

        /// <summary>
        /// อ่านข้อมูลตามรายการที่กำหนดใน tag-alias-index.json สำหรับ Channel ปัจจุบัน | (ต้องใส่ X-Opc-Channel และ Authorization)
        /// </summary>
        /// <returns>รายการข้อมูลค่าของ Tag</returns>
        [HttpGet("monitor/read-index-batch")]
        public async Task<IActionResult> MonitorReadIndexBatch()
        {
            string channel = GetChannel();

            // 1. Load Alias List from Config
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "tag-alias-index.json");
            if (!System.IO.File.Exists(path))
            {
                return Ok(ApiResponse<List<object>>.Ok(new List<object>()));
            }

            string json = await System.IO.File.ReadAllTextAsync(path);
            var aliases = System.Text.Json.JsonSerializer.Deserialize<List<string>>(json);

            if (aliases == null || aliases.Count == 0)
                return Ok(ApiResponse<List<object>>.Ok(new List<object>()));

            // 2. Resolve Aliases -> FullTags
            var fullTags = _alias.ResolveBatch(channel, aliases);

            // Map FullTag -> Alias for response implementation
            var map = new Dictionary<string, string>();
            for (int i = 0; i < aliases.Count; i++)
            {
                if (i < fullTags.Count)
                {
                    map.TryAdd(fullTags[i], aliases[i]);
                }
            }

            // 3. Read from Bridge
            var resp = await _bridge.ReadBatchAsync(fullTags);

            // 4. Transform Results
            var clientResults = new List<object>();
            if (resp.Data != null)
            {
                foreach (var item in resp.Data)
                {
                    string alias = item.Tag;
                    if (map.TryGetValue(item.Tag, out var mappedAlias))
                    {
                        alias = mappedAlias;
                    }

                    // For now, no special IP formatting logic needed unless requested for specific aliases
                    // If needed, we can copy the logic from MonitorReadBatch or generalize it.
                    // Assuming raw values are fine or frontend handles consistent naming.

                    clientResults.Add(new
                    {
                        Tag = alias,       // Use Alias
                        Value = item.Value,
                        Timestamp = item.Timestamp,
                        Channel = channel // Explicit Channel Context
                    });
                }
            }

            return Ok(ApiResponse<List<object>>.Ok(clientResults));
        }


        /// <summary>
        /// ดึงรายการ Config สำหรับการเขียนข้อมูล WCS
        /// </summary>
        /// <returns>รายการ Alias ที่กำหนดไว้ใน wcs-write.json</returns>
        [HttpGet("config/wcs-write")]
        public async Task<IActionResult> GetWcsWriteConfig()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "wcs-write.json");
            if (!System.IO.File.Exists(path))
            {
                return NotFound("Config file wcs-write.json not found");
            }

            string json = await System.IO.File.ReadAllTextAsync(path);
            var aliases = System.Text.Json.JsonSerializer.Deserialize<List<string>>(json);
            return Ok(aliases);
        }

        // ==========================
        // Helpers
        // ==========================
        private string GetChannel()
        {
            // 1. Check Header (New Single Token Flow)
            if (Request.Headers.TryGetValue("X-Opc-Channel", out var headerVal) && !string.IsNullOrWhiteSpace(headerVal))
            {
                return headerVal.ToString();
            }

            // 2. Check Token Claim (Legacy Token Exchange Flow)
            var claim = User.Claims.FirstOrDefault(c => c.Type == "opc_channel");
            if (claim != null && !string.IsNullOrEmpty(claim.Value))
            {
                return claim.Value;
            }

            throw new Exception("No channel selected. Please provide 'X-Opc-Channel' header or use a channel-scoped token.");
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

                    // Case A: 2 Words
                    if (items.Count == 2)
                    {
                        ushort lowOrder = Convert.ToUInt16(items[0]);
                        ushort highOrder = Convert.ToUInt16(items[1]);
                        return ConvertWordsToIp(lowOrder, highOrder);
                    }

                    // Case B: 4 Bytes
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
            // แยกค่าไบต์จาก High-order
            byte b1 = (byte)((highOrder >> 8) & 0xFF);
            byte b2 = (byte)(highOrder & 0xFF);

            // แยกค่าไบต์จาก Low-order
            byte b3 = (byte)((lowOrder >> 8) & 0xFF);
            byte b4 = (byte)(lowOrder & 0xFF);

            return $"{b1}.{b2}.{b3}.{b4}";
        }
    }

    public class OpcWriteRequest
    {
        public string TagAlias { get; set; } = "";
        public object? Value { get; set; }
    }

    public class OpcReadRequest
    {
        public string TagAlias { get; set; } = "";
    }
}
