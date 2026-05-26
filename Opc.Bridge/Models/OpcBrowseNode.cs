using System;
using System.Collections.Generic;

namespace Opc.Bridge.Models
{
    public class OpcBrowseNode
    {
        public string ItemId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool HasChildren { get; set; }
        public List<OpcBrowseNode> Children { get; set; } = new List<OpcBrowseNode>();
    }
}
