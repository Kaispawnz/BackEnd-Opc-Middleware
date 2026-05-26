using Opc.Bridge.DTOs;
using Opc.Bridge.Helpers;
using Opc.Bridge.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using TitaniumAS.Opc.Client.Da.Browsing;

namespace Opc.Bridge.Services
{
    public class OpcBrowseService
    {
        private readonly OpcTagGroupStore _store;
        private readonly OpcClientManager _clientManager;

        public OpcBrowseService(OpcTagGroupStore store, OpcClientManager clientManager)
        {
            _store = store;
            _clientManager = clientManager;
        }

        /// =====================================================================
        ///  BUILD CHANNEL STRUCTURE (AUTO DETECT CHANNELS)
        /// =====================================================================
        public void BuildChannelStructure()
        {
            var server = _clientManager.GetServer();
            if (server == null)
                throw new Exception("OPC Server is not connected.");

            var browser = new OpcDaBrowserAuto(server);
            var channels = browser.GetElements(null);

            foreach (var ch in channels)
            {
                string channelName = ch.Name;
                LogHelper.LogDebug($"[Browse] Found channel on OPC server: '{channelName}'");
                var grouped = GetOrBrowse(channelName);
            }

            LogHelper.LogDebug("[Browse] Initialize Complete");
        }


        /// =====================================================================
        ///  LOAD FROM CACHE OR BROWSE NEW
        /// =====================================================================
        public DynamicTagGroup GetOrBrowse(string channel)
        {
            if (_store.BrowseCache.ContainsKey(channel))
                return _store.BrowseCache[channel];

            var grouped = BrowseAndGroupDynamic(channel);
            _store.BrowseCache[channel] = grouped;

            return grouped;
        }


        /// =====================================================================
        ///  RECURSIVE TREE BROWSING (OPTIONAL)
        /// =====================================================================
        public OpcBrowseNode BrowseRecursive(string? itemId = null)
        {
            var server = _clientManager.GetServer();
            if (server == null)
                throw new Exception("OPC Server is not connected.");

            var browser = new OpcDaBrowserAuto(server);
            var elements = browser.GetElements(itemId);

            OpcBrowseNode root = new OpcBrowseNode
            {
                ItemId = itemId ?? "ROOT",
                Name = itemId ?? "ROOT",
                HasChildren = elements.Length > 0
            };

            foreach (var element in elements)
                root.Children.Add(BrowseNode(browser, element));

            return root;
        }

        private OpcBrowseNode BrowseNode(IOpcDaBrowser browser, OpcDaBrowseElement element)
        {
            var node = new OpcBrowseNode
            {
                ItemId = element.ItemId,
                Name = element.Name,
                HasChildren = element.HasChildren
            };

            if (element.HasChildren)
            {
                var children = browser.GetElements(element.ItemId);
                foreach (var child in children)
                    node.Children.Add(BrowseNode(browser, child));
            }

            return node;
        }


        /// =====================================================================
        ///  BROWSE AND GROUP (MAIN GROUP → SUB GROUP → TAGS)
        /// =====================================================================
        public DynamicTagGroup BrowseAndGroupDynamic(string channel)
        {
            var server = _clientManager.GetServer();
            if (server == null)
                throw new Exception("OPC Server is not connected.");

            var browser = new OpcDaBrowserAuto(server);

            var result = new DynamicTagGroup();
            var mainNodes = browser.GetElements(channel);

            foreach (var main in mainNodes)
            {
                if (string.Equals(main.Name, "Device Statistics", StringComparison.OrdinalIgnoreCase))
                    continue;

                string mainName = main.Name;
                var subNodes = browser.GetElements(main.ItemId);

                bool hasSubFolders = subNodes.Any(n => n.HasChildren && !n.IsItem);

                if (!result.Groups.ContainsKey(mainName))
                    result.Groups[mainName] = new Dictionary<string, List<string>>();

                if (!hasSubFolders)
                {
                    var tags = CollectTags(browser, main.ItemId);
                    result.Groups[mainName][mainName] = tags;
                    continue;
                }

                foreach (var sub in subNodes)
                {
                    string subName = sub.Name;

                    if (sub.IsItem)
                        continue;

                    var tags = CollectTags(browser, sub.ItemId);
                    result.Groups[mainName][subName] = tags;
                }
            }

            return result;
        }

        /// =====================================================================
        ///  FULL TAG LIST
        /// =====================================================================
        public List<string> GetFullTags(string channel, string mainGroup, string? subGroup = null)
        {
            if (!_store.BrowseCache.ContainsKey(channel))
                _store.BrowseCache[channel] = BrowseAndGroupDynamic(channel);

            var grouped = _store.BrowseCache[channel];

            if (!grouped.Groups.ContainsKey(mainGroup))
                return new List<string>();

            var main = grouped.Groups[mainGroup];

            if (string.IsNullOrEmpty(subGroup))
            {
                if (main.ContainsKey(mainGroup))
                    return main[mainGroup];

                var server = _clientManager.GetServer();
                if (server == null)
                    throw new Exception("OPC Server is not connected.");

                var browser = new OpcDaBrowserAuto(server);
                return CollectTags(browser, $"{channel}.{mainGroup}");
            }

            if (main.ContainsKey(subGroup))
                return main[subGroup];

            return new List<string>();
        }


        /// =====================================================================
        ///  COLLECT TAGS RECURSIVE
        /// =====================================================================
        private List<string> CollectTags(IOpcDaBrowser browser, string itemId)
        {
            var result = new List<string>();
            var nodes = browser.GetElements(itemId);

            foreach (var node in nodes)
            {
                if (node.IsItem)
                    result.Add(node.ItemId);

                if (node.HasChildren)
                    result.AddRange(CollectTags(browser, node.ItemId));
            }

            return result;
        }


        /// =====================================================================
        /// HELPER FUNCTIONS
        /// =====================================================================

        public List<string> GetChannels()
            => _store.BrowseCache.Keys.ToList();


        public List<string> GetMainGroups(string channel)
        {
            if (!_store.BrowseCache.ContainsKey(channel))
                return new List<string>();

            return _store.BrowseCache[channel].Groups.Keys.ToList();
        }


        public List<string> GetSubGroups(string channel, string mainGroup)
        {
            if (!_store.BrowseCache.ContainsKey(channel))
                return new List<string>();

            var groups = _store.BrowseCache[channel].Groups;

            if (!groups.ContainsKey(mainGroup))
                return new List<string>();

            return groups[mainGroup].Keys.ToList();
        }


        public List<string> GetTags(string channel, string mainGroup, string subGroup)
            => GetFullTags(channel, mainGroup, subGroup);
    }
}
