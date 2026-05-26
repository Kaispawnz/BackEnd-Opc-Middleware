using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitaniumAS.Opc.Client.Da;

namespace OPCBridgeService.DTOs
{
    public class OpcTagGroupStore
    {
        // Browse Cache แยกตาม Channel
        public Dictionary<string, DynamicTagGroup> BrowseCache { get; }
            = new Dictionary<string, DynamicTagGroup>();

        // Read Groups
        public Dictionary<string, OpcDaGroup> ReadGroups { get; }
            = new Dictionary<string, OpcDaGroup>();

        // Write Groups
        public Dictionary<string, OpcDaGroup> WriteGroups { get; }
            = new Dictionary<string, OpcDaGroup>();

        // Subscribe Groups  (ต้อง NEW!! ไม่งั้น null)
        public Dictionary<string, OpcDaGroup> SubscribeGroups { get; }
            = new Dictionary<string, OpcDaGroup>();

        public string MakeKey(string channel, string main, string sub)
            => $"{channel}.{main}.{sub ?? "ALL"}";
    }

}
