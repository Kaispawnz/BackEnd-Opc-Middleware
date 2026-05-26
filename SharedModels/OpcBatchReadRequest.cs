using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels
{
    public class OpcBatchReadRequest
    {
        public List<string> Tags { get; set; } = new();
    }
}
