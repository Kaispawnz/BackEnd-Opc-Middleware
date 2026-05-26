using Opc.Bridge.DTOs;
using Opc.Bridge.Helpers;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using TitaniumAS.Opc.Client.Da;

namespace Opc.Bridge.Services
{
    public class OpcGroupFactory
    {
        private static readonly string[] EventKeywords;
        private static readonly string[] ExcludeKeywords;
        private static readonly string[] RealTimeKeywords;
        private static readonly string[] RealTimeExcludeKeywords;

        static OpcGroupFactory()
        {
            try
            {
                var keywords = IniHelper.GetValue("EventTagKeywords", "Plc.Memory,Qst.Reserve,Plc.Internal");
                EventKeywords = keywords.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                var excludes = IniHelper.GetValue("EventTagExcludeKeywords", "PositionX,PositionY");
                ExcludeKeywords = excludes.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                var rtKeywords = IniHelper.GetValue("RealTimeTagKeywords", "Plc.Memory,Plc.Status,PositionX,PositionY,_Connected");
                RealTimeKeywords = rtKeywords.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                var rtExcludes = IniHelper.GetValue("RealTimeTagExcludeKeywords", "");
                RealTimeExcludeKeywords = rtExcludes.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            }
            catch
            {
                EventKeywords = new[] { "Plc.Memory", "Qst.Reserve", "Plc.Internal" };
                ExcludeKeywords = new[] { "PositionX", "PositionY" };
                RealTimeKeywords = new[] { "Plc.Memory", "Plc.Status", "PositionX", "PositionY", "_Connected" };
                RealTimeExcludeKeywords = new string[0];
            }
        }

        private readonly OpcTagGroupStore _store;
        private readonly OpcBrowseService _browse;
        private readonly OpcClientManager _clientManager;
        private readonly DbSyncService _dbSync;
        private readonly OpcForwarderService _forwarder;

        public OpcGroupFactory(
            OpcTagGroupStore store,
            OpcBrowseService browse,
            OpcClientManager clientManager,
            DbSyncService dbSync,
            OpcForwarderService forwarder)
        {
            _store = store;
            _browse = browse;
            _clientManager = clientManager;
            _dbSync = dbSync;
            _forwarder = forwarder;
        }

        private string Key(string channel, string main, string? sub)
            => _store.MakeKey(channel, main, sub);

        /// <summary>
        /// สร้างหรือคืน ReadGroup ตาม Channel/Main/SubGroup
        /// </summary>
        public OpcDaGroup GetOrCreateReadGroup(string channel, string main, string? sub = null)
        {
            var key = Key(channel, main, sub);

            if (_store.ReadGroups.ContainsKey(key))
                return _store.ReadGroups[key];

            var tags = _browse.GetFullTags(channel, main, sub);

            var server = _clientManager.GetServer();
            if (server == null)
                throw new Exception("OPC Server is not connected.");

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
        public OpcDaGroup GetOrCreateWriteGroup(string channel, string main, string? sub = null)
        {
            var key = Key(channel, main, sub);

            if (_store.WriteGroups.ContainsKey(key))
                return _store.WriteGroups[key];

            var tags = _browse.GetFullTags(channel, main, sub);

            var server = _clientManager.GetServer();
            if (server == null)
                throw new Exception("OPC Server is not connected.");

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

            if (!_store.BrowseCache.ContainsKey(channel))
                throw new Exception($"Channel not found in BrowseCache: {channel}");

            var activeDevices = _dbSync.GetActiveDeviceNames();
            LogHelper.LogDebug($"[Subscribe] Channel: '{channel}', Active devices in DB: {string.Join(", ", activeDevices)}");

            // ⚠️ Check if the channel (device) is active in opc.opc_devices
            if (!activeDevices.Contains(channel))
            {
                LogHelper.LogDebug($"[Subscribe] Skipping entire channel/device subscription for '{channel}' as it is not present in opc.opc_devices.");
                return resultGroups;
            }

            var statusTags = new List<string> {
                $"{channel}\\_Connected"
            };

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

            // 🔄 Perform initial read for all subscribed groups in a background thread to populate cache without blocking startup
            System.Threading.Tasks.Task.Run(() =>
            {
                LogHelper.LogDebug($"[Subscribe] Performing initial background read for channel '{channel}' to populate cache...");
                foreach (var group in resultGroups)
                {
                    try
                    {
                        if (group.Items.Count > 0)
                        {
                            var values = group.Read(group.Items, OpcDaDataSource.Cache);
                            foreach (var v in values)
                            {
                                if (v.Error.Failed) continue;
                                string tag = v.Item.ItemId;
                                object? value = v.Value;
                                _dbSync.UpdateTagCache(tag, value, v.Quality.ToString(), v.Timestamp.LocalDateTime);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        LogHelper.LogError($"[Subscribe] Background initial read failed for group '{group.Name}' on channel '{channel}': {ex.Message}");
                    }
                }
                LogHelper.LogDebug($"[Subscribe] Initial background read complete for channel '{channel}'.");
            });

            return resultGroups;
        }

        private OpcDaGroup GetOrCreateStatusSubscriptionGroup(string channel, List<string> tags)
        {
            var key = $"STATUS_{channel}";
            if (_store.SubscribeGroups.ContainsKey(key))
                return _store.SubscribeGroups[key];

            var server = _clientManager.GetServer();
            if (server == null)
                throw new Exception("OPC Server is not connected.");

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
                    string tag = v.Item.ItemId;
                    object? value = v.Value;

                    _dbSync.UpdateTagCache(tag, value, v.Quality.ToString(), v.Timestamp.LocalDateTime);

                    if (IsEventTag(tag, value))
                    {
                        _dbSync.InsertEvent(tag, value, v.Timestamp.LocalDateTime);
                    }

                    if (IsRealTimeTag(tag, value))
                    {
                        _forwarder.SendUpdate(tag, value);
                    }
                }
            };

            _store.SubscribeGroups[key] = group;
            return group;
        }

        private string MakeGroupName(string channel, string main, string? sub)
        {
            return string.IsNullOrEmpty(sub)
                ? $"{channel}_{main}"
                : $"{channel}_{main}_{sub}";
        }

        /// <summary>
        /// สร้างหรือคืน SubscribeGroup
        /// </summary>
        public OpcDaGroup GetOrCreateSubscribeGroup(string channel, string main, string? sub = null)
        {
            var key = Key(channel, main, sub);

            if (_store.SubscribeGroups.ContainsKey(key))
                return _store.SubscribeGroups[key];

            var tags = _browse.GetFullTags(channel, main, sub);

            if (tags == null || tags.Count == 0)
                throw new Exception($"No tags found for {channel}/{main}/{sub}");

            string groupName = MakeGroupName(channel, main, sub);

            var server = _clientManager.GetServer();
            if (server == null)
                throw new Exception("OPC Server is not connected.");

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

            for (int i = 0; i < results.Length; i++)
            {
                if (results[i].Error.Failed)
                    LogHelper.LogDebug($"[Subscribe Error] {tags[i]} => {results[i].Error}");
            }

            group.ValuesChanged += (sender, eventArgs) =>
            {
                foreach (var v in eventArgs.Values)
                {
                    string tag = v.Item.ItemId;
                    object? value = v.Value;

                    _dbSync.UpdateTagCache(tag, value, v.Quality.ToString(), v.Timestamp.LocalDateTime);

                    if (IsEventTag(tag, value))
                    {
                        _dbSync.InsertEvent(tag, value, v.Timestamp.LocalDateTime);
                    }

                    if (IsRealTimeTag(tag, value))
                    {
                        _forwarder.SendUpdate(tag, value);
                    }
                }
            };

            _store.SubscribeGroups[key] = group;

            return group;
        }

        private bool IsEventTag(string tag, object? value)
        {
            if (tag.EndsWith("_Connected", StringComparison.OrdinalIgnoreCase))
                return true;

            bool isEvent = false;
            foreach (var kw in EventKeywords)
            {
                if (tag.Contains(kw))
                {
                    isEvent = true;
                    break;
                }
            }

            if (!isEvent) return false;

            if (value is double || value is float)
                return false;

            foreach (var ex in ExcludeKeywords)
            {
                if (tag.Contains(ex))
                    return false;
            }

            return true;
        }

        private bool IsRealTimeTag(string tag, object? value)
        {
            if (tag.EndsWith("_Connected", StringComparison.OrdinalIgnoreCase))
                return true;

            bool isRealTime = false;
            foreach (var kw in RealTimeKeywords)
            {
                if (tag.Contains(kw))
                {
                    isRealTime = true;
                    break;
                }
            }

            if (!isRealTime) return false;

            foreach (var ex in RealTimeExcludeKeywords)
            {
                if (tag.Contains(ex))
                    return false;
            }

            return true;
        }
    }
}
