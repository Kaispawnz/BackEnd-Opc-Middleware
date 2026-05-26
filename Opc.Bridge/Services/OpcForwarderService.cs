using Newtonsoft.Json;
using Opc.Bridge.Helpers;
using System;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Text;
using System.Threading;

namespace Opc.Bridge.Services
{
    public class OpcForwarderService : IDisposable
    {
        private readonly HttpClient _http = new HttpClient();
        private readonly string _apiUrl;
        private readonly bool _enabled;

        private readonly ConcurrentQueue<string> _queue = new ConcurrentQueue<string>();
        private readonly Thread? _worker;
        private bool _running = false;

        public OpcForwarderService()
        {
            _apiUrl = IniHelper.GetValue("ForwardUrl", "http://localhost:5020").TrimEnd('/');
            string enabledStr = IniHelper.GetValue("EnableRealTimeForwarding", "false");
            _enabled = bool.TryParse(enabledStr, out bool res) && res;

            if (_enabled)
            {
                _running = true;
                _worker = new Thread(RetryWorker)
                {
                    IsBackground = true,
                    Name = "OpcForwarderService-RetryWorker"
                };
                _worker.Start();
                LogHelper.LogDebug($"[Forwarder] Initialized targeting {_apiUrl}");
            }
            else
            {
                LogHelper.LogDebug("[Forwarder] Real-time forwarding is disabled.");
            }
        }

        public void SendUpdate(string tag, object? value)
        {
            if (!_enabled) return;

            var payload = new
            {
                tag,
                value,
                time = DateTime.Now
            };

            string json = JsonConvert.SerializeObject(payload);

            try
            {
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = _http.PostAsync($"{_apiUrl}/api/opc/update", content).Result;

                if (!response.IsSuccessStatusCode)
                {
                    _queue.Enqueue(json);
                }
            }
            catch
            {
                _queue.Enqueue(json);
            }
        }

        private void RetryWorker()
        {
            while (_running)
            {
                try
                {
                    if (_queue.TryPeek(out var json))
                    {
                        var content = new StringContent(json, Encoding.UTF8, "application/json");
                        var response = _http.PostAsync($"{_apiUrl}/api/opc/update", content).Result;

                        if (response.IsSuccessStatusCode)
                        {
                            _queue.TryDequeue(out _);
                        }
                    }
                }
                catch
                {
                    // ignore
                }

                Thread.Sleep(2000);
            }
        }

        public void Stop()
        {
            _running = false;
            if (_worker != null)
            {
                _worker.Join(300);
            }
        }

        public void Dispose()
        {
            Stop();
            _http.Dispose();
        }
    }
}
