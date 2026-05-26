using System;
using System.Collections;
using System.Collections.Generic;

namespace Opc.Bridge.DTOs
{
    public class OpcNode : IEnumerable<OpcNode>
    {
        public string ItemId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool HasChildren { get; set; }
        public List<OpcNode> Children { get; set; } = new List<OpcNode>();

        public IEnumerator<OpcNode> GetEnumerator() => Children.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => Children.GetEnumerator();
    }
}
