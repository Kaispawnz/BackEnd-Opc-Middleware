using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OPCBridgeService.Models
{
    public class OpcBrowseNode
    {
        public string ItemId { get; set; }
        public string Name { get; set; }
        public bool HasChildren { get; set; }
        public List<OpcBrowseNode> Children { get; set; } = new List<OpcBrowseNode>();
    }
}
