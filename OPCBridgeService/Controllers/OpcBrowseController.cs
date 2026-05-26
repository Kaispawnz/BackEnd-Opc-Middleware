using OPCBridgeService.Core;
using OPCBridgeService.Models;
using SharedModels;
using System.Linq;
using System.Web.Http;
using TitaniumAS.Opc.Client.Da.Browsing;

namespace OPCBridgeService.Controllers
{
    [RoutePrefix("api/opc/browse")]
    public class OpcBrowseController : ApiController
    {
        // ----------------------------------------------------
        //  NEW STRUCTURE APIs (Channels → Groups → Tags)
        // ----------------------------------------------------

        /// <summary>ดึงรายชื่อ Channel ทั้งหมด</summary>
        [HttpGet]
        [Route("channels")]
        public IHttpActionResult GetChannels()
        {
            var channels = OpcCore.Browse.GetChannels();
            return Ok(ApiResponse<object>.Ok(channels));
        }

        /// <summary>ดึง MainGroup ภายใน Channel เช่น Plc, Qst, Sensor, Wcs</summary>
        [HttpGet]
        [Route("{channel}/groups")]
        public IHttpActionResult GetMainGroups(string channel)
        {
            var groups = OpcCore.Browse.GetMainGroups(channel);
            return Ok(ApiResponse<object>.Ok(groups));
        }

        /// <summary>ดึง SubGroup เช่น Memory1, Memory5, Reserve, Input</summary>
        [HttpGet]
        [Route("{channel}/{main}/subgroups")]
        public IHttpActionResult GetSubGroups(string channel, string main)
        {
            var subs = OpcCore.Browse.GetSubGroups(channel, main);
            return Ok(ApiResponse<object>.Ok(subs));
        }

        /// <summary>ดึง Tags แบบเต็มภายใน Group</summary>
        [HttpGet]
        [Route("{channel}/{main}/{sub}/tags")]
        public IHttpActionResult GetTags(string channel, string main, string sub)
        {
            var tags = OpcCore.Browse.GetTags(channel, main, sub);
            return Ok(ApiResponse<object>.Ok(tags));
        }

        // ----------------------------------------------------
        //  RAW BROWSE (OPTIONAL - LOW LEVEL)
        // ----------------------------------------------------

        /// <summary>ดึงรายการ root elements ของ OPC (channel list)</summary>
        [HttpGet]
        [Route("raw")]
        public IHttpActionResult BrowseRoot()
        {
            var server = OpcCore.Client.GetServer();
            var browser = new OpcDaBrowserAuto(server);
            var items = browser.GetElements(null);

            return Ok(ApiResponse<object>.Ok(items.Select(i => new
            {
                i.Name,
                i.ItemId,
                i.HasChildren,
                i.IsItem
            })));
        }

        /// <summary>ดึง child elements ของ itemId (raw browsing)</summary>
        [HttpGet]
        [Route("raw/{itemId}")]
        public IHttpActionResult BrowseChild(string itemId)
        {
            var server = OpcCore.Client.GetServer();
            var browser = new OpcDaBrowserAuto(server);

            var elements = browser.GetElements(itemId);

            return Ok(ApiResponse<object>.Ok(elements.Select(e => new
            {
                e.ItemId,
                e.Name,
                e.HasChildren,
                e.IsItem
            })));
        }

        /// <summary>ดึง Tree Structure แบบ recursive (raw)</summary>
        [HttpGet]
        [Route("raw/tree/{itemId?}")]
        public IHttpActionResult BrowseTree(string itemId = null)
        {
            var tree = OpcCore.Browse.BrowseRecursive(itemId);
            return Ok(ApiResponse<object>.Ok(tree));
        }
    }
}
