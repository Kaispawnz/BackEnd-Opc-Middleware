using Microsoft.Owin.Hosting;
using OPCBridgeService.Core;
using OPCBridgeService.Helpers;
using System;
using System.Configuration;

namespace OPCBridgeService
{
    class Program
    {
        public static string baseUrl = ConfigurationManager.AppSettings["BaseUrl"] ?? "http://localhost:5011";
        public static readonly string forwardUrl = ConfigurationManager.AppSettings["ForwardUrl"] ?? "http://localhost:5010";

        static void Main(string[] args)
        {
            using (WebApp.Start<Startup>(baseUrl))
            {
                LogHelper.LogDebug($"[PRG] Bridge API Started: {baseUrl}");

                // :: เชื่อมต่อ OPC Server DA ของ Mitsubishi
                OpcCore.Client.Connect("Mitsubishi.MXOPC.7");

                // :: 
                OpcCore.InitializeServices();
                OpcCore.Browse.BuildChannelStructure();

                // -- Preview --
                //DevDebug.PreviewChannel();
                //DevDebug.PreviewTarget("SHU4W_01", "Sensor", "Input");

                // -- Subscribe Channel --
                //OpcCore.GroupFactory.SubscribeChannel("SHU4W_01");
                foreach (var channel in OpcCore.Store.BrowseCache.Keys) OpcCore.GroupFactory.SubscribeChannel(channel);

                OpcCore.Forwarder.Start();

                LogHelper.LogDebug("\nPress ENTER to exit...");
                Console.ReadLine();

                OpcCore.Forwarder.Stop();
            }
        }
    }
}
