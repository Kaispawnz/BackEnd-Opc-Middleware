using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OPCBridgeService.DTOs
{
    public class DynamicTagGroup
    {
        public Dictionary<string, Dictionary<string, List<string>>> Groups { get; set; }
                = new Dictionary<string, Dictionary<string, List<string>>>();
    }
}
