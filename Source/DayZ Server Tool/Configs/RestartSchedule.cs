using System.Globalization;

namespace DayZ_Server_Tool
{
    /// <summary>Times of day ("HH:mm") at which the server restarts.</summary>
    public static class RestartSchedule
    {
        private static TimeSpan? Parse(string text) =>
            TimeOnly.TryParseExact(text.Trim(), "H:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly time)
                ? time.ToTimeSpan()
                : null;

        /// <summary>Sorted, without doubles or invalid entries.</summary>
        public static string[] Clean(IEnumerable<string> times) =>
            times.Select(Parse)
                .OfType<TimeSpan>()
                .Distinct()
                .OrderBy(time => time)
                .Select(time => time.ToString(@"hh\:mm"))
                .ToArray();

        /// <summary>The first of the times that comes after now, or null if there are none.</summary>
        public static DateTime? Next(IEnumerable<string> times, DateTime now) =>
            times.Select(Parse)
                .OfType<TimeSpan>()
                .Select(time => now.Date + time > now ? now.Date + time : now.Date.AddDays(1) + time)
                .Select(time => (DateTime?)time)
                .Min();
    }
}
