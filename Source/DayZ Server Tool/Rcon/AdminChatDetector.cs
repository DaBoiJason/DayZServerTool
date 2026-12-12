using System.Text.RegularExpressions;

namespace DayZ_Server_Tool
{
    /// <summary>Spots the word "admin" in in-game chat.</summary>
    public static class AdminChatDetector
    {
        // Chat arrives as "(Channel) PlayerName: text". Other server messages, such as
        // connects or "RCon admin #0 logged in", do not start with a channel.
        private static readonly Regex Chat = new(@"^\([^)]+\) .*?: (?<text>.*)$", RegexOptions.Singleline);
        private static readonly Regex Word = new(@"\badmins?\b", RegexOptions.IgnoreCase);

        public static bool IsAdminCall(string message)
        {
            Match chat = Chat.Match(message);
            return chat.Success && Word.IsMatch(chat.Groups["text"].Value);
        }
    }
}
