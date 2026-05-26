using OPCBridgeService.DTOs;
using OPCBridgeService.Helpers;
using OPCBridgeService.Services;

namespace OPCBridgeService.Core
{
    public static class OpcCore
    {
        // Client สำหรับ Connect / ReadItem / WriteItem
        public static readonly OpcClientManager Client = new OpcClientManager();

        // Cache สำหรับเก็บค่าจาก Subscribe
        public static readonly CacheService Cache = new CacheService();

        // Subscription Service (จับค่าเปลี่ยน)
        public static readonly OpcSubscriptionService Subscription = new OpcSubscriptionService(Client);

        // เก็บโครงสร้าง Channel → MainGroup → SubGroup → Tags
        public static readonly OpcTagGroupStore Store = new OpcTagGroupStore();

        // Browse Service (ต้องใช้ Store)
        public static OpcBrowseService Browse { get; private set; }

        // Group Factory (สำหรับสร้าง ReadGroup/WriteGroup/SubscribeGroup)
        public static OpcGroupFactory GroupFactory { get; private set; }

        public static OpcForwarderService Forwarder { get; private set; }

        //public static DevDebug DevDebug { get; private set; }

        // ต้องเรียกหลังจาก Connect()
        public static void InitializeServices()
        {
            var server = Client.GetServer();

            Browse = new OpcBrowseService(Store);
            //DevDebug = new DevDebug(Store);
            GroupFactory = new OpcGroupFactory(Store, Browse);
            Forwarder = new OpcForwarderService(Program.forwardUrl);

            LogHelper.LogDebug("[Core] Initialize Complete");
        }
    }
}
