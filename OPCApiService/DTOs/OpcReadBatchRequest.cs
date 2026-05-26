namespace OPCApiService.DTOs
{
    public class OpcReadBatchRequest
    {
        public List<string> TagAliases { get; set; } = new();
    }
}
