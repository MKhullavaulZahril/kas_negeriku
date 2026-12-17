using System.Collections.Generic;

namespace BT
{
    /// <summary>Memori bersama untuk node-node dalam satu tree.</summary>
    public class Blackboard
    {
        private readonly Dictionary<string, object> data = new Dictionary<string, object>();

        public void Set<T>(string key, T value) { data[key] = value; }

        public T Get<T>(string key, T fallback = default)
        {
            return data.TryGetValue(key, out var v) && v is T t ? t : fallback;
        }

        public bool Has(string key) { return data.ContainsKey(key); }
        public void Remove(string key) { data.Remove(key); }
    }

    /// <summary>Kunci-kunci blackboard yang dipakai NPC.</summary>
    public static class BB
    {
        public const string SeesPlayer = "seesPlayer";
        public const string HasLastKnown = "hasLastKnown";
        public const string LastKnown = "lastKnown";
    }
}
