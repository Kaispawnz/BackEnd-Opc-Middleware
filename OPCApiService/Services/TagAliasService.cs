using System.Text.Json;

namespace OPCApiService.Services
{
    public class TagAliasService
    {
        private readonly Dictionary<string, string> _alias;

        public TagAliasService(IWebHostEnvironment env)
        {
            string path = Path.Combine(env.ContentRootPath, "Config", "tag-alias.json");

            if (!File.Exists(path))
                throw new Exception("tag-alias.json not found!");

            var json = File.ReadAllText(path);

            _alias = JsonSerializer.Deserialize<Dictionary<string, string>>(json)
                     ?? new Dictionary<string, string>();
        }

        public bool Exists(string alias)
            => _alias.ContainsKey(alias);

        public string ResolveAlias(string channel, string alias)
        {
            if (!_alias.TryGetValue(alias, out string? suffix))
                throw new Exception($"Unknown alias '{alias}'");

            if (suffix.StartsWith("\\"))
                return $"{channel}{suffix}";

            return $"{channel}.{suffix}";
        }

        public List<string> ResolveBatch(string channel, IEnumerable<string> aliases)
        {
            var result = new List<string>();

            foreach (var alias in aliases)
            {
                if (!_alias.TryGetValue(alias, out string? suffix))
                    throw new Exception($"Unknown alias '{alias}'");

                if (suffix.StartsWith("\\"))
                    result.Add($"{channel}{suffix}");
                else
                    result.Add($"{channel}.{suffix}");
            }

            return result;
        }

        public Dictionary<string, object> ResolveBatchWrite(string channel, Dictionary<string, object> aliasValues)
        {
            var result = new Dictionary<string, object>();

            foreach (var kv in aliasValues)
            {
                if (!_alias.TryGetValue(kv.Key, out string? suffix))
                    throw new Exception($"Unknown alias '{kv.Key}'");

                string fullTag = suffix.StartsWith("\\") 
                    ? $"{channel}{suffix}" 
                    : $"{channel}.{suffix}";

                result[fullTag] = kv.Value;
            }

            return result;
        }

        public IReadOnlyDictionary<string, string> GetAll()
            => _alias;



        public string? GetAliasBySuffix(string suffix)
        {
            // Reverse lookup: Find Key where Value == suffix
            // This assumes suffixes are unique, or at least we return the first match.
            return _alias.FirstOrDefault(x => x.Value.Equals(suffix, StringComparison.OrdinalIgnoreCase)).Key;
        }

    }
}
