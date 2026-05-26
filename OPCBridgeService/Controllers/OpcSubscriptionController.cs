using OPCBridgeService.Core;
using OPCBridgeService.Models;
using SharedModels;
using System.Linq;
using System.Web.Http;

namespace OPCBridgeService.Controllers
{
    [RoutePrefix("api/opc/subscription")]
    public class OpcSubscriptionController : ApiController
    {
        [HttpGet]
        [Route("groups")]
        public IHttpActionResult GetSubscribedGroups()
        {
            var groups = OpcCore.Store.SubscribeGroups
                .Select(g => new
                {
                    Key = g.Key,
                    GroupName = g.Value.Name,
                    ItemCount = g.Value.Items?.Count ?? 0
                })
                .ToList();

            return Ok(ApiResponse<object>.Ok(groups));
        }
    }
}
