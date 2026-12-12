using System.Security;
using System.Xml.Linq;

namespace DayZ_Server_Tool
{
    /// <summary>A message to players some minutes before a restart.</summary>
    public sealed record RestartWarning(int Minutes, bool Enabled, string Text);

    /// <summary>Puts the restart warnings into a mission's db\messages.xml.</summary>
    public static class RestartWarnings
    {
        private const string Begin = "<!-- DayZ Server Tool: restart warnings. Rewritten at every start: edit them in the tool. -->";
        private const string End = "<!-- DayZ Server Tool: end of restart warnings -->";

        public const string EmptyFile = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\r\n<messages>\r\n</messages>\r\n";

        public static readonly IReadOnlyList<RestartWarning> Defaults = new[]
        {
            new RestartWarning(120, true, "Server restarts in 2 hours."),
            new RestartWarning(60, true, "Server restarts in 1 hour."),
            new RestartWarning(45, true, "Server restarts in 45 minutes."),
            new RestartWarning(30, true, "Server restarts in 30 minutes."),
            new RestartWarning(15, true, "Server restarts in 15 minutes."),
            new RestartWarning(10, true, "Server restarts in 10 minutes. Start wrapping up."),
            new RestartWarning(5, true, "Server restarts in 5 minutes. Get somewhere safe and log out."),
        };

        /// <summary>For example "1 hour 30 minutes".</summary>
        public static string Duration(int minutes)
        {
            static string Count(int number, string unit) => $"{number} {unit}{(number == 1 ? "" : "s")}";

            int hours = minutes / 60, rest = minutes % 60;
            if (hours == 0) return Count(rest, "minute");
            return rest == 0 ? Count(hours, "hour") : $"{Count(hours, "hour")} {Count(rest, "minute")}";
        }

        public static string StandardText(int minutes) => $"Server restarts in {Duration(minutes)}.";

        /// <summary>
        /// The messages to write when the server starts. messages.xml counts in whole minutes from the start of
        /// the mission, so each delay is worked back from the restart. Warnings that are already due are left out.
        /// </summary>
        public static List<(int Delay, string Text)> Plan(IEnumerable<RestartWarning> warnings, TimeSpan untilRestart, int loadMinutes) =>
            warnings.Where(warning => warning.Enabled && warning.Text.Trim().Length > 0)
                .Select(warning => (
                    Delay: (int)Math.Round(untilRestart.TotalMinutes - loadMinutes - warning.Minutes),
                    Text: Fill(warning)))
                .Where(message => message.Delay >= 1)
                .OrderBy(message => message.Delay)
                .ToList();

        public static string Fill(RestartWarning warning) => warning.Text.Trim().Replace("#tmin", warning.Minutes.ToString());

        /// <summary>
        /// Replaces the tool's own block in the file and leaves everything else as it is.
        /// Throws if the result would not be valid XML.
        /// </summary>
        public static string Replace(string xml, IReadOnlyList<(int Delay, string Text)> messages)
        {
            int begin = xml.IndexOf(Begin, StringComparison.Ordinal);
            if (begin >= 0)
            {
                int end = xml.IndexOf(End, begin, StringComparison.Ordinal);
                if (end < 0) throw new FormatException("messages.xml has the start of the tool's block but not its end.");

                int from = xml.LastIndexOf('\n', begin) + 1;
                int to = xml.IndexOf('\n', end);
                xml = xml.Remove(from, (to < 0 ? xml.Length : to + 1) - from);
            }
            if (messages.Count == 0) return xml;

            xml = xml.Replace("<messages />", "<messages>\r\n</messages>").Replace("<messages/>", "<messages>\r\n</messages>");
            int close = xml.LastIndexOf("</messages>", StringComparison.Ordinal);
            if (close < 0) throw new FormatException("messages.xml has no </messages> line.");

            var block = new List<string> { "    " + Begin };
            foreach (var (delay, text) in messages)
            {
                block.Add("    <message>");
                block.Add($"        <delay>{delay}</delay>");
                block.Add($"        <text>{SecurityElement.Escape(text)}</text>");
                block.Add("    </message>");
            }
            block.Add("    " + End);

            int lineStart = xml.LastIndexOf('\n', close) + 1;
            bool ownLine = string.IsNullOrWhiteSpace(xml[lineStart..close]);
            string result = xml.Insert(ownLine ? lineStart : close, (ownLine ? "" : "\r\n") + string.Join("\r\n", block) + "\r\n");

            XDocument.Parse(result);
            return result;
        }
    }
}
