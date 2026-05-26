using OPCApiService.Helpers;
using SharedModels;

namespace OPCApiService.Services
{
    public class OpcBridgeClient
    {
        private readonly HttpClient _http;

        public OpcBridgeClient(HttpClient http)
        {
            _http = http;
        }

        // ============================================================
        //  BROWSE ENDPOINTS
        // ============================================================

        public Task<ApiResponse<List<string>>> GetChannelsAsync()
            => _http.GetApiAsync<List<string>>("api/opc/browse/channels");

        public Task<ApiResponse<List<string>>> GetMainGroupsAsync(string channel)
            => _http.GetApiAsync<List<string>>($"api/opc/browse/{channel}/groups");

        public Task<ApiResponse<List<string>>> GetSubGroupsAsync(string channel, string main)
            => _http.GetApiAsync<List<string>>($"api/opc/browse/{channel}/{main}/subgroups");

        public Task<ApiResponse<List<string>>> GetTagsAsync(string channel, string main, string sub)
            => _http.GetApiAsync<List<string>>($"api/opc/browse/{channel}/{main}/{sub}/tags");


        // ============================================================
        //  READ / WRITE ENDPOINTS (SINGLE)
        // ============================================================

        public Task<ApiResponse<OpcReadResult>> ReadAsync(string tag)
            => _http.GetApiAsync<OpcReadResult>($"api/opc/read?tag={tag}");

        // public Task<ApiResponse<object>> WriteAsync(string tag, object value)
        //     => _http.PostApiAsync<object>("api/opc/write", new OpcWriteRequest { Tag = tag, Value = value });
        public Task<ApiResponse<OpcWriteResult>> WriteAsync(string tag, object value)
            => _http.PostApiAsync<OpcWriteResult>("api/opc/write", new OpcWriteRequest { Tag = tag, Value = value });


        // ============================================================
        //  READ / WRITE ENDPOINTS (BATCH)
        // ============================================================

        public Task<ApiResponse<List<OpcReadResult>>> ReadBatchAsync(List<string> tags)
            => _http.PostApiAsync<List<OpcReadResult>>("api/opc/read-batch", new OpcBatchReadRequest { Tags = tags });

        public Task<ApiResponse<List<OpcWriteResult>>> WriteBatchAsync(Dictionary<string, object> items)
            => _http.PostApiAsync<List<OpcWriteResult>>("api/opc/write-batch", new OpcBatchWriteRequest { Items = items });


    }
}
