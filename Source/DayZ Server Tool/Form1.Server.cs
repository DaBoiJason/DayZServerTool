using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DayZ_Server_Tool
{
    // Starting and stopping the server, and the launch options
    public partial class Form1
    {
        private const string ServerProcessName = "DayZServer_x64";

        // 4 cores if the machine has them, otherwise all of them
        private static int DefaultCpuIndex => Math.Min(4, Environment.ProcessorCount) - 1;

        private void InitializeCpuDropdown()
        {
            comboBoxCpu.Items.Clear();
            for (int i = 1; i <= Environment.ProcessorCount; i++) comboBoxCpu.Items.Add(i.ToString());
            comboBoxCpu.SelectedIndex = DefaultCpuIndex;
        }

        private async void buttonStart_Click(object sender, EventArgs e)
        {
            try
            {
                if (Process.GetProcessesByName(ServerProcessName).Length > 0)
                {
                    MessageBox.Show("Warning: DayZServer_x64.exe is already running.", "Process Running", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                WriteRestartWarnings(); // the server reads them while it starts
                CreateMissingBattlEyeConfig();
                Process? server = Process.Start(new ProcessStartInfo
                {
                    FileName = textBoxExePath.Text,
                    Arguments = string.Join(" ", LaunchArguments()),
                    UseShellExecute = true,
                    WindowStyle = minimiseServerBox.Checked ? ProcessWindowStyle.Minimized : ProcessWindowStyle.Normal
                });
                if (server != null && minimiseServerBox.Checked) MinimiseWhenOpen(server);
                serverStartedByTool = true;

                await Task.Delay(StartupDelay / 2);
                WebhookStartMessageSend();
                await Task.Delay(StartupDelay / 2);
                if (checkBoxEnableTimer.Checked) StartRestartTimer();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error starting the executable: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private readonly CheckBox minimiseServerBox = new();

        // Show a window without taking the focus away from what the user is doing
        private const int MinimiseWindow = 7, RestoreWindow = 4;

        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr window, int command);

        private void ShowServerWindows(bool minimised)
        {
            foreach (var process in Process.GetProcessesByName(ServerProcessName))
            {
                if (process.MainWindowHandle != IntPtr.Zero)
                    ShowWindowAsync(process.MainWindowHandle, minimised ? MinimiseWindow : RestoreWindow);
            }
        }

        // A program may ignore how it was asked to start, or open itself again while loading,
        // so its window is kept minimised for the first five seconds it is there
        private async void MinimiseWhenOpen(Process server)
        {
            int seen = 0;
            for (int attempt = 0; attempt < 240 && seen < 10 && !server.HasExited && minimiseServerBox.Checked; attempt++)
            {
                await Task.Delay(500);
                server.Refresh();
                if (server.HasExited || server.MainWindowHandle == IntPtr.Zero) continue;

                ShowWindowAsync(server.MainWindowHandle, MinimiseWindow);
                seen++;
            }
        }

        private List<string> LaunchArguments()
        {
            var arguments = new List<string>
            {
                $"-port={textBoxPort.Text}",
                $"-cpuCount={comboBoxCpu.SelectedItem?.ToString() ?? "4"}",
                $"-config={textBoxConfig.Text}",
                $"-profiles={profileTextBox.Text}",
                $"\"-mod={textBoxMods.Text}\"",
                $"\"-servermod={textBoxServerMods.Text}\"",
            };
            if (BePathCheckbox.Checked) arguments.Add($"-BEpath={textboxBePath.Text}");
            if (checkBoxDoLogs.Checked) arguments.Add("-doLogs");
            if (checkBoxAdminLog.Checked) arguments.Add("-adminlog");
            if (checkBoxNetLog.Checked) arguments.Add("-netlog");
            if (FreezeCheckbox.Checked) arguments.Add("-freezecheck");
            if (checkBoxAllowExtraParams.Checked && !string.IsNullOrWhiteSpace(textBoxParameters.Text))
                arguments.Add(textBoxParameters.Text.Trim()); // last, as typed
            return arguments;
        }

        private readonly Button buttonRestart = new();

        private async void buttonRestart_Click(object? sender, EventArgs e)
        {
            if (Process.GetProcessesByName(ServerProcessName).Length == 0)
            {
                MessageBox.Show("The server is not running. Press Start instead.", "Restart Server", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var answer = MessageBox.Show("Restart the server now? Everyone on it will be disconnected.", "Restart Server",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            // A planned restart may have begun while the question was open
            if (answer != DialogResult.Yes || restartInProgress != null) return;

            await KillAndRestartServerAsync(kickFirst: RconEnableCheckBox.Checked && AntiDupeCheckbox.Checked);
        }

        private void buttonStop_Click(object sender, EventArgs e)
        {
            try
            {
                var running = Process.GetProcessesByName(ServerProcessName);
                CancelRestarts();
                timeremaininglabel.Text = "Timer stopped manually.";
                foreach (var process in running)
                {
                    process.Kill();
                    process.WaitForExit(5000);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error stopping the executable: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void buttonBrowseExe_Click(object sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Executable files (*.exe)|*.exe|Jason's Test Scripts (*.py)|*.py|All files (*.*)|*.*",
                Title = "Select Executable"
            };
            if (dialog.ShowDialog() == DialogResult.OK) textBoxExePath.Text = dialog.FileName;
        }

        private void buttonBrowseBeExe_Click(object sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Select the Server's BattleEye folder",
                RootFolder = Environment.SpecialFolder.Desktop
            };
            if (dialog.ShowDialog() == DialogResult.OK) textboxBePath.Text = dialog.SelectedPath;
        }

        private void ToggleTextBoxParameters()
        {
            textBoxParameters.Enabled = checkBoxAllowExtraParams.Checked;
        }

        private void CheckBoxAllowExtraParams_CheckedChanged(object? sender, EventArgs e)
        {
            ToggleTextBoxParameters();
        }
    }
}
