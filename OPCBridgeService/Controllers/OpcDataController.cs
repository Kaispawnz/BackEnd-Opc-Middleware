using OPCBridgeService.Core;
using SharedModels;
using System;
using System.Collections.Generic;
using System.Web.Http;

namespace OPCBridgeService.Controllers
{
    [RoutePrefix("api/opc")]
    public class OpcDataController : ApiController
    {
        [HttpGet]
        [Route("read")]
        public IHttpActionResult Read(string tag)
        {
            try
            {
                var detail = OpcCore.Client.ReadItemDetail(tag);
                return Ok(ApiResponse<OpcReadResult>.Ok(detail));
            }
            catch (Exception ex)
            {
                return Ok(ApiResponse<OpcReadResult>.Fail("Read failed: " + ex.Message, "OPC_READ_FAILED"));
            }
        }

        [HttpPost]
        [Route("read-batch")]
        public IHttpActionResult ReadBatch([FromBody] OpcBatchReadRequest dto)
        {
            try
            {
                var result = OpcCore.Client.ReadBatch(dto.Tags);
                return Ok(ApiResponse<List<OpcReadResult>>.Ok(result));
            }
            catch (Exception ex)
            {
                return Ok(ApiResponse<List<OpcReadResult>>.Fail(
                    "Batch read failed: " + ex.Message,
                    "OPC_BATCH_READ_FAILED"
                ));
            }
        }

        [HttpPost]
        [Route("write")]
        public IHttpActionResult Write([FromBody] OpcWriteRequest req)
        {
            try
            {
                var result = OpcCore.Client.WriteItemDetail(req.Tag, req.Value);
                return Ok(ApiResponse<OpcWriteResult>.Ok(result, "Write OK"));
            }
            catch (Exception ex)
            {
                return Ok(ApiResponse<OpcWriteResult>.Fail(
                    "Write failed: " + ex.Message,
                    "OPC_WRITE_FAILED"
                ));
            }
        }

        [HttpPost]
        [Route("write-batch")]
        public IHttpActionResult WriteBatch([FromBody] OpcBatchWriteRequest dto)
        {
            try
            {
                var result = OpcCore.Client.WriteBatch(dto.Items);
                return Ok(ApiResponse<List<OpcWriteResult>>.Ok(result));
            }
            catch (Exception ex)
            {
                return Ok(ApiResponse<List<OpcWriteResult>>.Fail(
                    "Batch write failed: " + ex.Message,
                    "OPC_BATCH_WRITE_FAILED"
                ));
            }
        }

        [HttpGet]
        [Route("readcache")]
        public IHttpActionResult ReadCache(string tag)
        {
            var cacheValue = OpcCore.Cache.Get(tag);

            return Ok(ApiResponse<object>.Ok(new
            {
                tag = tag,
                value = cacheValue
            }));
        }

        [HttpGet]
        [Route("health")]
        public IHttpActionResult Health()
        {
            bool ok = OpcCore.Client.IsOpcConnected();
            return Ok(ApiResponse<object>.Ok(new { connected = ok }));
        }


    }


}
