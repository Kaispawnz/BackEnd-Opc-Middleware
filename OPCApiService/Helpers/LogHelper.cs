using System.Diagnostics;

namespace OPCApiService.Helpers
{
    public static class LogHelper
    {
        // แอตทริบิวต์นี้บอก Compiler ว่า "ถ้าไม่มีสัญลักษณ์ DEBUG ให้ลบการเรียกใช้ฟังก์ชันนี้ทิ้งไปเลย"
        [Conditional("DEBUG")]
        public static void LogDebug(string message)
        {
            Console.WriteLine(message);
        }

        public static void LogError(string message)
        {
            Console.WriteLine($"[ERROR] {message}");
        }

        public static void LogWarning(string message)
        {
            Console.WriteLine($"[WARN] {message}");
        }
    }
}
