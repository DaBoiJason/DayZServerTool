using System.Diagnostics;

namespace DayZ_Server_Tool
{
    // Startup and the menu links. Each feature is in its own Form1.<Feature>.cs file.
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
            using (Stream? icon = typeof(Form1).Assembly.GetManifestResourceStream("app.ico"))
                if (icon != null) Icon = new Icon(icon);
            InitializeRestartSchedule();
            CreateProfileFields();
            LoadProfilesFromDirectory();
            InitializeCpuDropdown();
            textBoxParameters.Enabled = false;
            modDir.Enabled = false;
            comboBoxProfiles.SelectedIndex = -1;
            ToggleTimerFields();
            LoadLatestProfileOnStart();
            loadFileToolStripMenu_Click(this, EventArgs.Empty);
            tabControl1_SelectedIndexChanged(this, EventArgs.Empty);
            InitializeTooltip();
            _ = CheckForUpdatesAsync();
            VersionNumber.Text = $"Version {CurrentVersion}";
            RconPasswordTextBox.PasswordChar = '*';
            ShowRconPass.Enabled = true;
            RconPasswordTextBox.TextChanged += RconPasswordTextBox_TextChanged;
            ShowRconPass.MouseDown += ShowRconPass_MouseDown;
            ShowRconPass.MouseUp += ShowRconPass_MouseUp;
            checkBoxAllowExtraParams.CheckedChanged += CheckBoxAllowExtraParams_CheckedChanged;
            RconEnableCheckBox.CheckedChanged += rconEnableCheckBox_CheckedChanged;
            PopulateRconConfigFileComboBox();

            InitializeUsageMonitor();
            InitializePlayerList();
            InitializeRconConsole();
            InitializeConfigEditor();
            InitializePages();
            InitializeScaling(); // after the above, so that it includes the controls added there
            InitializeThemeMenu(); // last: it colours everything
        }

        private void InitializeTooltip()
        {
            toolTip = new ToolTip();
            toolTip.SetToolTip(checkBoxAllowExtraParams, "WARNING: Allowing extra parameters can cause issues if not used correctly.");
            toolTip.SetToolTip(AntiDupeCheckbox, "Kicks everyone, then locks the server, 2 minutes before a restart made by this tool.");
        }

        private void discordServerToolStripMenuItem_Click(object sender, EventArgs e) => OpenLink("https://discord.gg/FbAB8s9gFw");

        private void checkForUpdatesToolStripMenuItem_Click(object sender, EventArgs e) => OpenLink("https://github.com/DaBoiJason/DayZServerTool");

        private static void OpenLink(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                // e.g. no browser is installed
                MessageBox.Show("An error occurred while trying to open the link: " + ex.Message);
            }
        }
    }
}
