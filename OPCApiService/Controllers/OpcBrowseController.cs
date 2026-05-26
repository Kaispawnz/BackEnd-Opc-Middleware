using Microsoft.AspNetCore.Mvc;
using OPCApiService.Services;

namespace OPCApiService.Controllers
{
    [ApiController]
    [Route("api/opc/browse")]
    public class OpcBrowseController : ControllerBase
    {
        private readonly OpcBridgeClient _bridge;

        public OpcBrowseController(OpcBridgeClient bridge)
        {
            _bridge = bridge;
        }

        /// <summary>
        /// ดึงรายการ Channels ทั้งหมดจาก OPC Bridge | (ต้องใส่ Authorization)
        /// </summary>
        /// <returns>รายการ Channel</returns>
        [HttpGet("channels")]
        public async Task<IActionResult> GetChannels()
        {
            var result = await _bridge.GetChannelsAsync();
            return Ok(result);
        }

        /// <summary>
        /// ดึงรายการกลุ่ม (Groups) ที่ได้ทำการ Subscribe ไว้ใน OPC Bridge | (ต้องใส่ Authorization)
        /// </summary>
        /// <param name="channel">ชื่อ Channel</param>
        /// <returns>รายการกลุ่มหลัก</returns>
        [HttpGet("{channel}/groups")]
        public async Task<IActionResult> GetGroups(string channel)
        {
            var result = await _bridge.GetMainGroupsAsync(channel);
            return Ok(result);
        }

        /// <summary>
        /// ดึงรายการกลุ่มย่อย (Subgroups) ของ Channel และ Main Group ที่กำหนด | (ต้องใส่ Authorization)
        /// </summary>
        /// <param name="channel">ชื่อ Channel</param>
        /// <param name="main">ชื่อ Main Group</param>
        /// <returns>รายการกลุ่มย่อย</returns>
        [HttpGet("{channel}/{main}/subgroups")]
        public async Task<IActionResult> GetSubgroups(string channel, string main)
        {
            var result = await _bridge.GetSubGroupsAsync(channel, main);
            return Ok(result);
        }

        /// <summary>
        /// ดึงรายการ Tags ทั้งหมดใน Subgroup ที่กำหนด | (ต้องใส่ Authorization)
        /// </summary>
        /// <param name="channel">ชื่อ Channel</param>
        /// <param name="main">ชื่อ Main Group</param>
        /// <param name="sub">ชื่อ Sub Group</param>
        /// <returns>รายการ Tag</returns>
        [HttpGet("{channel}/{main}/{sub}/tags")]
        public async Task<IActionResult> GetTags(string channel, string main, string sub)
        {
            var result = await _bridge.GetTagsAsync(channel, main, sub);
            return Ok(result);
        }
    }
}
