using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace DayZ_Server_Tool
{
    public sealed class PlayerRecord
    {
        public string Guid { get; set; } = "";
        public List<string> Names { get; set; } = new(); // newest first
        public List<string> Ips { get; set; } = new();   // newest first
        public DateTime LastSeen { get; set; }
    }

    /// <summary>Every player ever seen, saved to a JSON file.</summary>
    public sealed class PlayerHistory
    {
        private readonly string _path;
        private readonly Dictionary<string, PlayerRecord> _players = new(StringComparer.OrdinalIgnoreCase);

        public IEnumerable<PlayerRecord> All => _players.Values;

        public PlayerHistory(string path) => _path = path;

        public PlayerRecord? Find(string guid) => _players.GetValueOrDefault(guid);

        /// <summary>Loads the file. A damaged file is set aside, never overwritten, and reported by throwing.</summary>
        public void Load()
        {
            if (!File.Exists(_path)) return;

            try
            {
                var records = JsonConvert.DeserializeObject<List<PlayerRecord>>(File.ReadAllText(_path))
                              ?? throw new JsonException("The file is empty.");
                foreach (PlayerRecord record in records) _players[record.Guid] = record;
            }
            catch (JsonException ex)
            {
                string aside = $"{_path}.damaged-{DateTime.Now:yyyyMMdd-HHmmss}";
                File.Move(_path, aside);
                throw new InvalidDataException($"The player history could not be read and was moved to:\n{aside}\n\n{ex.Message}");
            }
        }

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

            // Write a temporary file first so a crash cannot leave half a history behind
            string temporary = _path + ".tmp";
            File.WriteAllText(temporary, JsonConvert.SerializeObject(_players.Values, Formatting.Indented));
            File.Move(temporary, _path, overwrite: true);
        }

        /// <summary>Records who is online now. Returns true if a player, name or IP is new.</summary>
        public bool Record(IEnumerable<OnlinePlayer> players, DateTime now)
        {
            bool changed = false;
            foreach (OnlinePlayer player in players)
            {
                if (player.Guid.Length == 0) continue; // still connecting, cannot be identified yet

                if (!_players.TryGetValue(player.Guid, out PlayerRecord? record))
                {
                    record = new PlayerRecord { Guid = player.Guid };
                    _players[player.Guid] = record;
                    changed = true;
                }

                changed |= PutFirst(record.Names, player.Name);
                changed |= PutFirst(record.Ips, player.Ip);
                record.LastSeen = now;
            }
            return changed;
        }

        private static bool PutFirst(List<string> values, string value)
        {
            if (values.Count > 0 && values[0] == value) return false;

            values.Remove(value);
            values.Insert(0, value);
            return true;
        }

        /// <summary>Search by any name or IP ever used, by GUID, or by SteamID64.</summary>
        public static bool Matches(string query, string guid, IEnumerable<string> names, IEnumerable<string> ips)
        {
            query = query.Trim();
            if (query.Length == 0) return true;

            if (query.Length == 17 && ulong.TryParse(query, out ulong steamId)
                && guid.Equals(SteamIdToGuid(steamId), StringComparison.OrdinalIgnoreCase)) return true;

            return guid.Contains(query, StringComparison.OrdinalIgnoreCase)
                || names.Any(name => name.Contains(query, StringComparison.OrdinalIgnoreCase))
                || ips.Any(ip => ip.Contains(query));
        }

        // A BattlEye GUID is the MD5 of "BE" followed by the SteamID64 as 8 little-endian bytes
        public static string SteamIdToGuid(ulong steamId)
        {
            byte[] input = Encoding.ASCII.GetBytes("BE").Concat(BitConverter.GetBytes(steamId)).ToArray();
            return Convert.ToHexString(MD5.HashData(input)).ToLowerInvariant();
        }
    }
}
