using OPCBridgeService.Core;
using OPCBridgeService.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Remoting.Channels;
using TitaniumAS.Opc.Client.Da;
using TitaniumAS.Opc.Client.Da.Browsing;

namespace OPCBridgeService.Helpers
{
    public class DevDebug
    {
        private readonly OpcTagGroupStore _store;

        public DevDebug(OpcTagGroupStore store)
        {
            _store = store;
        }

        public static void PreviewChannel()
        {
            var channels = OpcCore.Browse.GetChannels();

            LogHelper.LogDebug($"\n\t[#] (ChannelAll = {channels.Count})");
            foreach (var item in channels)
            {
                LogHelper.LogDebug($"\t |  {item}");
            }
            LogHelper.LogDebug("");
        }

        public static void PreviewTarget(string channelName, string mainGroupName, string subGroupName)
        {
            var mainGroups = OpcCore.Browse.GetMainGroups(channelName);
            var subGroups = OpcCore.Browse.GetSubGroups(channelName, mainGroupName);
            var tags = OpcCore.Browse.GetTags(channelName, mainGroupName, subGroupName);

            LogHelper.LogDebug($"\n\t[#] (SelectChannel: {channelName}, mainGroupsCount = {mainGroups.Count})");
            foreach (var item in mainGroups)
            {
                LogHelper.LogDebug($"\t |  {item}");
            }
            LogHelper.LogDebug($"\n\t[#] (SelectChannel: {channelName}, mainGroup = {mainGroupName}, subGroupsCount = {subGroups.Count})");
            foreach (var item in subGroups)
            {
                LogHelper.LogDebug($"\t |  {item}");
            }
            LogHelper.LogDebug($"\n\t[#] (SelectChannel: {channelName}, mainGroup = {mainGroupName}, subGroups = {subGroupName}, tagsCount = {tags.Count})");
            foreach (var item in tags)
            {
                LogHelper.LogDebug($"\t |  {item}");
            }
            LogHelper.LogDebug("");
        }

        public void TestRead()
        {
            LogHelper.LogDebug("===== TEST READ Memory5 =====");

            var factory = OpcCore.GroupFactory;

            var group = factory.GetOrCreateReadGroup("SHU4W_01", "Plc", "Memory5");

            var values = group.Read(group.Items, OpcDaDataSource.Device);

            foreach (var v in values)
                LogHelper.LogDebug($"{v.Item.ItemId} = {v.Value}");

            LogHelper.LogDebug("");
        }

        public void TestWrite()
        {
            LogHelper.LogDebug("===== TEST WRITE Qst.Reserve.Username =====");

            var factory = OpcCore.GroupFactory;
            var group = factory.GetOrCreateWriteGroup("SHU4W_01", "Qst", "Reserve");

            var item = group.Items.First(i => i.ItemId.EndsWith("Username"));

            group.Write(new[] { item }, new object[] { "TESTDEBUG" });

            LogHelper.LogDebug("Write Completed.\n");
        }

        public void TestSubscribe()
        {
            LogHelper.LogDebug("===== TEST SUBSCRIBE Sensor.Input =====");

            var factory = OpcCore.GroupFactory;
            var group = factory.GetOrCreateSubscribeGroup("SHU4W_01", "Sensor", "Input");

            group.ValuesChanged += (s, e) =>
            {
                foreach (var v in e.Values)
                    LogHelper.LogDebug($"[SUB] {v.Item.ItemId} = {v.Value}");
            };

            LogHelper.LogDebug("Waiting for live values...\n");
        }

        public void ShowAllChannels()
        {
            LogHelper.LogDebug("===== CHANNEL LIST =====");
            foreach (var channel in OpcCore.Store.BrowseCache.Keys)
            {
                LogHelper.LogDebug($"Channel: {channel}");
            }
            LogHelper.LogDebug("========================\n");
        }
    }
}
