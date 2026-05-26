using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels
{
    public class OpcReadResult
    {
        public string Tag { get; set; } = "";
        public object? Value { get; set; }
        public string? Datatype { get; set; }
        public string? Quality { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
