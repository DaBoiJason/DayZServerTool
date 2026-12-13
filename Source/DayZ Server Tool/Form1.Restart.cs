using System.Diagnostics;

namespace DayZ_Server_Tool
{
    // Restart tab: restarts the server after a countdown and/or at set times of the day
    public partial class Form1
    {
        private const string IdleCountdownText = "No restart planned";
        private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(6); // from starting the server to the countdown

        private readonly System.Windows.Forms.Timer restartTimer = new() { Interval = 1000 };

        private DateTime? countdownEnd;       // set by Start when the countdown is enabled
        private DateTime? scheduledRestart;   // the next of the set times
        private bool serverStartedByTool;     // true from Start until Stop
        private bool countdownShown;
        private bool restartSettingsLocked;
        private CancellationTokenSource? restartInProgress;

        private void InitializeRestartSchedule()
        {
            BuildRestartPage();
            ToggleScheduleFields();
            ToggleWarningFields();

            tabControl1.SelectedIndexChanged += (s, e) =>
            {
                if (tabControl1.SelectedTab == tabPage6) ShowMessagesPath();
            };
            restartTimer.Tick += (s, e) => CheckRestartTime();
            restartTimer.Start();
        }

        private IEnumerable<string> ScheduleTimes() => scheduleListBox.Items.Cast<string>();

        // Keeps the list sorted and free of doubles. Anything that is not a time is dropped.
        private void SetScheduleTimes(IEnumerable<string> times)
        {
            string[] clean = RestartSchedule.Clean(times); // read before the list is cleared
            scheduleListBox.Items.Clear();
            scheduleListBox.Items.AddRange(clean);
            ScheduleChanged();
        }

        private void ScheduleChanged()
        {
            scheduledRestart = null; // worked out again on the next tick
            ToggleScheduleFields();
        }

        // Restart settings are fixed while the server runs, including the pause during a restart.
        // Loading or clearing a profile would change them too, so those are locked with them.
        private void LockRestartSettings(bool locked)
        {
            if (locked == restartSettingsLocked) return;

            restartSettingsLocked = locked;
            countdownCard.Enabled = !locked;
            setTimesCard.Enabled = !locked;
            loadFileToolStripMenu.Enabled = !locked;
            newProfileButton.Enabled = !locked;
            settingsLockedLabel.Visible = locked;
            LockMods(locked);
            ToggleWarningFields(); // one by one, so that "Open messages.xml" stays usable
        }

        private void ToggleScheduleFields()
        {
            bool enabled = scheduleCheckBox.Checked;
            scheduleTimePicker.Enabled = enabled;
            addTimeButton.Enabled = enabled;
            removeTimeButton.Enabled = enabled;
            scheduleListBox.Enabled = enabled;
        }

        private void ToggleTimerFields()
        {
            bool enabled = checkBoxEnableTimer.Checked;
            numericUpDownHours.Enabled = enabled;
            numericUpDownMinutes.Enabled = enabled;
            numericUpDownSeconds.Enabled = enabled;
        }

        private void checkBoxEnableTimer_CheckedChanged(object sender, EventArgs e)
        {
            ToggleTimerFields();
        }

        private void StartRestartTimer()
        {
            var interval = new TimeSpan((int)numericUpDownHours.Value, (int)numericUpDownMinutes.Value, (int)numericUpDownSeconds.Value);
            if (interval.TotalSeconds <= 0)
            {
                MessageBox.Show("Please specify a valid interval (greater than 0 seconds).", "Invalid Interval", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            countdownEnd = DateTime.Now.Add(interval);
        }

        /// <summary>Called by Stop: ends the countdown and any restart that is under way.</summary>
        private void CancelRestarts()
        {
            serverStartedByTool = false;
            countdownEnd = null;
            scheduledRestart = null;
            countdownShown = false;
            restartInProgress?.Cancel();
        }

        // Runs every second on the UI thread
        private async void CheckRestartTime()
        {
            bool serverRunning = Process.GetProcessesByName(ServerProcessName).Length > 0;
            LockRestartSettings(serverRunning || restartInProgress != null);
            if (restartInProgress != null) return;

            DateTime now = DateTime.Now;

            DateTime? countdown = checkBoxEnableTimer.Checked ? countdownEnd : null;

            // Set times apply to a running server, also one that was started before this tool was opened
            if (scheduleCheckBox.Checked && (serverRunning || serverStartedByTool))
                scheduledRestart ??= RestartSchedule.Next(ScheduleTimes(), now);
            else
                scheduledRestart = null;

            bool isScheduled = scheduledRestart != null && (countdown == null || scheduledRestart < countdown);
            DateTime? next = isScheduled ? scheduledRestart : countdown;

            if (next == null)
            {
                if (countdownShown) timeremaininglabel.Text = IdleCountdownText;
                countdownShown = false;
                await UpdateAntiDupeAsync(null, serverRunning);
                return;
            }

            TimeSpan remaining = next.Value - now;
            if (remaining <= TimeSpan.Zero)
            {
                await KillAndRestartServerAsync();
                return;
            }

            countdownShown = true;
            timeremaininglabel.Text = $"Next restart in {(int)remaining.TotalHours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}\n"
                + $"at {next.Value:HH:mm}  ({(isScheduled ? "set time" : "countdown")})";
            await UpdateAntiDupeAsync(remaining, serverRunning);
        }

        // kickFirst: for a restart without the two minutes of notice that planned ones give AntiDupe/Rollback
        private async Task KillAndRestartServerAsync(bool kickFirst = false)
        {
            using var cancel = new CancellationTokenSource();
            restartInProgress = cancel;
            countdownEnd = null;
            scheduledRestart = null;
            countdownShown = false;
            EndAntiDupe();
            timeremaininglabel.Text = "Restarting the server...";
            buttonStart.Enabled = buttonRestart.Enabled = false; // only Stop can interrupt

            try
            {
                if (kickFirst) await KickAndLockAsync(cancel.Token);

                foreach (var process in Process.GetProcessesByName(ServerProcessName))
                {
                    await Task.Delay(1000, cancel.Token);
                    process.Kill();
                    await process.WaitForExitAsync(cancel.Token);
                    SendRestartingWebhook();
                }

                await Task.Delay(10000, cancel.Token);
                buttonStart_Click(this, EventArgs.Empty);
            }
            catch (OperationCanceledException)
            {
                // Stop was pressed, so the server stays off
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during restart: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                restartInProgress = null;
                buttonStart.Enabled = buttonRestart.Enabled = true;
            }
        }
    }
}
