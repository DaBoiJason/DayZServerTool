namespace DayZ_Server_Tool
{
    // Removing bans: the right-click "Unban" item and the "Ban List" window
    public partial class Form1
    {
        private readonly Button banListButton = new();

        private void InitializeUnban()
        {
            var unbanItem = new ToolStripMenuItem("Unban", null, async (s, e) => await UnbanSelectedPlayerAsync());
            onlinePlayerContextMenu.Items.Insert(onlinePlayerContextMenu.Items.IndexOf(TimedBanMenueItem) + 1, unbanItem);

            banListButton.Click += (s, e) => ShowBanList();
            tabPage15.Controls.Add(banListButton);
        }

        private bool RequireRcon(string title)
        {
            if (rconClient != null && rconClient.IsConnected) return true;

            MessageBox.Show("Connect to RCON first.", title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void ShowBanList()
        {
            if (!RequireRcon("Ban List")) return;

            using var dialog = new BanListDialog(
                LoadBansAsync,
                async target => await UnbanAsync(target),
                target => playerHistory.Find(target)?.Names.FirstOrDefault() ?? "");
            StyleDialog(dialog);
            dialog.ShowDialog(this);
        }

        /// <summary>Returns null, after telling the user why, if the list could not be read.</summary>
        private async Task<List<BanEntry>?> LoadBansAsync()
        {
            try
            {
                BattlEyeRconClient client = rconClient ?? throw new InvalidOperationException("Not connected to RCon.");
                string reply = await client.SendCommandAsync("bans");
                List<BanEntry>? bans = BanListParser.Parse(reply);
                if (bans == null)
                {
                    AppendToConsole("Unexpected reply to \"bans\":\n" + reply);
                    MessageBox.Show("The server's ban list could not be read. The reply is in the console.", "Ban List", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return bans;
            }
            catch (Exception ex)
            {
                MessageBox.Show("The ban list could not be loaded: " + ex.Message, "Ban List", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
        }

        private async Task UnbanSelectedPlayerAsync()
        {
            string? name = SelectedPlayerValue(0);
            string? guid = SelectedPlayerValue(1);
            if (guid == null || !RequireRcon("Unban")) return;

            if (MessageBox.Show($"Unban {name}?", "Unban", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            int? removed = await UnbanAsync(guid);
            if (removed == 0)
            {
                MessageBox.Show($"{name} has no GUID ban on the server.", "Unban", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        /// <summary>Removes every ban for a GUID or IP. Returns how many, or null if it failed.</summary>
        private async Task<int?> UnbanAsync(string target)
        {
            // Ban numbers move when bans are removed, so read them again right before removing
            List<BanEntry>? bans = await LoadBansAsync();
            if (bans == null) return null;

            var numbers = bans.Where(ban => ban.Target.Equals(target, StringComparison.OrdinalIgnoreCase))
                .Select(ban => ban.Number)
                .OrderByDescending(number => number) // highest first, so the others keep their numbers
                .ToList();
            if (numbers.Count == 0) return 0;

            foreach (int number in numbers)
            {
                if (!await SendRconAsync($"removeBan {number}")) return null;
            }
            if (!await SendRconAsync("writeBans")) return null;

            AppendToConsole($"Unban sent for {target}");
            return numbers.Count;
        }
    }
}
