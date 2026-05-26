using System;

namespace Opc.Bridge.Helpers
{
    public static class DeviceHelper
    {
        private static readonly string[] Devices = {
            "APP-LIFT-CV",
            "APP-SHU01",
            "APP-SHU02",
            "PLC-MAIN-SHU-RACK",
            "PLC-MAIN-SRM-BOX",
            "PLC-SHU01",
            "PLC-SHU02"
        };

        /// <summary>
        /// ดึงชื่อ Device จาก Tag Name
        /// </summary>
        public static string GetDeviceName(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return "UNKNOWN";

            // 1. หาแมตช์ตามชื่อของ Device ที่ลงทะเบียนไว้
            foreach (var device in Devices)
            {
                if (tag.StartsWith(device, StringComparison.OrdinalIgnoreCase))
                {
                    return device;
                }
            }

            // 2. Fallback: แยกคำจากจุด ทับ หรือขีดล่างตัวแรก
            int dotIndex = tag.IndexOf('.');
            if (dotIndex > 0) return tag.Substring(0, dotIndex);

            int slashIndex = tag.IndexOf('\\');
            if (slashIndex > 0) return tag.Substring(0, slashIndex);

            int underIndex = tag.IndexOf('_');
            if (underIndex > 0) return tag.Substring(0, underIndex);

            return "UNKNOWN";
        }
    }
}
