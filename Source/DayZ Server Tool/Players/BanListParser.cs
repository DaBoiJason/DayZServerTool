using System.Text.RegularExpressions;

namespace DayZ_Server_Tool
{
    /// <summary>One line of the server's ban list. Target is a GUID or an IP address.</summary>
    public sealed record BanEntry(int Number, string Target, string TimeLeft, string Reason);

    /// <summary>Reads the reply to the BattlEye "bans" command.</summary>
    public static class BanListParser
    {
        // [#] [GUID or IP] [Minutes left, "perm" or "-"] [Reason]
        private static readonly Regex Row = new(
            @"^[ \t]*(?<number>\d+)[ \t]+(?<target>[0-9a-fA-F]{32}|\d{1,3}(\.\d{1,3}){3})[ \t]+(?<time>perm|-?\d+|-)([ \t]+(?<reason>.*))?$",
            RegexOptions.Multiline);

        /// <summary>Returns null if the text is not a ban list.</summary>
        public static List<BanEntry>? Parse(string reply)
        {
            if (!reply.Contains("GUID Bans") && !reply.Contains("IP Bans")) return null;

            return Row.Matches(reply.Replace("\r", ""))
                .Select(match => new BanEntry(
                    int.Parse(match.Groups["number"].Value),
                    match.Groups["target"].Value,
                    match.Groups["time"].Value,
                    match.Groups["reason"].Value.Trim()))
                .ToList();
        }
    }
}
