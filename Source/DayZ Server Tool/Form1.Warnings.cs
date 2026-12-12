using System.Diagnostics;
using Newtonsoft.Json.Linq;

namespace DayZ_Server_Tool
{
    // Restart warnings: written into the mission's messages.xml at every start
    public partial class Form1
    {
        private IEnumerable<RestartWarning> Warnings()
        {
            warningsGrid.EndEdit(); // include a message that is still being typed
            return warningsGrid.Rows.Cast<DataGridViewRow>().Select(row => new RestartWarning(
                (int)row.Tag!, (bool)row.Cells[0].Value, row.Cells[2].Value?.ToString() ?? "")).ToList();
        }

        // Fills the list, the longest time first, with one row per time
        private void SetWarnings(IEnumerable<RestartWarning> warnings)
        {
            var list = warnings.Where(w => w.Minutes > 0)
                .GroupBy(w => w.Minutes)
                .Select(group => group.Last())
                .OrderByDescending(w => w.Minutes)
                .ToList();

            warningsGrid.EndEdit();
            warningsGrid.Rows.Clear();
            foreach (RestartWarning warning in list)
            {
                int row = warningsGrid.Rows.Add(warning.Enabled, RestartWarnings.Duration(warning.Minutes), warning.Text);
                warningsGrid.Rows[row].Tag = warning.Minutes;
            }
            warningsGrid.ClearSelection();
        }

        // Adding a time that is already listed switches it on and changes its message
        private void AddWarning()
        {
            int minutes = (int)warningHoursBox.Value * 60 + (int)warningMinutesBox.Value;
            if (minutes == 0)
            {
                MessageBox.Show("Choose how long before the restart the warning should be shown.", "Restart Warnings",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var current = Warnings().ToList();
            string text = warningTextBox.Text.Trim();
            if (text.Length == 0)
                text = current.FirstOrDefault(w => w.Minutes == minutes)?.Text ?? RestartWarnings.StandardText(minutes);

            SetWarnings(current.Append(new RestartWarning(minutes, true, text)));
            warningTextBox.Clear();

            foreach (DataGridViewRow row in warningsGrid.Rows)
            {
                if ((int)row.Tag! != minutes) continue;
                row.Selected = true;
                warningsGrid.FirstDisplayedScrollingRowIndex = row.Index;
            }
        }

        private void RemoveSelectedWarnings()
        {
            var selected = warningsGrid.SelectedRows.Cast<DataGridViewRow>().Select(row => (int)row.Tag!).ToHashSet();
            SetWarnings(Warnings().Where(warning => !selected.Contains(warning.Minutes)));
        }

        private IEnumerable<ProfileField> WarningProfileFields() => new[]
        {
            CheckValue("RestartWarningsEnabled", warningsCheckBox),
            new ProfileField("RestartWarningLoadMinutes",
                () => loadMinutesBox.Value,
                value => loadMinutesBox.Value = Math.Clamp((decimal?)value ?? 1, 0, loadMinutesBox.Maximum),
                () => loadMinutesBox.Value = 1),
            new ProfileField("RestartWarnings",
                () => Warnings().ToArray(),
                value => SetWarnings(value is JArray saved
                    ? saved.Select(item => item.ToObject<RestartWarning>()!).Where(item => item.Text != null)
                    : RestartWarnings.Defaults),
                () => SetWarnings(RestartWarnings.Defaults)),
        };

        private void ToggleWarningFields()
        {
            bool unlocked = !restartSettingsLocked;
            warningsCheckBox.Enabled = unlocked;
            bool enabled = unlocked && warningsCheckBox.Checked;
            loadMinutesBox.Enabled = enabled;
            warningHoursBox.Enabled = enabled;
            warningMinutesBox.Enabled = enabled;
            warningTextBox.Enabled = enabled;
            addWarningButton.Enabled = enabled;
            removeWarningButton.Enabled = enabled;
            defaultWarningsButton.Enabled = enabled;

            // Read-only rather than disabled, so the list can still be scrolled
            warningsGrid.ReadOnly = !enabled;
            warningsGrid.Columns[1].ReadOnly = true;
            warningsGrid.DefaultCellStyle.ForeColor = enabled ? Theme.Text : Theme.Muted;
        }

        // The value of a setting in serverDZ.cfg, without quotes
        private string? ServerSetting(string name)
        {
            string? path = ServerConfigPath();
            if (path == null || !File.Exists(path)) return null;

            var settings = ServerConfig.Read(ConfigFile.Load(path).Text);
            return settings.TryGetValue(name, out var entry) ? entry.Raw.Trim().Trim('"') : null;
        }

        // mpmissions\<template>\db\messages.xml, or null if that folder cannot be found
        private string? MessagesXmlPath()
        {
            try
            {
                string? mission = ServerSetting("template");
                if (string.IsNullOrEmpty(mission)) return null;

                string folder = Path.Combine(Path.GetDirectoryName(textBoxExePath.Text)!, "mpmissions", mission, "db");
                return Directory.Exists(folder) ? Path.Combine(folder, "messages.xml") : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void ShowMessagesPath()
        {
            warningsPathLabel.Text = MessagesXmlPath() is { } path
                ? "File: " + path
                : "messages.xml not found. Check the server path and config name on the Main tab, and \"template\" on the Configs tab.";
        }

        // How long after a start made now the restart will come
        private TimeSpan? TimeUntilRestartAfterStart()
        {
            var until = new List<TimeSpan>();

            var interval = new TimeSpan((int)numericUpDownHours.Value, (int)numericUpDownMinutes.Value, (int)numericUpDownSeconds.Value);
            if (checkBoxEnableTimer.Checked && interval > TimeSpan.Zero) until.Add(interval + StartupDelay);

            DateTime now = DateTime.Now;
            if (scheduleCheckBox.Checked && RestartSchedule.Next(ScheduleTimes(), now) is { } next) until.Add(next - now);

            return until.Count > 0 ? until.Min() : null;
        }

        /// <summary>
        /// Called just before the server starts, which is when it reads messages.xml.
        /// Problems are only reported on the page and in the console: nobody may be at the PC.
        /// </summary>
        private void WriteRestartWarnings()
        {
            bool wanted = warningsCheckBox.Checked;
            try
            {
                string? path = MessagesXmlPath();
                if (path == null)
                {
                    if (wanted) ReportWarnings("Restart warnings NOT written: messages.xml was not found.", problem: true);
                    return;
                }
                if (!File.Exists(path))
                {
                    if (!wanted) return;
                    File.WriteAllText(path, RestartWarnings.EmptyFile);
                }

                TimeSpan? until = TimeUntilRestartAfterStart();
                List<(int Delay, string Text)> messages = wanted && until != null
                    ? RestartWarnings.Plan(Warnings(), until.Value, (int)loadMinutesBox.Value)
                    : new();

                // Without a block of ours in the file and nothing to add, the text stays the same
                ConfigFile file = ConfigFile.Load(path);
                string updated = RestartWarnings.Replace(file.Text, messages);
                if (updated != file.Text)
                {
                    if (!File.Exists(path + ".original")) File.Copy(path, path + ".original");
                    file.Save(updated);
                }

                if (!wanted) return;
                ReportWarnings(until == null
                    ? "No restart is planned, so there are no warnings to write."
                    : $"{messages.Count} warning(s) written for this run ({DateTime.Now:HH:mm}).", problem: false);
            }
            catch (Exception ex)
            {
                ReportWarnings("Restart warnings NOT written: " + ex.Message, problem: true);
            }
        }

        private void ReportWarnings(string text, bool problem)
        {
            warningsStatusLabel.ForeColor = problem ? Theme.Warning : Theme.Good;
            warningsStatusLabel.Text = text;
            AppendToConsole(text);
        }

        private void OpenMessagesXml()
        {
            string? path = MessagesXmlPath();
            if (path == null || !File.Exists(path))
            {
                MessageBox.Show("There is no messages.xml yet. It is created when the server is started with warnings on.",
                    "messages.xml", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo("notepad.exe", $"\"{path}\"") { UseShellExecute = false });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not open the file: " + ex.Message);
            }
        }
    }
}
