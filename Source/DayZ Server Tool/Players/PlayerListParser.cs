using System.Text.RegularExpressions;

namespace DayZ_Server_Tool
{
    public sealed record OnlinePlayer(string Name, string Guid, string Ip, int Slot = -1)
    {
        // The GUID is not known yet for a player who is still connecting
        public string Key => Guid.Length > 0 ? Guid : $"{Name}|{Ip}";
    }

    /// <summary>Reads the reply to the BattlEye "players" command.</summary>
    public static class PlayerListParser
    {
        // [#] [IP Address]:[Port] [Ping] [GUID](status) [Name]
        private static readonly Regex Row = new(
            @"^\s*(?<slot>\d+)\s+(?<ip>[\d.]+):\d+\s+-?\d+\s+(?<guid>[0-9a-fA-F]{32}|-)(\([^)]*\))?\s+(?<name>.+?)( \(Lobby\))?\s*$",
            RegexOptions.Multiline);

        /// <summary>Returns null if the text is not a player list.</summary>
        public static List<OnlinePlayer>? Parse(string reply)
        {
            if (!reply.Contains("Players on server")) return null;

            return Row.Matches(reply.Replace("\r", ""))
                .Select(match => new OnlinePlayer(
                    match.Groups["name"].Value,
                    match.Groups["guid"].Value == "-" ? "" : match.Groups["guid"].Value,
                    match.Groups["ip"].Value,
                    int.Parse(match.Groups["slot"].Value)))
                .ToList();
        }

        /// <summary>The number in the "(2 players in total)" line, or -1 if there is none.</summary>
        public static int ReportedCount(string reply)
        {
            Match match = Regex.Match(reply, @"\((\d+) players? in total\)");
            return match.Success ? int.Parse(match.Groups[1].Value) : -1;
        }
    }
}
