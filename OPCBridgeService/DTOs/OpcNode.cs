using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OPCBridgeService.DTOs
{
    public class OpcNode : IEnumerable<OpcNode>
    {
        public string ItemId { get; set; }
        public string Name { get; set; }
        public bool HasChildren { get; set; }
        public List<OpcNode> Children { get; set; } = new List<OpcNode>();

        public IEnumerator<OpcNode> GetEnumerator() => Children.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => Children.GetEnumerator();
    }
}
