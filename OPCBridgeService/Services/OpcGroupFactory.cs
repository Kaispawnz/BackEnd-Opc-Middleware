using OPCBridgeService.Core;
using OPCBridgeService.DTOs;
using OPCBridgeService.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using TitaniumAS.Opc.Client.Da;

namespace OPCBridgeService.Services
{
    public class OpcGroupFactory
    {
        private readonly OpcTagGroupStore _store;
        private readonly OpcBrowseService _browse;

        public OpcGroupFactory(OpcTagGroupStore store, OpcBrowseService browse)
        {
            _store = store;
            _browse = browse;
        }

        private string Key(string channel, string main, string sub)
            => _store.MakeKey(channel, main, sub);

        /// <summary>
        /// สร้างหรือคืน ReadGroup ตาม Channel/Main/SubGroup
        /// </summary>
        public OpcDaGroup GetOrCreateReadGroup(string channel, string main, string sub = null)
        {
            var key = Key(channel, main, sub);

            if (_store.ReadGroups.ContainsKey(key))
                return _store.ReadGroups[key];

            var tags = _browse.GetFullTags(channel, main, sub);

            var server = OpcCore.Client.GetServer();
            var group = server.AddGroup($"Read_{key}");
            group.IsActive = true;

            var defs = tags.Select(t => new OpcDaItemDefinition
            {
                ItemId = t,
                IsActive = true
            }).ToArray();

            group.AddItems(defs);

            _store.ReadGroups[key] = group;
            return group;
        }

        /// <summary>
        /// สร้างหรือคืน WriteGroup
        /// </summary>
        public OpcDaGroup GetOrCreateWriteGroup(string channel, string main, string sub = null)
        {
            var key = Key(channel, main, sub);

            if (_store.WriteGroups.ContainsKey(key))
                return _store.WriteGroups[key];

            var tags = _browse.GetFullTags(channel, main, sub);

            var server = OpcCore.Client.GetServer();
            var group = server.AddGroup($"Write_{key}");
            group.IsActive = true;

            var defs = tags.Select(t => new OpcDaItemDefinition
            {
                ItemId = t,
                IsActive = true
            }).ToArray();

            group.AddItems(defs);

            _store.WriteGroups[key] = group;
            return group;
        }

        public List<OpcDaGroup> SubscribeChannel(string channel)
        {
            var resultGroups = new List<OpcDaGroup>();

            // ต้องมาจาก BrowseCache เท่านั้น
            if (!_store.BrowseCache.ContainsKey(channel))
                throw new Exception($"Channel not found in BrowseCache: {channel}");

            // [FIX] Explicitly subscribe to "System" or "Critical" tags that might be missed by automatic browsing
            // These tags are crucial for the "Select Channel" monitor page.
            var statusTags = new List<string> {
                $"{channel}\\_Connected",
                $"{channel}.Plc.Internal.IPAddress"
            };
            
            // Create a special group for status tags if needed, or just ensure they are in a group
            var statusGroup = GetOrCreateStatusSubscriptionGroup(channel, statusTags);
            resultGroups.Add(statusGroup);

            var grouped = _store.BrowseCache[channel];

            foreach (var main in grouped.Groups)
            {
                string mainGroup = main.Key;

                foreach (var sub in main.Value.Keys)
                {
                    var group = GetOrCreateSubscribeGroup(channel, mainGroup, sub);
                    resultGroups.Add(group);
                }
            }

            return resultGroups;
        }

        private OpcDaGroup GetOrCreateStatusSubscriptionGroup(string channel, List<string> tags)
        {
            var key = $"STATUS_{channel}";
            if (_store.SubscribeGroups.ContainsKey(key))
                return _store.SubscribeGroups[key];

            var server = OpcCore.Client.GetServer();
            var group = server.AddGroup(key);

            group.IsActive = true;
            group.IsSubscribed = true;
            group.UpdateRate = TimeSpan.FromMilliseconds(500);

            var defs = tags.Select(t => new OpcDaItemDefinition { ItemId = t, IsActive = true }).ToArray();
            var results = group.AddItems(defs);

            for (int i = 0; i < results.Length; i++)
            {
                if (results[i].Error.Failed)
                    LogHelper.LogDebug($"[Status Sub Error] {tags[i]} => {results[i].Error}");
            }

            group.ValuesChanged += (sender, eventArgs) =>
            {
                foreach (var v in eventArgs.Values)
                {
                    OpcCore.Cache.Update(v.Item.ItemId, v.Value);
                    OpcCore.Forwarder.SendUpdate(v.Item.ItemId, v.Value);
                }
            };

            _store.SubscribeGroups[key] = group;
            return group;
        }

        private string MakeGroupName(string channel, string main, string sub)
        {
            return string.IsNullOrEmpty(sub)
                ? $"{channel}_{main}"
                : $"{channel}_{main}_{sub}";
        }

        /// <summary>
        /// สร้างหรือคืน SubscribeGroup
        /// </summary>
        public OpcDaGroup GetOrCreateSubscribeGroup(string channel, string main, string sub = null)
        {
            var key = Key(channel, main, sub);

            if (_store.SubscribeGroups.ContainsKey(key))
                return _store.SubscribeGroups[key];

            var tags = _browse.GetFullTags(channel, main, sub);

            //LogHelper.LogDebug($"[Create Sub Group] {key} / Count={tags.Count}");
            if (tags == null || tags.Count == 0)
                throw new Exception($"No tags found for {channel}/{main}/{sub}");

            string groupName = MakeGroupName(channel, main, sub);

            var server = OpcCore.Client.GetServer();
            var group = server.AddGroup(groupName);

            group.IsActive = true;
            group.IsSubscribed = true;
            group.UpdateRate = TimeSpan.FromMilliseconds(200);

            var defs = tags.Select(t => new OpcDaItemDefinition
            {
                ItemId = t,
                IsActive = true
            }).ToArray();

            var results = group.AddItems(defs);

            // ตรวจ error
            for (int i = 0; i < results.Length; i++)
            {
                if (results[i].Error.Failed)
                    LogHelper.LogDebug($"[Subscribe Error] {tags[i]} => {results[i].Error}");
            }

            // -----------------------
            // เพิ่ม EVENT HANDLER
            // -----------------------
            group.ValuesChanged += (sender, eventArgs) =>
            {
                foreach (var v in eventArgs.Values)
                {
                    string tag = v.Item.ItemId;
                    object value = v.Value;

                    // อัพเดท Cache
                    OpcCore.Cache.Update(tag, value);

                    // ส่งไปยัง API (.NET8)
                    OpcCore.Forwarder.SendUpdate(tag, value);

                    //LogHelper.LogDebug($"[Sub] {tag} = {value}");
                }
            };

            _store.SubscribeGroups[key] = group;

            //LogHelper.LogDebug($"[Subscribe Group Created] {groupName} ({group.Items.Count} items)");

            return group;
        }
    }
}
