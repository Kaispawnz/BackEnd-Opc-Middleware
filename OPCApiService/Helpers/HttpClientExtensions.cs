using SharedModels;

namespace OPCApiService.Helpers
{
    public static class HttpClientExtensions
    {
        public static async Task<ApiResponse<T>> GetApiAsync<T>(this HttpClient http, string url)
        {
            var res = await http.GetFromJsonAsync<ApiResponse<T>>(url);
            return res ?? ApiResponse<T>.Fail($"Null response from GET {url}");
        }

        public static async Task<ApiResponse<T>> PostApiAsync<T>(this HttpClient http, string url, object body)
        {
            var resp = await http.PostAsJsonAsync(url, body);

            var json = await resp.Content.ReadFromJsonAsync<ApiResponse<T>>();
            return json ?? ApiResponse<T>.Fail($"Null response from POST {url}");
        }
    }
}
