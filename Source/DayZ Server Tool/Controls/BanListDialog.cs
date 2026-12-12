namespace DayZ_Server_Tool
{
    /// <summary>Shows the server's bans and removes the selected one.</summary>
    public sealed class BanListDialog : Form
    {
        private readonly ListView list = new() { View = View.Details, FullRowSelect = true, GridLines = true, MultiSelect = false };
        private readonly Button unbanButton = new() { Text = "Unban", Enabled = false };
        private readonly Func<Task<List<BanEntry>?>> loadBans;
        private readonly Func<string, Task> unban;
        private readonly Func<string, string> nameOf;

        public BanListDialog(Func<Task<List<BanEntry>?>> loadBans, Func<string, Task> unban, Func<string, string> nameOf)
        {
            this.loadBans = loadBans;
            this.unban = unban;
            this.nameOf = nameOf;

            Text = "Ban list";
            ClientSize = new Size(820, 420);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;

            list.SetBounds(10, 10, 800, 360);
            list.Columns.Add("Player Name", 150);
            list.Columns.Add("GUID or IP", 250);
            list.Columns.Add("Minutes Left", 90);
            list.Columns.Add("Reason", 285);
            list.SelectedIndexChanged += (s, e) => unbanButton.Enabled = list.SelectedItems.Count > 0;

            unbanButton.SetBounds(10, 382, 90, 28);
            unbanButton.Click += async (s, e) => await UnbanSelectedAsync();
            var refreshButton = new Button { Text = "Refresh" };
            refreshButton.SetBounds(108, 382, 90, 28);
            refreshButton.Click += async (s, e) => await ReloadAsync();
            var closeButton = new Button { Text = "Close", DialogResult = DialogResult.Cancel };
            closeButton.SetBounds(720, 382, 90, 28);

            CancelButton = closeButton;
            Controls.AddRange(new Control[] { list, unbanButton, refreshButton, closeButton });
            Shown += async (s, e) => await ReloadAsync();
        }

        private async Task ReloadAsync()
        {
            List<BanEntry>? bans = await loadBans();
            if (IsDisposed || bans == null) return;

            list.Items.Clear();
            list.Items.AddRange(bans.Select(ban => new ListViewItem(new[]
            {
                nameOf(ban.Target),
                ban.Target,
                ban.TimeLeft == "perm" ? "Permanent" : ban.TimeLeft,
                ban.Reason
            })).ToArray());
            unbanButton.Enabled = false;
            Text = $"Ban list ({bans.Count})";
        }

        private async Task UnbanSelectedAsync()
        {
            if (list.SelectedItems.Count == 0) return;

            ListViewItem item = list.SelectedItems[0];
            string who = item.Text.Length > 0 ? item.Text : item.SubItems[1].Text;
            if (MessageBox.Show($"Unban {who}?", "Unban", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            unbanButton.Enabled = false;
            await unban(item.SubItems[1].Text);
            if (!IsDisposed) await ReloadAsync();
        }
    }
}
