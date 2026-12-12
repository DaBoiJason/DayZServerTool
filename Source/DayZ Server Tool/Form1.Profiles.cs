using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DayZ_Server_Tool
{
    // Server profiles: the <name>.json files next to the exe
    public partial class Form1
    {
        public class LatestProfile
        {
            public string? LatestProfileName { get; set; }
        }

        /// <summary>One value in a profile: how it is read from the form, shown on it, and cleared.</summary>
        private sealed record ProfileField(string Key, Func<object?> Get, Action<JToken?> Set, Action Reset);

        private static readonly string[] NotProfiles =
        {
            "LatestProfile.json", "DayZ Server Tool.deps.json",
            "DayZ Server Tool.runtimeconfig.json", "DayZ Server Tool.runtimeconfig.dev.json"
        };

        private ProfileField[] profileFields = Array.Empty<ProfileField>();

        private static ProfileField TextValue(string key, Control box) => new(key,
            () => box.Text,
            value => box.Text = value?.ToString() ?? string.Empty,
            () => box.Text = string.Empty);

        private static ProfileField CheckValue(string key, CheckBox box) => new(key,
            () => box.Checked,
            value => box.Checked = (bool?)value ?? false,
            () => box.Checked = false);

        private static ProfileField NumberValue(string key, NumericUpDown box) => new(key,
            () => box.Value,
            value => box.Value = (decimal?)value ?? 0,
            () => box.Value = 0);

        // A new setting only needs one line here. The order is the order in which they are loaded.
        private void CreateProfileFields()
        {
            var fields = new List<ProfileField>
            {
                TextValue("ExecutablePath", textBoxExePath),
                TextValue("Parameters", textBoxParameters),
                TextValue("Port", textBoxPort),
                TextValue("Config", textBoxConfig),
                TextValue("ModsDir", modDir),
                new("Cpu",
                    () => comboBoxCpu.SelectedItem?.ToString(),
                    value => comboBoxCpu.SelectedItem = value?.ToString() ?? string.Empty,
                    () => comboBoxCpu.SelectedIndex = DefaultCpuIndex),
                TextValue("profile", profileTextBox),
                CheckValue("FreezeCheckbox", FreezeCheckbox),
                CheckValue("MinimiseServer", minimiseServerBox),
                CheckValue("MinimiseToTray", trayCheckBox),
                CheckValue("CheckBoxDoLogs", checkBoxDoLogs),
                CheckValue("CheckBoxAdminLog", checkBoxAdminLog),
                CheckValue("CheckBoxNetLog", checkBoxNetLog),
                CheckValue("CheckBoxAllowExtraParams", checkBoxAllowExtraParams),
                TextValue("TextBoxMods", textBoxMods),
                TextValue("textBoxServerMods", textBoxServerMods),
                CheckValue("TimerEnabled", checkBoxEnableTimer),
                NumberValue("Hours", numericUpDownHours),
                NumberValue("Minutes", numericUpDownMinutes),
                NumberValue("Seconds", numericUpDownSeconds),
                new("ScheduledRestartTimes",
                    () => ScheduleTimes().ToArray(),
                    value => SetScheduleTimes(value is JArray times ? times.Select(time => time.ToString()) : Enumerable.Empty<string>()),
                    () => SetScheduleTimes(Enumerable.Empty<string>())),
                CheckValue("ScheduledRestartsEnabled", scheduleCheckBox),
                CheckValue("BEPathEnabled", BePathCheckbox),
                TextValue("BEPath", textboxBePath),
                // The ticks, also those not yet taken over into the start list. Loaded once the lists are filled.
                new("TickedMods", () => TickedOrNull(ModsCheckedListBox), _ => { }, () => { }),
                new("TickedServerMods", () => TickedOrNull(ServerModsCheckedListBox), _ => { }, () => { }),
                TextValue("WebhookURL", webhookTextBox),
                CheckValue("WebhookCheckbox", EnableWebhookCheckbox),
                CheckValue("StartWebhook", StartWebhookCheckbox),
                CheckValue("RestartWebhook", RestartWebhookCheckbox),
            };

            // The Discord embed values are stored as SavedEmbedOnStart... and SavedEmbedOnRestart...
            foreach (var (name, embed) in new[] { ("OnStart", OnStartEmbed), ("OnRestart", OnRestartEmbed) })
            {
                string prefix = "SavedEmbed" + name;
                fields.AddRange(new[]
                {
                    CheckValue(prefix + "DisplayTime", embed.DisplayTime),
                    TextValue(prefix + "Color", embed.Color),
                    TextValue(prefix + "BotName", embed.BotName),
                    TextValue(prefix + "BotAvatar", embed.BotAvatar),
                    TextValue(prefix + "MessagePrior", embed.MessagePrior),
                    TextValue(prefix + "ServerName", embed.ServerName),
                    TextValue(prefix + "ServerIcon", embed.ServerIcon),
                    TextValue(prefix + "ServerNameURL", embed.ServerNameUrl),
                    TextValue(prefix + "Title", embed.Title),
                    TextValue(prefix + "TitleURL", embed.TitleUrl),
                    TextValue(prefix + "BottomTitle", embed.BottomTitle),
                    TextValue(prefix + "BottomText", embed.BottomText),
                    TextValue(prefix + "BottomTextURL", embed.BottomTextUrl),
                    TextValue(prefix + "ContentImage", embed.ContentImage),
                    TextValue(prefix + "BigLogo", embed.BigLogo),
                });
            }

            fields.AddRange(new[]
            {
                CheckValue("EnableRconConfiguration", RconEnableCheckBox),
                CheckValue("RconAniDupe", AntiDupeCheckbox),
                new("RestrictRconSelectedIndex",
                    () => RestrictRcoComboBox.SelectedIndex,
                    value => RestrictRcoComboBox.SelectedIndex = (int?)value ?? 1,
                    () => RestrictRcoComboBox.SelectedIndex = 1),
                TextValue("RconPassword", RconPasswordTextBox),
                NumberValue("PortTest", RconPortNumeric),
                // Saved as text too, but loaded from PortTest
                new("RconPort", () => RconPortNumeric.Text, _ => { }, () => { }),
                CheckValue("DontShowAgain", DontShowAgainCheckbox),
                CheckValue("AdminChatAlert", checkBox1),
                new("AdminAlertVolume",
                    () => AdminVolume.Value,
                    value => AdminVolume.Value = Math.Clamp((int?)value ?? DefaultAlertVolume, 0, 10),
                    () => AdminVolume.Value = DefaultAlertVolume),
            });

            fields.AddRange(WarningProfileFields());

            profileFields = fields.ToArray();
        }

        private static string ProfilePath(string name) => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name + ".json");

        private void LoadProfilesFromDirectory()
        {
            var profiles = Directory.GetFiles(AppDomain.CurrentDomain.BaseDirectory, "*.json")
                .Where(file => !NotProfiles.Any(file.EndsWith))
                .Select(file => Path.GetFileNameWithoutExtension(file));

            comboBoxProfiles.Items.Clear();
            comboBoxProfiles.Items.AddRange(profiles.Cast<object>().ToArray());

            if (comboBoxProfiles.Items.Count > 0)
                comboBoxProfiles.SelectedIndex = 0; // Select the first item if any profiles are found
        }

        private void SaveLatestProfile(string profileName)
        {
            var latest = new LatestProfile { LatestProfileName = profileName };
            File.WriteAllText(ProfilePath("LatestProfile"), JsonConvert.SerializeObject(latest, Formatting.Indented));
        }

        private void LoadLatestProfileOnStart()
        {
            string latestProfilePath = ProfilePath("LatestProfile");
            if (!File.Exists(latestProfilePath)) return;

            var latest = JsonConvert.DeserializeObject<LatestProfile>(File.ReadAllText(latestProfilePath));
            if (!string.IsNullOrEmpty(latest?.LatestProfileName))
            {
                comboBoxProfiles.SelectedItem = latest.LatestProfileName;
            }
        }

        // Null while there is no list to tick in
        private static string[]? TickedOrNull(CheckedListBox list) =>
            list.Items.Count > 0 ? CheckedMods(list).ToArray() : null;

        // Older profiles have no saved ticks: there the start list decides
        private static void TickMods(CheckedListBox list, JToken? ticked, string startList) =>
            CheckModsInList(list, ticked is JArray mods ? string.Join(";", mods) : startList);

        private void saveFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(comboBoxProfiles.Text))
            {
                MessageBox.Show("Profile name cannot be empty.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string filePath = ProfilePath(comboBoxProfiles.Text);
            var profile = profileFields.ToDictionary(field => field.Key, field => field.Get());

            try
            {
                File.WriteAllText(filePath, JsonConvert.SerializeObject(profile, Formatting.Indented));
                string name = comboBoxProfiles.Text;
                LoadProfilesFromDirectory(); // Refresh the profile list after saving
                comboBoxProfiles.SelectedIndex = comboBoxProfiles.FindStringExact(name); // stay on the saved one
                SaveLatestProfile(name); // and open it next time
            }
            catch (Exception ex)
            {
                MessageBox.Show("An error occurred while saving: " + ex.Message);
            }
        }

        private void loadFileToolStripMenu_Click(object sender, EventArgs e)
        {
            if (comboBoxProfiles.SelectedItem == null)
            {
                MessageBox.Show("No profile selected.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else
            {
                ApplyProfile(comboBoxProfiles.SelectedItem.ToString()!);
            }

            ToggleTextBoxParameters();
        }

        private void ApplyProfile(string name)
        {
            string filePath = ProfilePath(name);
            if (!File.Exists(filePath))
            {
                MessageBox.Show("Selected profile file does not exist.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var profile = JsonConvert.DeserializeObject<JObject>(File.ReadAllText(filePath));
            foreach (ProfileField field in profileFields) field.Set(profile?[field.Key]);

            ModsCheckedListBox.Items.Clear();
            ServerModsCheckedListBox.Items.Clear();
            // A profile without a mods folder is fine, one that points to a missing folder is not
            if (modDir.Text.Length > 0 && !Directory.Exists(modDir.Text))
            {
                MessageBox.Show("The mods directory does not exist.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (modDir.Text.Length > 0) ListModFolders(modDir.Text);
            TickMods(ModsCheckedListBox, profile?["TickedMods"], textBoxMods.Text);
            TickMods(ServerModsCheckedListBox, profile?["TickedServerMods"], textBoxServerMods.Text);
            RconPasswordTextBox_TextChanged(this, EventArgs.Empty);
            UpdateButtonsState();
            ToggleTimerFields();
            ToggleWebhookField();
            rconEnableCheckBox_CheckedChanged(this, EventArgs.Empty);
            SaveLatestProfile(name);
        }

        private void newProfileButton_Click(object sender, EventArgs e)
        {
            foreach (ProfileField field in profileFields) field.Reset();

            LoadProfilesFromDirectory();
            comboBoxProfiles.SelectedIndex = -1;

            ModsCheckedListBox.Items.Clear();
            ServerModsCheckedListBox.Items.Clear();
            UpdateButtonsState();
        }

        private void DeleteProfile_Click(object sender, EventArgs e)
        {
            if (comboBoxProfiles.SelectedItem == null)
            {
                MessageBox.Show("No profile selected for deletion.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string name = comboBoxProfiles.SelectedItem.ToString()!;
            var confirmation = MessageBox.Show($"Are you sure you want to delete the profile '{name}'?",
                "Confirm Deletion", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirmation != DialogResult.Yes) return;

            try
            {
                if (File.Exists(ProfilePath(name)))
                {
                    File.Delete(ProfilePath(name));
                    MessageBox.Show("Profile deleted successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Profile file does not exist.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

                LoadProfilesFromDirectory();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred while deleting the profile: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void refreshProfilesToolStripMenuItem_Click_1(object sender, EventArgs e)
        {
            LoadProfilesFromDirectory();
        }
    }
}
