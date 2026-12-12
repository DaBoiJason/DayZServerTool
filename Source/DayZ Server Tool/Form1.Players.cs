using System.Diagnostics;

namespace DayZ_Server_Tool
{
    // Players tab: online and offline lists and their right-click menu
    public partial class Form1
    {
        private System.Windows.Forms.Timer? playerListRefreshTimer;
        private bool refreshingPlayers;
        private bool playerParseWarningShown;

        // In AppData so that rebuilding or updating the tool keeps it
        private readonly PlayerHistory playerHistory = new(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DayZServerTool", "player-history.json"));
        private List<OnlinePlayer> onlinePlayers = new();
        private readonly TextBox playerSearchBox = new();
        private DateTime lastHistorySave = DateTime.Now;
        private bool historyUnsaved;

        private void InitializePlayerList()
        {
            playerSearchBox.PlaceholderText = "Search name, GUID, IP or Steam ID";
            playerSearchBox.SetBounds(400, 2, 367, 23);
            playerSearchBox.TextChanged += (s, e) => ShowPlayers();
            tabPage15.Controls.Add(playerSearchBox);

            onlinePlayerListView.Width = 1000;
            offlinePlayerListView.Size = new Size(1000, 340);
            PlayerNameHeader.Width = 220;
            onlinePlayerListView.Columns.Add("Previous Names", 190);

            offlinePlayerListView.Columns.Add("Player Name", 220);
            offlinePlayerListView.Columns.Add("GUID", 285);
            offlinePlayerListView.Columns.Add("Last IP", 150);
            offlinePlayerListView.Columns.Add("Last Seen", 130);
            offlinePlayerListView.Columns.Add("Previous Names", 190);

            try
            {
                playerHistory.Load();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Player History", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            ShowPlayers();

            BanMenueItem.Click += async (s, e) => await BanSelectedPlayerAsync(permanent: true);
            TimedBanMenueItem.Click += async (s, e) => await BanSelectedPlayerAsync(permanent: false);

            KickMenueItem.Click += async (s, e) => await KickSelectedPlayerAsync();
            PrivateMessageMenuteItem.Click += async (s, e) => await SendPrivateMessageAsync();

            InitializeUnban();

            FormClosed += (s, e) => SavePlayerHistory();

            playerListRefreshTimer = new System.Windows.Forms.Timer { Interval = 5000 };
            playerListRefreshTimer.Tick += async (s, e) => await RefreshPlayersAsync();
            playerListRefreshTimer.Start();
        }

        /// <summary>Asks the server who is online. Does nothing while RCON is not connected.</summary>
        private async Task RefreshPlayersAsync()
        {
            BattlEyeRconClient? client = rconClient;
            if (refreshingPlayers || client == null || !client.IsConnected) return;

            refreshingPlayers = true;
            try
            {
                // Sent directly so that the polling does not fill the console
                string reply = await client.SendCommandAsync("players");
                if (rconClient != client || !client.IsConnected) return;

                List<OnlinePlayer>? players = PlayerListParser.Parse(reply);
                if (players == null) return;

                // Show the raw reply once if some rows could not be read
                if (!playerParseWarningShown && PlayerListParser.ReportedCount(reply) > players.Count)
                {
                    playerParseWarningShown = true;
                    AppendToConsole("Some players could not be read from this reply:\n" + reply);
                }

                UpdatePlayers(players);
            }
            catch (Exception)
            {
                // Connection problems are reported in the console by the RCON client
            }
            finally
            {
                refreshingPlayers = false;
            }
        }

        private void UpdatePlayers(List<OnlinePlayer> players)
        {
            // Someone joining or leaving, or a new name or IP, is saved at once
            bool someoneLeft = onlinePlayers.Any(old => players.All(player => player.Key != old.Key));
            bool somethingNew = playerHistory.Record(players, DateTime.Now);
            onlinePlayers = players;

            // "Last seen" times change on every poll, so those are saved once a minute
            historyUnsaved |= players.Count > 0;
            if (someoneLeft || somethingNew || (historyUnsaved && DateTime.Now - lastHistorySave > TimeSpan.FromMinutes(1)))
            {
                SavePlayerHistory();
            }

            ShowPlayers();
        }

        // Used when the connection ends: we no longer know who is online
        private void MoveAllPlayersOffline()
        {
            UpdatePlayers(new List<OnlinePlayer>());
        }

        private void SavePlayerHistory()
        {
            if (!historyUnsaved && !playerHistory.All.Any()) return;

            try
            {
                playerHistory.Save();
                historyUnsaved = false;
                lastHistorySave = DateTime.Now;
            }
            catch (Exception ex)
            {
                AppendToConsole("Could not save the player history: " + ex.Message);
            }
        }

        /// <summary>Fills both lists, applying the search box.</summary>
        private void ShowPlayers()
        {
            string query = playerSearchBox.Text;

            var online = onlinePlayers
                .Where(player =>
                {
                    PlayerRecord? record = playerHistory.Find(player.Guid);
                    return PlayerHistory.Matches(query, player.Guid,
                        record?.Names ?? new List<string> { player.Name },
                        record?.Ips ?? new List<string> { player.Ip });
                })
                .Select(player => (player.Key, Columns: new[]
                {
                    player.Name,
                    player.Guid,
                    player.Ip,
                    string.Join(", ", playerHistory.Find(player.Guid)?.Names.Skip(1) ?? Enumerable.Empty<string>())
                }))
                .ToList();

            var onlineGuids = onlinePlayers.Select(player => player.Guid).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var offline = playerHistory.All
                .Where(record => !onlineGuids.Contains(record.Guid)
                                 && PlayerHistory.Matches(query, record.Guid, record.Names, record.Ips))
                .OrderByDescending(record => record.LastSeen)
                .Select(record => (Key: record.Guid, Columns: new[]
                {
                    record.Names.FirstOrDefault() ?? "",
                    record.Guid,
                    record.Ips.FirstOrDefault() ?? "",
                    record.LastSeen.ToString("yyyy-MM-dd HH:mm"),
                    string.Join(", ", record.Names.Skip(1))
                }))
                .ToList();

            FillList(onlinePlayerListView, online);
            FillList(offlinePlayerListView, offline);
            label63.Text = $"Online ({online.Count})";
            label64.Text = $"Offline ({offline.Count})";
        }

        // Rows are only rebuilt when players are added, removed or reordered, so the scroll position stays
        private static void FillList(ListView list, List<(string Key, string[] Columns)> rows)
        {
            list.BeginUpdate();

            if (list.Items.Cast<ListViewItem>().Select(item => item.Name).SequenceEqual(rows.Select(row => row.Key)))
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    for (int column = 0; column < rows[i].Columns.Length; column++)
                    {
                        var cell = list.Items[i].SubItems[column];
                        if (cell.Text != rows[i].Columns[column]) cell.Text = rows[i].Columns[column];
                    }
                }
            }
            else
            {
                string? selected = list.SelectedItems.Count > 0 ? list.SelectedItems[0].Name : null;
                list.Items.Clear();
                list.Items.AddRange(rows.Select(row => new ListViewItem(row.Columns) { Name = row.Key }).ToArray());

                ListViewItem? item = selected == null ? null : list.Items[selected];
                if (item != null)
                {
                    item.Selected = true;
                    item.Focused = true;
                }
            }

            list.EndUpdate();
        }

        // Bans by GUID, so it works for players who have already left
        private async Task BanSelectedPlayerAsync(bool permanent)
        {
            string? name = SelectedPlayerValue(0);
            string? guid = SelectedPlayerValue(1);
            if (guid == null)
            {
                MessageBox.Show("Select a player with a GUID first.", "Ban", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (rconClient == null || !rconClient.IsConnected)
            {
                MessageBox.Show("Connect to RCON first. The server has to be running to add a ban.", "Ban", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dialog = new BanDialog(name ?? "(unknown name)", guid, permanent);
            StyleDialog(dialog);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            if (!await SendRconAsync($"addBan {guid} {dialog.Minutes} {dialog.Reason}".TrimEnd())) return;
            if (!await SendRconAsync("writeBans")) return;
            await KickIfOnlineAsync(guid, dialog.Reason);
            AppendToConsole($"Ban sent: {name} {dialog.DurationText}");
        }

        // A ban added by GUID does not remove someone who is already playing
        private async Task KickIfOnlineAsync(string guid, string reason)
        {
            try
            {
                OnlinePlayer? target = await FindOnlinePlayerAsync(guid);
                if (target != null) await SendRconAsync($"kick {target.Slot} {reason}".TrimEnd());
            }
            catch (Exception ex)
            {
                AppendToConsole("The ban was sent, but the player could not be kicked: " + ex.Message);
            }
        }

        // Asks the server again each time, because a slot number is reused once a player leaves
        private async Task<OnlinePlayer?> FindOnlinePlayerAsync(string key)
        {
            BattlEyeRconClient client = rconClient ?? throw new InvalidOperationException("Not connected to RCon.");
            var players = PlayerListParser.Parse(await client.SendCommandAsync("players"));
            return players?.FirstOrDefault(player => player.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        }

        private async Task KickSelectedPlayerAsync()
        {
            ListView list = ContextMenuList();
            if (list.SelectedItems.Count == 0) return;

            if (list != onlinePlayerListView)
            {
                MessageBox.Show("Only players who are online can be kicked.", "Kick", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (rconClient == null || !rconClient.IsConnected)
            {
                MessageBox.Show("Connect to RCON first.", "Kick", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string key = list.SelectedItems[0].Name;
            string name = list.SelectedItems[0].Text;
            using var dialog = new InputDialog("Kick player", $"Reason for kicking {name} (optional):", "Kick", required: false);
            StyleDialog(dialog);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                OnlinePlayer? target = await FindOnlinePlayerAsync(key);
                if (target == null)
                {
                    MessageBox.Show($"{name} is no longer online.", "Kick", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                await SendRconAsync($"kick {target.Slot} {dialog.Value}".TrimEnd());
            }
            catch (Exception ex)
            {
                MessageBox.Show("The player could not be kicked: " + ex.Message, "Kick", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async Task SendPrivateMessageAsync()
        {
            ListView list = ContextMenuList();
            if (list.SelectedItems.Count == 0) return;

            if (list != onlinePlayerListView)
            {
                MessageBox.Show("Private messages can only be sent to players who are online.", "Private Message", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string key = list.SelectedItems[0].Name;
            string name = list.SelectedItems[0].Text;
            using var dialog = new InputDialog("Send private message", "To: " + name, "Send", required: true);
            StyleDialog(dialog);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                OnlinePlayer? target = await FindOnlinePlayerAsync(key);
                if (target == null)
                {
                    MessageBox.Show($"{name} is no longer online. The message was not sent.", "Private Message", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                await SendRconAsync($"say {target.Slot} {dialog.Value}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("The message could not be sent: " + ex.Message, "Private Message", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnlinePlayerListView_MouseClick(object sender, MouseEventArgs e)
        {
            ListViewItem? item = onlinePlayerListView.GetItemAt(e.X, e.Y);
            if (item != null)
            {
                onlinePlayerListView.SelectedItems.Clear();
                item.Selected = true;
                item.Focused = true;
            }
        }

        // The menu is shared by both lists, so use the one it was opened on
        private ListView ContextMenuList() => onlinePlayerContextMenu.SourceControl as ListView ?? onlinePlayerListView;

        private string? SelectedPlayerValue(int column)
        {
            ListView list = ContextMenuList();
            if (list.SelectedItems.Count == 0) return null;

            string value = list.SelectedItems[0].SubItems[column].Text;
            return value.Length > 0 ? value : null;
        }

        private void CopyPlayerValue(int column)
        {
            string? value = SelectedPlayerValue(column);
            if (value != null) Clipboard.SetText(value);
        }

        private void CopyNameMenueItem_Click(object sender, EventArgs e) => CopyPlayerValue(0);

        private void CopyGUID_Click(object sender, EventArgs e) => CopyPlayerValue(1);

        private void CopyIP_Click(object sender, EventArgs e) => CopyPlayerValue(2);

        private void VPNChekerMenueItem_Click(object sender, EventArgs e)
        {
            string? ip = SelectedPlayerValue(2);
            if (ip == null) return;

            try
            {
                Process.Start(new ProcessStartInfo($"https://www.ipqualityscore.com/vpn-ip-address-check/lookup/{ip}") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("An error occurred while trying to open the VPN checker: " + ex.Message);
            }
        }
    }
}
