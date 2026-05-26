using System.Collections.Concurrent;

namespace OPCBridgeService.Services
{
    public class CacheService
    {
        private readonly ConcurrentDictionary<string, object> _cache =
            new ConcurrentDictionary<string, object>();

        public void Update(string tag, object value)
        {
            _cache[tag] = value;
        }

        public object Get(string tag)
        {
            object val;
            _cache.TryGetValue(tag, out val);
            return val;
        }
    }
}
