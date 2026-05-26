using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels
{
    public class OpcBatchWriteRequest
    {
        // key = fullTag , value = newValue
        public Dictionary<string, object> Items { get; set; } = new();
    }
}
