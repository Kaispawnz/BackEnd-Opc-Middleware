using Microsoft.Extensions.DependencyInjection;
using Opc.Bridge.Services;
using Opc.Bridge.DTOs;
using System;
using Topshelf;

namespace Opc.Bridge
{
    class Program
    {
        static void Main(string[] args)
        {
            var services = new ServiceCollection();

            ConfigureServices(services);

            var serviceProvider = services.BuildServiceProvider();

            HostFactory.Run(x =>
            {
                x.Service<BridgeEngine>(s =>
                {
                    s.ConstructUsing(name => serviceProvider.GetRequiredService<BridgeEngine>());
                    s.WhenStarted(tc => tc.Start());
                    s.WhenStopped(tc => tc.Stop());
                });

                x.RunAsLocalSystem();

                x.SetDescription("OPC DA Bridge Service for ZerEasyIce");
                x.SetDisplayName("Opc.Bridge");
                x.SetServiceName("Opc.Bridge");
            });
        }

        private static void ConfigureServices(IServiceCollection services)
        {
            // Core Services
            services.AddSingleton<OpcClientManager>();
            services.AddSingleton<OpcSubscriptionService>();
            services.AddSingleton<OpcTagGroupStore>();
            services.AddSingleton<OpcBrowseService>();
            services.AddSingleton<OpcGroupFactory>();
            services.AddSingleton<DbSyncService>();
            services.AddSingleton<OpcForwarderService>();

            // Engine
            services.AddSingleton<BridgeEngine>();
        }
    }
}
