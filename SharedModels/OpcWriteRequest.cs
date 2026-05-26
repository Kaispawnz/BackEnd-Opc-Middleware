using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels
{
    public class OpcWriteRequest
    {
        public string Tag { get; set; } = "";
        public object? Value { get; set; }
    }
}
