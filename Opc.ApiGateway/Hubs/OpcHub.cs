using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Opc.ApiGateway.Data;
using Opc.ApiGateway.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Opc.ApiGateway.Hubs
{
    public class OpcHub : Hub
    {
        private readonly TagAliasService _alias;
        private readonly OpcGatewayDbContext _db;

        public OpcHub(TagAliasService alias, OpcGatewayDbContext db)
        {
            _alias = alias;
            _db = db;
        }

        public async Task SubscribeChannel(string channel)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, channel);
        }

        public async Task SubscribeMainGroup(string channel, string main)
        {
            string key = $"{channel}.{main}";
            await Groups.AddToGroupAsync(Context.ConnectionId, key);
        }

        public async Task SubscribeSubGroup(string channel, string main, string sub)
        {
            string key = $"{channel}.{main}.{sub}";
            await Groups.AddToGroupAsync(Context.ConnectionId, key);
        }

        public async Task SubscribeTag(string tag)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, tag);
        }

        public async Task SubscribeGroup(string group)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, group);
        }

        public async Task SubscribeListStatusChannel()
        {
            try
            {
                var channels = await _db.Devices.Select(d => d.DeviceName).ToListAsync();
                var aliases = new string[] { "connect", "itnIpAddress" };
                
                foreach (var channel in channels)
                {
                    var tags = _alias.ResolveBatch(channel, aliases);
                    foreach (var tag in tags)
                    {
                        await Groups.AddToGroupAsync(Context.ConnectionId, tag);
                    }
                }
            }
            catch (Exception ex)
            {
                // Log or handle
            }
        }

        public async Task SubscribeAlias(string channel, string alias)
        {
            try
            {
                string fullTag = _alias.ResolveAlias(channel, alias);
                await Groups.AddToGroupAsync(Context.ConnectionId, fullTag);
            }
            catch
            {
                // ignore or log
            }
        }

        public async Task SubscribeByIndex(string channel)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "tag-alias-index.json");
                if (!File.Exists(path))
                {
                    path = Path.Combine(Directory.GetCurrentDirectory(), "Config", "tag-alias-index.json");
                }

                if (!File.Exists(path)) return;

                string json = await File.ReadAllTextAsync(path);
                var aliases = JsonSerializer.Deserialize<List<string>>(json);

                if (aliases == null || aliases.Count == 0) return;

                var fullTags = _alias.ResolveBatch(channel, aliases);
                foreach (var tag in fullTags)
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, tag);
                }
            }
            catch
            {
                // ignore
            }
        }

        // ----------------------------------------
        // UNSUBSCRIBE METHODS
        // ----------------------------------------

        public async Task UnsubscribeChannel(string channel)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, channel);
        }

        public async Task UnsubscribeMainGroup(string channel, string main)
        {
            string key = $"{channel}.{main}";
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, key);
        }

        public async Task UnsubscribeSubGroup(string channel, string main, string sub)
        {
            string key = $"{channel}.{main}.{sub}";
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, key);
        }

        public async Task UnsubscribeTag(string tag)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, tag);
        }

        public async Task UnsubscribeGroup(string group)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, group);
        }

        public async Task UnsubscribeListStatusChannel()
        {
            try
            {
                var channels = await _db.Devices.Select(d => d.DeviceName).ToListAsync();
                var aliases = new string[] { "connect", "itnIpAddress" };
                
                foreach (var channel in channels)
                {
                    var tags = _alias.ResolveBatch(channel, aliases);
                    foreach (var tag in tags)
                    {
                        await Groups.RemoveFromGroupAsync(Context.ConnectionId, tag);
                    }
                }
            }
            catch
            {
                // ignore
            }
        }

        public async Task UnsubscribeAlias(string channel, string alias)
        {
            try
            {
                string fullTag = _alias.ResolveAlias(channel, alias);
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, fullTag);
            }
            catch
            {
                // ignore
            }
        }

        public async Task UnsubscribeByIndex(string channel)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "tag-alias-index.json");
                if (!File.Exists(path))
                {
                    path = Path.Combine(Directory.GetCurrentDirectory(), "Config", "tag-alias-index.json");
                }

                if (!File.Exists(path)) return;

                string json = await File.ReadAllTextAsync(path);
                var aliases = JsonSerializer.Deserialize<List<string>>(json);

                if (aliases == null || aliases.Count == 0) return;

                var fullTags = _alias.ResolveBatch(channel, aliases);
                foreach (var tag in fullTags)
                {
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, tag);
                }
            }
            catch
            {
                // ignore
            }
        }
    }
}
