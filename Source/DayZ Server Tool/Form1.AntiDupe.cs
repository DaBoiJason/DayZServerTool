namespace DayZ_Server_Tool
{
    // AntiDupe/Rollback: two minutes before a restart everyone is kicked and the server is locked
    public partial class Form1
    {
        private static readonly TimeSpan AntiDupeWindow = TimeSpan.FromMinutes(2);
        private static readonly TimeSpan AntiDupeRetry = TimeSpan.FromSeconds(10);
        private const string AntiDupeKickReason = "Server is restarting";

        private bool antiDupeActive;
        private bool antiDupeBusy;
        private bool antiDupeLocked;
        private DateTime lastAntiDupeAttempt;

        /// <summary>Called every second with the time left until the restart (null if none is planned).</summary>
        private async Task UpdateAntiDupeAsync(TimeSpan? remaining, bool serverRunning)
        {
            if (antiDupeBusy) return;

            bool due = RconEnableCheckBox.Checked && AntiDupeCheckbox.Checked
                && serverRunning && remaining <= AntiDupeWindow;

            antiDupeBusy = true;
            try
            {
                if (!due)
                {
                    // The restart was called off or moved: let players back in
                    if (antiDupeLocked && serverRunning) await TrySendRconAsync("#unlock");
                    EndAntiDupe();
                    return;
                }

                if (!antiDupeActive)
                {
                    antiDupeActive = true;
                    lastAntiDupeAttempt = DateTime.MinValue;
                    AppendToConsole("AntiDupe/Rollback: restart coming up, removing all players.");

                    if (rconClient == null) await ConnectRconAsync(showPopups: false);
                }

                // Done once. Tried again only while it could not be carried out.
                if (antiDupeLocked || DateTime.Now - lastAntiDupeAttempt < AntiDupeRetry) return;
                lastAntiDupeAttempt = DateTime.Now;
                if (rconClient?.IsConnected != true)
                {
                    AppendToConsole("AntiDupe/Rollback: not connected to RCON, players cannot be kicked!");
                    return;
                }

                if (await KickEveryoneAsync()) antiDupeLocked = await TrySendRconAsync("#lock");
            }
            finally
            {
                antiDupeBusy = false;
            }
        }

        // Kick, then lock, and give the server a moment to save the players who left
        private async Task KickAndLockAsync(CancellationToken cancel)
        {
            if (rconClient == null) await ConnectRconAsync(showPopups: false);
            if (rconClient?.IsConnected != true || !await KickEveryoneAsync())
            {
                AppendToConsole("AntiDupe/Rollback: not connected to RCON, players cannot be kicked!");
                return;
            }

            await TrySendRconAsync("#lock");
            await Task.Delay(5000, cancel);
        }

        private void EndAntiDupe()
        {
            antiDupeActive = false;
            antiDupeLocked = false;
        }

        /// <summary>Returns false if the player list could not be read.</summary>
        private async Task<bool> KickEveryoneAsync()
        {
            BattlEyeRconClient? client = rconClient;
            if (client == null) return false;

            List<OnlinePlayer>? players;
            try
            {
                players = PlayerListParser.Parse(await client.SendCommandAsync("players"));
            }
            catch (Exception ex)
            {
                AppendToConsole("AntiDupe/Rollback: could not get the player list: " + ex.Message);
                return false;
            }

            foreach (OnlinePlayer player in players ?? new List<OnlinePlayer>())
                await TrySendRconAsync($"kick {player.Slot} {AntiDupeKickReason}");
            return true;
        }

        // Like SendRconAsync, but never opens a message box: nobody may be at the PC
        private async Task<bool> TrySendRconAsync(string command) =>
            rconClient?.IsConnected == true && await SendRconAsync(command);
    }
}
