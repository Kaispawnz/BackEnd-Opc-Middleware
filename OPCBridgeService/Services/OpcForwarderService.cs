using Newtonsoft.Json;
using OPCBridgeService.Core;
using OPCBridgeService.Helpers;
using System;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Text;
using System.Threading;

namespace OPCBridgeService.Services
{
    public class OpcForwarderService : IDisposable
    {
        private readonly HttpClient _http = new HttpClient();
        private readonly string _apiUrl;

        private readonly ConcurrentQueue<string> _queue = new ConcurrentQueue<string>();
        private readonly Thread _worker;
        private bool _running = true;

        public OpcForwarderService(string apiUrl)
        {
            _apiUrl = apiUrl.TrimEnd('/');

            // background retry worker
            _worker = new Thread(RetryWorker)
            {
                IsBackground = true,
                Name = "OpcForwarderService-RetryWorker"
            };
            _worker.Start();
        }

        /// <summary>
        /// เริ่ม Forwarder → subscribe OPC events แล้วส่งต่อ real-time
        /// </summary>
        public void Start()
        {
            OpcCore.Subscription.OnValueChanged += (tag, value) =>
            {
                try
                {
                    OpcCore.Cache.Update(tag, value);
                    SendUpdate(tag, value);

                    LogHelper.LogDebug($"[Forwarder] {tag} = {value}");
                }
                catch (Exception ex)
                {
                    LogHelper.LogDebug($"[Forwarder Error] {ex.Message}");
                }
            };
            LogHelper.LogDebug("[Forwarder] Initialize Complete");
        }

        /// <summary>
        /// ส่งข้อมูล real-time → ถ้า fail → queue
        /// </summary>
        public void SendUpdate(string tag, object value)
        {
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
                    //LogHelper.LogDebug("[FORWARDER] API unavailable. Queueing...");
                    _queue.Enqueue(json);
                }
            }
            catch
            {
                //LogHelper.LogDebug("[FORWARDER] Connection failed. Queueing...");
                _queue.Enqueue(json);
            }
        }

        /// <summary>
        /// พยายามส่ง queue ซ้ำเรื่อย ๆ
        /// </summary>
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
                            //LogHelper.LogDebug("[Forwarder] Retry success");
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
            Thread.Sleep(300);
        }

        public void Dispose()
        {
            Stop();
            _http.Dispose();
        }
    }
}
