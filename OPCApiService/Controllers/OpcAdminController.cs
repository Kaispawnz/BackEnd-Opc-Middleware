using Microsoft.AspNetCore.Mvc;
using SharedModels;
using OPCApiService.Services;

namespace OPCApiService.Controllers
{
    [ApiController]
    [Route("api/opc/admin")]
    public class OpcAdminController : ControllerBase
    {
        private readonly OpcBridgeAdminClient _bridge;

        public OpcAdminController(OpcBridgeAdminClient bridge)
        {
            _bridge = bridge;
        }

        /// <summary>
        /// ดึงรายการกลุ่ม (Groups) ที่ได้ทำการ Subscribe ไว้ใน OPC Bridge | (ต้องใส่ Authorization)
        /// </summary>
        /// <returns>รายการกลุ่มที่ Subscribed</returns>
        [HttpGet("groups/subscribed")]
        public async Task<IActionResult> GetSubscribedGroups()
        {
            var groups = await _bridge.GetSubscribedGroupsAsync();
            return Ok(ApiResponse<object>.Ok(groups));
        }
    }
}
