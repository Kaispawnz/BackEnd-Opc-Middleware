namespace OPCApiService.DTOs
{
    public class ClientReadResult
    {
        public string Tag { get; set; } = "";
        public object? Value { get; set; }
        public DateTime Timestamp { get; set; }

        // Hidden fields for frontend
        // public string? Datatype { get; set; }
        // public string? Quality { get; set; }
    }
}
