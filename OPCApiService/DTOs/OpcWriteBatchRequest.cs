using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OPCApiService.DTOs
{
    public class OpcWriteBatchRequest
    {
        [System.Text.Json.Serialization.JsonPropertyName("items")]
        public Dictionary<string, object> Items { get; set; } = new();
    }
}
