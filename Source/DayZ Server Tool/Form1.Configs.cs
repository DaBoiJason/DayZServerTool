namespace DayZ_Server_Tool
{
    // Connects the Configs tab to the rest of the window
    public partial class Form1
    {
        private readonly ServerConfigEditor configEditor = new() { Dock = DockStyle.Fill };

        private void InitializeConfigEditor()
        {
            tabPage12.Controls.Add(configEditor);

            tabControl1.SelectedIndexChanged += (s, e) =>
            {
                if (tabControl1.SelectedTab != tabPage12) return;

                string? serverFolder = Path.GetDirectoryName(textBoxExePath.Text);
                configEditor.MissionsFolder = string.IsNullOrEmpty(serverFolder) ? null : Path.Combine(serverFolder, "mpmissions");
                configEditor.Open(ServerConfigPath());
            };
            FormClosing += (s, e) =>
            {
                if (!configEditor.HasChanges) return;

                DialogResult answer = MessageBox.Show($"Save your changes to {Path.GetFileName(configEditor.FilePath)}?",
                    "Unsaved Config", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                if (answer == DialogResult.Cancel || (answer == DialogResult.Yes && !configEditor.Save())) e.Cancel = true;
            };
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (HandleZoomKey(keyData)) return true;

            if (keyData == (Keys.Control | Keys.S) && tabControl1.SelectedTab == tabPage12)
            {
                configEditor.Save();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // The config named on the Main tab, which the server looks for in its own folder
        private string? ServerConfigPath()
        {
            string config = textBoxConfig.Text.Trim();
            string? serverFolder = Path.GetDirectoryName(textBoxExePath.Text);
            if (config.Length == 0 || string.IsNullOrEmpty(serverFolder)) return null;

            return Path.Combine(serverFolder, config);
        }
    }
}
