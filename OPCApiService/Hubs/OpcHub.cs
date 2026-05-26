using Microsoft.AspNetCore.SignalR;
using OPCApiService.Helpers;
using OPCApiService.Services;

namespace OPCApiService.Hubs
{
    public class OpcHub : Hub
    {
        private readonly TagAliasService _alias;
        private readonly OpcBridgeClient _bridge;

        public OpcHub(TagAliasService alias, OpcBridgeClient bridge)
        {
            _alias = alias;
            _bridge = bridge;
        }

        // ----------------------------------------
        // SUBSCRIBE METHODS
        // ----------------------------------------
        public async Task SubscribeChannel(string channel)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, channel);
            LogHelper.LogDebug($"[HUB] {Context.ConnectionId} subscribed CHANNEL → {channel}");
        }

        public async Task SubscribeMainGroup(string channel, string main)
        {
            string key = $"{channel}.{main}";
            await Groups.AddToGroupAsync(Context.ConnectionId, key);
            LogHelper.LogDebug($"[HUB] {Context.ConnectionId} subscribed MAIN → {key}");
        }

        public async Task SubscribeSubGroup(string channel, string main, string sub)
        {
            string key = $"{channel}.{main}.{sub}";
            await Groups.AddToGroupAsync(Context.ConnectionId, key);
            LogHelper.LogDebug($"[HUB] {Context.ConnectionId} subscribed SUB → {key}");
        }

        public async Task SubscribeTag(string tag)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, tag);
            LogHelper.LogDebug($"[HUB] {Context.ConnectionId} subscribed TAG → {tag}");
        }

        public async Task SubscribeGroup(string group)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, group);
            LogHelper.LogDebug($"[HUB] {Context.ConnectionId} subscribed GROUP → {group}");
        }

        public async Task SubscribeListStatusChannel()
        {
            var res = await _bridge.GetChannelsAsync();
            var channels = res.Data ?? new List<string>();

            var aliases = new string[] { "connect", "itnIpAddress" };
            foreach (var channel in channels)
            {
                var tags = _alias.ResolveBatch(channel, aliases);
                foreach (var tag in tags)
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, tag);
                }
            }
            LogHelper.LogDebug($"[HUB] {Context.ConnectionId} subscribed LIST STATUS → {channels.Count} channels");
        }

        public async Task SubscribeAlias(string channel, string alias)
        {
            try
            {
                string fullTag = _alias.ResolveAlias(channel, alias);
                await Groups.AddToGroupAsync(Context.ConnectionId, fullTag);
                LogHelper.LogDebug($"[HUB] {Context.ConnectionId} subscribed ALIAS '{alias}' → {fullTag}");
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[HUB] SubscribeAlias Failed: {ex.Message}");
            }
        }

        public async Task SubscribeByIndex(string channel)
        {
            try
            {
                // Load Alias List from Config
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "tag-alias-index.json");
                if (!File.Exists(path))
                {
                    LogHelper.LogError($"[HUB] SubscribeByIndex Failed: Index file not found at {path}");
                    return;
                }

                string json = await File.ReadAllTextAsync(path);
                var aliases = System.Text.Json.JsonSerializer.Deserialize<List<string>>(json);

                if (aliases == null || aliases.Count == 0) return;

                var fullTags = _alias.ResolveBatch(channel, aliases);
                foreach (var tag in fullTags)
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, tag);
                }
                
                LogHelper.LogDebug($"[HUB] {Context.ConnectionId} subscribed INDEX ({aliases.Count} aliases) for CHANNEL {channel}");
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[HUB] SubscribeByIndex Failed: {ex.Message}");
            }
        }

        // ----------------------------------------
        // UNSUBSCRIBE METHODS
        // ----------------------------------------

        public async Task UnsubscribeChannel(string channel)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, channel);
            LogHelper.LogDebug($"[HUB] {Context.ConnectionId} unsubscribed CHANNEL → {channel}");
        }

        public async Task UnsubscribeMainGroup(string channel, string main)
        {
            string key = $"{channel}.{main}";
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, key);
            LogHelper.LogDebug($"[HUB] {Context.ConnectionId} unsubscribed MAIN → {key}");
        }

        public async Task UnsubscribeSubGroup(string channel, string main, string sub)
        {
            string key = $"{channel}.{main}.{sub}";
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, key);
            LogHelper.LogDebug($"[HUB] {Context.ConnectionId} unsubscribed SUB → {key}");
        }

        public async Task UnsubscribeTag(string tag)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, tag);
            LogHelper.LogDebug($"[HUB] {Context.ConnectionId} unsubscribed TAG → {tag}");
        }

        public async Task UnsubscribeGroup(string group)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, group);
            LogHelper.LogDebug($"[HUB] {Context.ConnectionId} unsubscribed GROUP → {group}");
        }

        public async Task UnsubscribeListStatusChannel()
        {
            var res = await _bridge.GetChannelsAsync();
            var channels = res.Data ?? new List<string>();

            var aliases = new string[] { "connect", "itnIpAddress" };
            foreach (var channel in channels)
            {
                var tags = _alias.ResolveBatch(channel, aliases);
                foreach (var tag in tags)
                {
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, tag);
                }
            }
            LogHelper.LogDebug($"[HUB] {Context.ConnectionId} unsubscribed LIST STATUS → {channels.Count} channels");
        }

        public async Task UnsubscribeAlias(string channel, string alias)
        {
            try
            {
                string fullTag = _alias.ResolveAlias(channel, alias);
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, fullTag);
                LogHelper.LogDebug($"[HUB] {Context.ConnectionId} unsubscribed ALIAS '{alias}' → {fullTag}");
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[HUB] UnsubscribeAlias Failed: {ex.Message}");
            }
        }

        public async Task UnsubscribeByIndex(string channel)
        {
            try
            {
                // Load Alias List from Config
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "tag-alias-index.json");
                if (!File.Exists(path)) return;

                string json = await File.ReadAllTextAsync(path);
                var aliases = System.Text.Json.JsonSerializer.Deserialize<List<string>>(json);

                if (aliases == null || aliases.Count == 0) return;

                var fullTags = _alias.ResolveBatch(channel, aliases);
                foreach (var tag in fullTags)
                {
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, tag);
                }

                LogHelper.LogDebug($"[HUB] {Context.ConnectionId} unsubscribed INDEX ({aliases.Count} aliases) for CHANNEL {channel}");
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[HUB] UnsubscribeByIndex Failed: {ex.Message}");
            }
        }
    }
}
