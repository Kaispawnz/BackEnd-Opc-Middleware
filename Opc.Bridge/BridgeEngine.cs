using Newtonsoft.Json;
using Opc.Bridge.Helpers;
using Opc.Bridge.Services;
using Opc.Bridge.DTOs;
using System;
using System.Configuration;
using System.Threading;

namespace Opc.Bridge
{
    public class BridgeEngine
    {
        private readonly OpcClientManager _client;
        private readonly OpcBrowseService _browse;
        private readonly OpcGroupFactory _groupFactory;
        private readonly OpcTagGroupStore _store;
        private readonly DbSyncService _dbSync;

        private Thread? _commandPollThread;
        private bool _running = false;

        public BridgeEngine(
            OpcClientManager client,
            OpcBrowseService browse,
            OpcGroupFactory groupFactory,
            OpcTagGroupStore store,
            DbSyncService dbSync)
        {
            _client = client;
            _browse = browse;
            _groupFactory = groupFactory;
            _store = store;
            _dbSync = dbSync;
        }

        public void Start()
        {
            try
            {
                LogHelper.LogDebug("[Engine] Starting Bridge Service...");
                _running = true;

                // 1. Connect to OPC
                string opcProgId = IniHelper.GetValue("OpcProgId", "Mitsubishi.MXOPC.7");
                _client.Connect(opcProgId);

                // 2. Build Channel Structure
                _browse.BuildChannelStructure();

                // 3. Subscribe channels
                foreach (var channel in _store.BrowseCache.Keys)
                {
                    LogHelper.LogDebug($"[Engine] Loop subscribing channel: '{channel}'");
                    _groupFactory.SubscribeChannel(channel);
                }

                // 4. Start Outbound Command Polling
                _commandPollThread = new Thread(CommandPollLoop)
                {
                    IsBackground = true,
                    Name = "OpcBridge-CommandPollThread"
                };
                _commandPollThread.Start();

                LogHelper.LogDebug("[Engine] Bridge Service Started Successfully.");
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[Engine] Error during service startup: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        public void Stop()
        {
            try
            {
                LogHelper.LogDebug("[Engine] Stopping Bridge Service...");

                _running = false;
                if (_commandPollThread != null)
                {
                    _commandPollThread.Join(500);
                    _commandPollThread = null;
                }

                _client.Disconnect();

                LogHelper.LogDebug("[Engine] Bridge Service Stopped Successfully.");
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"[Engine] Error during service shutdown: {ex.Message}");
            }
        }

        private void CommandPollLoop()
        {
            while (_running)
            {
                try
                {
                    var pending = _dbSync.GetPendingCommands();
                    foreach (var cmd in pending)
                    {
                        if (!_running) break;

                        // Mark as Processing
                        _dbSync.UpdateCommandStatus(cmd.CommandId, "Processing");

                        try
                        {
                            object? value = null;
                            if (cmd.ValueJson != null)
                            {
                                value = JsonConvert.DeserializeObject(cmd.ValueJson);
                            }

                            // Write to OPC
                            _client.WriteItem(cmd.Tag, value);

                            // Mark as Completed
                            _dbSync.UpdateCommandStatus(cmd.CommandId, "Completed");
                            LogHelper.LogDebug($"[Engine] Executed command {cmd.CommandId}: {cmd.Tag} = {cmd.ValueJson}");
                        }
                        catch (Exception ex)
                        {
                            LogHelper.LogError($"[Engine] Failed to execute command {cmd.CommandId} for {cmd.Tag}: {ex.Message}");
                            _dbSync.UpdateCommandStatus(cmd.CommandId, "Failed", ex.Message);
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogHelper.LogError($"[Engine] CommandPollLoop error: {ex.Message}");
                }

                Thread.Sleep(150); // Poll every 150ms
            }
        }
    }
}
