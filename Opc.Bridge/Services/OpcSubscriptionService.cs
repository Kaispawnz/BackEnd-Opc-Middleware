using System;
using System.Collections.Generic;
using System.Linq;
using TitaniumAS.Opc.Client.Da;

namespace Opc.Bridge.Services
{
    public class OpcSubscriptionService
    {
        private readonly OpcClientManager _manager;
        private OpcDaGroup? _group;

        public event Action<string, object>? OnValueChanged;

        public OpcSubscriptionService(OpcClientManager manager)
        {
            _manager = manager;
        }

        public List<string> GetSubscribedTags()
        {
            return _group?.Items.Select(i => i.ItemId).ToList() ?? new List<string>();
        }

        public void Subscribe(List<string> tags)
        {
            var server = _manager.GetServer();
            if (server == null || !server.IsConnected)
                throw new Exception("OPC not connected");

            var state = new OpcDaGroupState
            {
                IsActive = true,
                UpdateRate = TimeSpan.FromMilliseconds(1000),
                ClientHandle = new Random().Next(1, int.MaxValue),
                PercentDeadband = 0f,
                TimeBias = TimeSpan.Zero,
            };

            _group = server.AddGroup("SubGroup_" + Guid.NewGuid(), state);

            var defs = tags.Select(t => new OpcDaItemDefinition
            {
                ItemId = t,
                IsActive = true
            }).ToArray();

            var results = _group.AddItems(defs);

            for (int i = 0; i < results.Length; i++)
            {
                if (results[i].Error.Failed)
                    throw new Exception($"Subscribe failed: {tags[i]} → {results[i].Error}");
            }

            _group.ValuesChanged += (s, e) =>
            {
                foreach (var v in e.Values)
                {
                    OnValueChanged?.Invoke(v.Item.ItemId, v.Value);
                }
            };
        }
    }
}
