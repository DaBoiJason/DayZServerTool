namespace DayZ_Server_Tool
{
    // RCON console tab: connect, disconnect, commands and server messages
    public partial class Form1
    {
        private BattlEyeRconClient? rconClient;

        private void InitializeRconConsole()
        {
            RconCommandLineTextBox.KeyDown += RconCommandLineTextBox_KeyDown;
            InitializeAdminAlert();
            FormClosed += (s, e) => rconClient?.Dispose();
        }

        private async void RconConnectButton_Click(object sender, EventArgs e)
        {
            await ConnectRconAsync(showPopups: true);
        }

        // Without popups the outcome is only written to the console
        private async Task ConnectRconAsync(bool showPopups)
        {
            int port = (int)RconPortNumeric.Value;
            string password = RconPasswordTextBox.Text;
            if (port == 0 || password.Length == 0)
            {
                if (showPopups) MessageBox.Show("Set the RCON port and password first.", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else AppendToConsole("Set the RCON port and password first.");
                return;
            }

            string host = GetLocalIPv4Address();
            var client = new BattlEyeRconClient(host, port, password);
            client.MessageReceived += message => OnUiThread(client, () =>
            {
                AppendToConsole(message);
                CheckForAdminAlert(message);
            });
            client.StateChanged += (state, text) => OnUiThread(client, () => OnRconStateChanged(state, text));

            rconClient = client;
            RconConnectButton.Enabled = false;
            AppendToConsole($"Connecting to {host}:{port}...");

            try
            {
                await client.ConnectAsync();
                if (rconClient != client) return; // Disconnect was pressed meanwhile

                _ = RefreshPlayersAsync();

                if (showPopups) MessageBox.Show($"You have been successfully connected\nRcon has been connected locally via\n\nIP:         {host}\nPort:      {port}",
                    "Rcon Connected Successfully", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                if (rconClient != client) return;

                CloseRcon();
                AppendToConsole($"Unable to connect: {ex.Message}");
                if (showPopups) MessageBox.Show($"There was an error connecting to:\n\nIP:         {host}\nPort:      {port}\n\n{ex.Message}",
                    "Unable To Connect", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RconDisconnectButton_Click(object sender, EventArgs e)
        {
            if (rconClient == null) return;

            CloseRcon();
            AppendToConsole("Disconnected from Rcon");
        }

        private void CloseRcon()
        {
            rconClient?.Dispose();
            rconClient = null;
            RconConnectButton.Enabled = true;
            MoveAllPlayersOffline();
        }

        private void OnRconStateChanged(RconState state, string text)
        {
            AppendToConsole(text);
            if (state == RconState.ConnectionLost) MoveAllPlayersOffline();
            if (state == RconState.Stopped) CloseRcon();
        }

        // Client events arrive on background threads. Events from an old connection are ignored.
        private void OnUiThread(BattlEyeRconClient source, Action action)
        {
            if (!IsHandleCreated || IsDisposed) return;

            BeginInvoke(() =>
            {
                if (rconClient == source) action();
            });
        }

        private void AppendToConsole(string content)
        {
            // Replies use bare line feeds, which a TextBox does not show as new lines
            content = content.ReplaceLineEndings(Environment.NewLine);
            RConsoleOutput.AppendText($"[{DateTime.Now:HH:mm:ss}] {content}{Environment.NewLine}");
        }

        /// <summary>Sends one command and prints the reply. Returns false if it could not be delivered.</summary>
        private async Task<bool> SendRconAsync(string command)
        {
            BattlEyeRconClient? client = rconClient;
            if (client == null || !client.IsConnected)
            {
                MessageBox.Show("Not connected to Rcon", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            AppendToConsole($"> {command}");
            try
            {
                string reply = await client.SendCommandAsync(command);
                if (reply.Length > 0) AppendToConsole(reply);
                return true;
            }
            catch (Exception ex)
            {
                AppendToConsole($"Command '{command}' failed: {ex.Message}");
                return false;
            }
        }

        private async void ConsoleSendButton_Click(object sender, EventArgs e)
        {
            await SendTypedCommandAsync();
        }

        private async void RconCommandLineTextBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;

            e.SuppressKeyPress = true; // no beep
            await SendTypedCommandAsync();
        }

        // Sent exactly as typed, e.g. "players", "bans" or "say -1 Hello"
        private async Task SendTypedCommandAsync()
        {
            string command = RconCommandLineTextBox.Text.Trim();
            if (command.Length == 0) return;

            if (await SendRconAsync(command)) RconCommandLineTextBox.Clear();
        }

        private void ClearConsoleButton_Click(object sender, EventArgs e)
        {
            RConsoleOutput.Clear();
        }

        private async void LockServerButton_Click(object sender, EventArgs e)
        {
            await SendRconAsync("#lock");
        }

        private async void UnlockServerButton_Click(object sender, EventArgs e)
        {
            await SendRconAsync("#unlock");
        }

        private async void ServerShutdownViaRcon_Click(object sender, EventArgs e)
        {
            var confirmation = MessageBox.Show("Are you sure you want to shutdown the server?",
                "Confirm Server Shutdown", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirmation == DialogResult.Yes) await SendRconAsync("#shutdown");
        }
    }
}
