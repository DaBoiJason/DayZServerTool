using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DayZ_Server_Tool
{
    public enum SettingKind { Text, Number, Choice, TextChoice, Array }

    /// <summary>One variable of serverDZ.cfg that the editor knows about.</summary>
    public sealed record SettingInfo(string Name, SettingKind Kind, bool Additional, string Description, params string[] Choices)
    {
        public string FileName => Kind == SettingKind.Array ? Name + "[]" : Name;

        /// <summary>The value as written in the file, turned into what the editor shows.</summary>
        public string ToDisplay(string raw) => Kind switch
        {
            SettingKind.Text or SettingKind.TextChoice => raw.Length >= 2 && raw.StartsWith('"') && raw.EndsWith('"') ? raw[1..^1] : raw,
            SettingKind.Array => Regex.Replace(raw.TrimStart('{').TrimEnd('}'), @"\s*[\r\n]+\s*", " ").Trim(),
            _ => raw
        };

        /// <summary>Turns an edited value back into file syntax. Returns null and a reason if it is not valid.</summary>
        public string? ToRaw(string value, out string problem)
        {
            problem = "";
            if (value.Contains('\r') || value.Contains('\n')) problem = "cannot contain line breaks (type \\n instead)";
            else if (Kind is SettingKind.Text or SettingKind.TextChoice)
            {
                if (value.Contains('"')) problem = "cannot contain double quotes";
                else return $"\"{value}\"";
            }
            else if (Kind == SettingKind.Array)
            {
                if (value.Count(c => c == '"') % 2 != 0 || value.IndexOfAny(new[] { '{', '}', ';' }) >= 0)
                    problem = "must look like \"line1\",\"line2\"";
                else return $"{{ {value.Trim()} }}";
            }
            else
            {
                string number = value.Trim();
                if (number is "true" or "false" || double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                    return number;
                problem = "must be a number (use a dot for decimals)";
            }
            return null;
        }
    }

    /// <summary>Reads and changes values in a DayZ server config without touching anything else in it.</summary>
    public static class ServerConfig
    {
        public sealed record Entry(string Name, bool IsArray, int Start, int Length, string Raw);

        /// <summary>Every "name = value;" in the file that is not inside a comment. The first one of a name wins.</summary>
        public static Dictionary<string, Entry> Read(string text)
        {
            string masked = Mask(text);
            var entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            foreach (Match match in Regex.Matches(masked, @"\b(?<name>[A-Za-z_]\w*)[ \t]*(?<array>\[\])?[ \t]*=\s*(?<value>\{[^{}]*\}|[^;{}\r\n]+?)[ \t]*;"))
            {
                Group value = match.Groups["value"];
                string name = match.Groups["name"].Value;
                entries.TryAdd(name, new Entry(name, match.Groups["array"].Success, value.Index, value.Length, text.Substring(value.Index, value.Length)));
            }
            return entries;
        }

        /// <summary>Replaces the given values. Variables the file does not have yet are added.</summary>
        public static string Apply(string text, IReadOnlyList<(string Name, bool IsArray, string Raw)> changes)
        {
            Dictionary<string, Entry> entries = Read(text);
            var result = new StringBuilder(text);
            var missing = new List<(string Name, bool IsArray, string Raw)>();

            // From the end of the file backwards, so earlier positions stay correct
            foreach (var change in changes.OrderByDescending(c => entries.TryGetValue(c.Name, out Entry? e) ? e.Start : -1))
            {
                if (entries.TryGetValue(change.Name, out Entry? entry))
                    result.Remove(entry.Start, entry.Length).Insert(entry.Start, change.Raw);
                else
                    missing.Add(change);
            }

            return Add(result.ToString(), missing);
        }

        private static string Add(string text, List<(string Name, bool IsArray, string Raw)> missing)
        {
            var lines = new StringBuilder();
            foreach (var (name, isArray, raw) in missing.Where(m => !m.Name.Equals("template", StringComparison.OrdinalIgnoreCase)))
                lines.Append($"{name}{(isArray ? "[]" : "")} = {raw};\r\n");

            if (lines.Length > 0)
            {
                // Plain settings go above the mission class
                Match missions = Regex.Match(Mask(text), @"^[ \t]*class\s+Missions\b", RegexOptions.Multiline);
                if (missions.Success) text = text.Insert(missions.Index, lines + "\r\n");
                else text = EndLine(text) + lines;
            }

            foreach (var (_, _, raw) in missing.Where(m => m.Name.Equals("template", StringComparison.OrdinalIgnoreCase)))
            {
                Match dayz = Regex.Match(Mask(text), @"class\s+Missions\s*\{\s*class\s+DayZ\s*\{");
                if (dayz.Success) text = text.Insert(dayz.Index + dayz.Length, $"\r\n  template = {raw};");
                else text = EndLine(text) + $"class Missions\r\n{{\r\n class DayZ\r\n {{\r\n  template = {raw};\r\n }};\r\n}};\r\n";
            }
            return text;
        }

        private static string EndLine(string text) => text.Length == 0 || text.EndsWith('\n') ? text : text + "\r\n";

        // A same-length copy with comments blanked and the inside of strings replaced,
        // so that "//", ";" or "=" inside them are not mistaken for syntax
        private static string Mask(string text)
        {
            return Regex.Replace(text, "\"[^\"\r\n]*\"|//[^\r\n]*|/\\*.*?\\*/", match =>
                match.Value[0] == '"'
                    ? "\"" + new string('x', match.Length - 2) + "\""
                    : Regex.Replace(match.Value, @"[^\r\n]", " "),
                RegexOptions.Singleline);
        }

        private static SettingInfo Text(string name, string description, bool extra = false) => new(name, SettingKind.Text, extra, description);
        private static SettingInfo Number(string name, string description, bool extra = false) => new(name, SettingKind.Number, extra, description);
        private static SettingInfo OnOff(string name, string description, bool extra = false) => new(name, SettingKind.Choice, extra, description, "0", "1");
        private static SettingInfo TrueFalse(string name, string description, bool extra = false) => new(name, SettingKind.Choice, extra, description, "false", "true");

        public static readonly IReadOnlyList<SettingInfo> Settings = new[]
        {
            Text("hostname", "Server name"),
            Text("description", "Shown to users in the server browser, max 255 characters. Use \\n for a line break."),
            Text("password", "Password to connect to the server"),
            Text("passwordAdmin", "Password to become a server admin"),
            OnOff("enableWhitelist", "Enable/disable whitelist"),
            TrueFalse("disableBanlist", "Disables the usage of ban.txt (default: false)"),
            TrueFalse("disablePrioritylist", "Disables usage of priority.txt (default: false)"),
            Number("maxPlayers", "Maximum amount of players"),
            Number("verifySignatures", "Verifies .pbos against .bisign files (only 2 is supported)"),
            OnOff("forceSameBuild", "Only allow clients with the same .exe revision as the server"),
            OnOff("disableVoN", "Disable voice over network"),
            Number("vonCodecQuality", "Voice codec quality, the higher the better (0-20)"),
            OnOff("disable3rdPerson", "Disables the 3rd person view for players"),
            OnOff("disableCrosshair", "Disables the cross-hair"),
            Text("serverTime", "Initial in-game time. \"SystemTime\" uses this machine's time, or set \"YYYY/MM/DD/HH/MM\"."),
            Number("serverTimeAcceleration", "Time multiplier (0.1-64). 24 means a full day passes in one hour."),
            Number("serverNightTimeAcceleration", "Night time multiplier (0.1-64), also multiplied by serverTimeAcceleration"),
            OnOff("serverTimePersistent", "Save the server time to storage and continue from it on the next start"),
            Number("guaranteedUpdates", "Communication protocol with the game server (use only 1)"),
            Number("loginQueueConcurrentPlayers", "Players processed at the same time during login"),
            Number("loginQueueMaxPlayers", "Maximum number of players waiting in the login queue"),
            Number("instanceId", "Server instance id, used for the number of instances per box and their storage folders"),
            OnOff("storageAutoFix", "Replace corrupted persistence files with empty ones"),
            Text("template", "Mission to load on startup: <MissionName>.<TerrainName>"),

            Number("respawnTime", "Seconds before a player can get a new character after dying", true),
            new("motd", SettingKind.Array, true, "Messages of the day shown in chat, for example \"line1\",\"line2\""),
            Number("motdInterval", "Seconds between each message of the day", true),
            new("timeStampFormat", SettingKind.TextChoice, true, "Timestamp format in the .rpt file", "Full", "Short"),
            Number("logAverageFps", "Logs average server FPS every N seconds (needs -doLogs)", true),
            Number("logMemory", "Logs server memory usage every N seconds (needs -doLogs)", true),
            Number("logPlayers", "Logs the player count every N seconds (needs -doLogs)", true),
            Text("logFile", "File the server console log is saved to, in the logs folder", true),
            OnOff("adminLogPlayerHitsOnly", "1 = log player hits only, 0 = log all hits (animals/infected)", true),
            OnOff("adminLogPlacement", "Log placement actions (traps, tents)", true),
            OnOff("adminLogBuildActions", "Log basebuilding actions (build, dismantle, destroy)", true),
            OnOff("adminLogPlayerList", "Log the player list with positions every 5 minutes", true),
            TrueFalse("disableMultiAccountMitigation", "Disables multi account mitigation on consoles (default: false)", true),
            OnOff("enableDebugMonitor", "Shows character info in a debug window in a corner of the screen", true),
            Number("steamQueryPort", "Steam query port, helps when the server is not visible in the server browser", true),
            OnOff("allowFilePatching", "Allow clients launched with -filePatching to connect", true),
            Number("simulatedPlayersBatch", "Limit of players simulated per frame (server performance)", true),
            OnOff("multithreadedReplication", "Multi-threaded replication. Worker count comes from dayzSettings.xml.", true),
            Number("speedhackDetection", "Speedhack detection, 1 (strict) to 10 (lenient), can be a decimal", true),
            Number("networkRangeClose", "Spawn distance (m) of close objects with items in them, default 20", true),
            Number("networkRangeNear", "Spawn distance (m) of near inventory items, default 150", true),
            Number("networkRangeFar", "Spawn distance (m) of far objects other than items, default 1000", true),
            Number("networkRangeDistantEffect", "Spawn distance (m) of effects (currently sounds), default 4000", true),
            Number("networkObjectBatchLogSlow", "Seconds a bubble may take to iterate before it is logged", true),
            OnOff("networkObjectBatchEnforceBandwidthLimits", "Limit object creation based on bandwidth statistics", true),
            OnOff("networkObjectBatchUseEstimatedBandwidth", "0 = use data sent since the last frame, 1 = use a rough estimate", true),
            OnOff("networkObjectBatchUseDynamicMaximumBandwidth", "1 = bandwidth limit is a factor of the maximum, 0 = hard limit", true),
            Number("networkObjectBatchBandwidthLimit", "The limit: 0-1 or 1 and above, depending on the setting above", true),
            Number("networkObjectBatchCompute", "Objects in the create/destroy lists checked per frame", true),
            Number("networkObjectBatchSendCreate", "Maximum objects sent for creation", true),
            Number("networkObjectBatchSendDelete", "Maximum objects sent for deletion", true),
            Number("defaultVisibility", "Highest terrain render distance on the server", true),
            Number("defaultObjectViewDistance", "Highest object render distance on the server", true),
            new("lightingConfig", SettingKind.Choice, true, "0 = brighter night, 1 = darker night, 2 = Sakhal (overridden by cfgGameplay if enabled)", "0", "1", "2"),
            OnOff("disablePersonalLight", "Disables personal light for all clients", true),
            OnOff("disableBaseDamage", "Disables damage to fences and watchtowers", true),
            OnOff("disableContainerDamage", "Disables damage to tents, barrels, wooden crates and sea chests", true),
            OnOff("disableRespawnDialog", "Disables the respawn dialog (new characters spawn as random)", true),
            Number("pingWarning", "Ping (ms) that shows the yellow warning", true),
            Number("pingCritical", "Ping (ms) that shows the red warning", true),
            Number("MaxPing", "Ping (ms) above which a player is kicked", true),
            Number("serverFpsWarning", "Server FPS below which the warning starts (minimum 11)", true),
            OnOff("shotValidation", "Enables shot validation", true),
            Number("clientPort", "Forces the port clients connect with", true),
            new("thirdPersonView", SettingKind.Choice, true, "0 = disabled, 1 = enabled, 2 = vehicles only", "0", "1", "2"),
        };
    }
}
