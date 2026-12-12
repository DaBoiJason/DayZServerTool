using System.Net;
using System.Net.Sockets;
using System.Text;

namespace DayZ_Server_Tool
{
    // "Rcon Settings" tab: the password and port, and BattlEye's server config
    public partial class Form1
    {
        private string BattlEyeFolder => $"{Path.GetDirectoryName(textBoxExePath.Text)}\\{profileTextBox.Text}\\BattlEye\\";

        private void rconEnableCheckBox_CheckedChanged(object? sender, EventArgs e)
        {
            bool enabled = RconEnableCheckBox.Checked;
            RestrictRcoComboBox.Enabled = enabled;
            AntiDupeCheckbox.Enabled = enabled;
            RconPasswordTextBox.Enabled = enabled;
            ShowRconPass.Enabled = enabled;
            RandomGeneratePassowrd.Enabled = enabled;
            RconPortNumeric.Enabled = enabled;
            RconConfigFileComboBox.Enabled = enabled;
            WriteRconCFG.Enabled = enabled;
        }

        private void RconPasswordTextBox_TextChanged(object? sender, EventArgs e)
        {
            ShowRconPass.Enabled = RconPasswordTextBox.Text.Length > 0;
        }

        private void ShowRconPass_MouseDown(object? sender, MouseEventArgs e)
        {
            if (RconPasswordTextBox.Text.Length > 0) RconPasswordTextBox.PasswordChar = '\0'; // show
        }

        private void ShowRconPass_MouseUp(object? sender, MouseEventArgs e)
        {
            RconPasswordTextBox.PasswordChar = '*'; // hide
        }

        private void RandomGeneratePassowrd_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("Do you want to generate a strong random 20-character password?",
                "Generate Password", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes) RconPasswordTextBox.Text = GenerateRandomPassword(20);
        }

        // At least one upper case letter, lower case letter, digit and symbol
        private static string GenerateRandomPassword(int length)
        {
            string[] groups = { "ABCDEFGHIJKLMNOPQRSTUVWXYZ", "abcdefghijklmnopqrstuvwxyz", "0123456789", "!@#$%^&*()_-+=<>?" };
            string all = string.Concat(groups);
            var random = new Random();
            var password = new StringBuilder();

            foreach (string group in groups) password.Append(group[random.Next(group.Length)]);
            while (password.Length < length) password.Append(all[random.Next(all.Length)]);

            return new string(password.ToString().OrderBy(_ => random.Next()).ToArray());
        }

        private void OverWriteRconCFG_Click(object sender, EventArgs e)
        {
            string folder = BattlEyeFolder;
            var answer = MessageBox.Show($"Delete every .cfg file in this folder and create a new BEServer_x64.cfg?\n\n{folder}",
                "Create new BattlEye config", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;

            try
            {
                if (Directory.Exists(folder))
                {
                    foreach (string file in Directory.GetFiles(folder, "*.cfg")) File.Delete(file);
                }
            }
            catch (Exception ex)
            {
                RConsoleOutput.AppendText($"Error deleting files: {ex.Message}\r\n");
            }

            WriteBattlEyeConfig(folder + "BEServer_x64.cfg");
            PopulateRconConfigFileComboBox();
        }

        private const string NewConfigName = "BEServer_x64.cfg";

        // Says under the file list how things stand, instead of a pop-up
        private readonly Label rconConfigHint = new();

        private bool ServerFolderKnown => !string.IsNullOrEmpty(Path.GetDirectoryName(textBoxExePath.Text));

        private bool BattlEyeConfigExists =>
            Directory.Exists(BattlEyeFolder) && Directory.EnumerateFiles(BattlEyeFolder, "*.cfg").Any();

        private void ShowRconHint(string text, bool attention = false)
        {
            rconConfigHint.Text = text;
            rconConfigHint.ForeColor = attention ? Theme.Heading : Theme.Muted;
        }

        private void WriteRconCFG_Click(object sender, EventArgs e)
        {
            if (!ServerFolderKnown)
            {
                ShowRconHint("Choose the server program on the Main tab first.", attention: true);
                return;
            }

            string name = RconConfigFileComboBox.Text.Length > 0 ? RconConfigFileComboBox.Text : NewConfigName;
            if (!WriteBattlEyeConfig(BattlEyeFolder + name)) return;

            PopulateRconConfigFileComboBox();
            ShowRconHint($"Saved to {name}.");
        }

        // A new profile has no BattlEye folder yet. Making the config before the start saves starting the server twice.
        private void CreateMissingBattlEyeConfig()
        {
            // With a custom BattlEye folder the files there are looked after by the user
            if (!RconEnableCheckBox.Checked || BePathCheckbox.Checked || !ServerFolderKnown || BattlEyeConfigExists) return;

            if (RconPasswordTextBox.Text.Length == 0)
            {
                AppendToConsole("No RCON password is set, so no BattlEye config was made. Set one on the Rcon Settings tab.");
                return;
            }

            if (!WriteBattlEyeConfig(BattlEyeFolder + NewConfigName)) return;

            AppendToConsole("Made the BattlEye config for RCON in " + BattlEyeFolder);
            PopulateRconConfigFileComboBox();
        }

        private bool WriteBattlEyeConfig(string path)
        {
            string restrict = RestrictRcoComboBox.SelectedIndex switch { 0 => "0", 1 => "1", _ => "" };
            string[] lines = { $"RConPassword {RconPasswordTextBox.Text}", $"RestrictRCon {restrict}", $"RConPort {RconPortNumeric.Text}" };
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllLines(path, lines);
                return true;
            }
            catch (Exception ex)
            {
                AppendToConsole("The BattlEye config could not be written: " + ex.Message);
                ShowRconHint("The file could not be written. See the console for why.", attention: true);
                return false;
            }
        }

        private void PopulateRconConfigFileComboBox()
        {
            RconConfigFileComboBox.Items.Clear();

            if (!ServerFolderKnown)
            {
                ShowRconHint("Choose the server program on the Main tab first.");
                return;
            }
            if (!BattlEyeConfigExists)
            {
                ShowRconHint("No config here yet, which is normal for a new profile.\n"
                    + "Set a password, then press Start server (or Save)\nand it is made for you.", attention: true);
                return;
            }

            foreach (string file in Directory.GetFiles(BattlEyeFolder, "*.cfg"))
                RconConfigFileComboBox.Items.Add(Path.GetFileName(file));
            ShowRconHint("Choosing a file loads its settings.\n\"Delete all\" removes every .cfg file in the BattlEye folder first.");
        }

        private void RconConfigFileComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            string? selected = RconConfigFileComboBox.SelectedItem?.ToString();
            if (selected != null) LoadConfigFile(Path.Combine(BattlEyeFolder, selected));
        }

        private void LoadConfigFile(string path)
        {
            string[] lines = File.ReadAllLines(path);
            if (lines.Length != 3)
            {
                MessageBox.Show("The configuration file format is incorrect.");
                return;
            }

            if (lines[0].StartsWith("RConPassword")) RconPasswordTextBox.Text = lines[0].Split(' ')[1];
            if (lines[1].StartsWith("RestrictRCon")) RestrictRcoComboBox.SelectedItem = int.Parse(lines[1].Split(' ')[1]) == 0 ? "NO" : "YES";
            if (lines[2].StartsWith("RConPort")) RconPortNumeric.Value = int.Parse(lines[2].Split(' ')[1]);
        }

        private static string GetLocalIPv4Address() =>
            Dns.GetHostAddresses(Dns.GetHostName())
                .FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork)?.ToString() ?? "";
    }
}
