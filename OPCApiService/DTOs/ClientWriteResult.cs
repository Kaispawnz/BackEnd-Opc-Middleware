namespace OPCApiService.DTOs
{
    public class ClientWriteResult
    {
        public string Tag { get; set; } = "";
        public object? Value { get; set; }
        public object? OldValue { get; set; }
        public DateTime Timestamp { get; set; }

        // Hidden fields for frontend
        // public object? NewValue { get; set; }
        // public string? Datatype { get; set; }
        // public string? Quality { get; set; }
    }
}
