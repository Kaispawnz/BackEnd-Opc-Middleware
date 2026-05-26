using OPCApiService.Helpers;
using OPCApiService.Models;

namespace OPCApiService.Services
{
    public class OpcBridgeAdminClient
    {
        private readonly HttpClient _http;

        public OpcBridgeAdminClient(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<SubscribedGroupDto>> GetSubscribedGroupsAsync()
        {
            var res = await _http.GetApiAsync<List<SubscribedGroupDto>>(
                "api/opc/subscription/groups");

            return res.Data ?? new List<SubscribedGroupDto>();
        }
    }
}
