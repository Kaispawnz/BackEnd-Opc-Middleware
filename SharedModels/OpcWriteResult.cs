using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels
{
    public class OpcWriteResult
    {
        public string Tag { get; set; } = "";
        public object? OldValue { get; set; }
        public object? NewValue { get; set; }
        public object? ValueWritten { get; set; }
        public string? Datatype { get; set; }
        public string? Quality { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
