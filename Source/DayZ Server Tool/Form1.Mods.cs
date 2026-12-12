namespace DayZ_Server_Tool
{
    // Mods tab: choosing mods and copying them and their keys into the server folder
    public partial class Form1
    {
        private void buttonBrowseMods_Click(object sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog { Description = "Select Mods Directory" };
            if (dialog.ShowDialog() != DialogResult.OK) return;

            ModsCheckedListBox.Items.Clear();
            ServerModsCheckedListBox.Items.Clear();
            ListModFolders(dialog.SelectedPath);
            modDir.Text = dialog.SelectedPath;
            UpdateButtonsState();
        }

        private void ListModFolders(string modsDirectory)
        {
            foreach (string directory in Directory.GetDirectories(modsDirectory))
            {
                string folderName = Path.GetFileName(directory);
                if (folderName == "!DO_NOT_CHANGE_FILES_IN_THESE_FOLDERS") continue;

                ModsCheckedListBox.Items.Add(folderName);
                if (folderName.StartsWith("@")) ServerModsCheckedListBox.Items.Add(folderName);
            }
        }

        private static List<string> SplitMods(string text) =>
            text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        private static IEnumerable<string> CheckedMods(CheckedListBox list) =>
            list.CheckedItems.Cast<object>().Select(item => item.ToString()!);

        private static void CheckModsInList(CheckedListBox list, string modsText)
        {
            List<string> selected = SplitMods(modsText);
            for (int i = 0; i < list.Items.Count; i++)
            {
                if (selected.Contains(list.Items[i].ToString()!)) list.SetItemChecked(i, true);
            }
        }

        private void UpdateButtonsState()
        {
            bool hasItems = ModsCheckedListBox.Items.Count > 0;
            ModKeys.Enabled = hasItems;
            Mods.Enabled = hasItems;
            ServerKeys.Enabled = hasItems;
            ServerMods.Enabled = hasItems;
        }

        private void buttonUpdateMods_Click(object sender, EventArgs e)
        {
            textBoxMods.Text = string.Join(";", CheckedMods(ModsCheckedListBox));
        }

        private void buttonUpdateServerMods_Click(object sender, EventArgs e)
        {
            textBoxServerMods.Text = string.Join(";", CheckedMods(ServerModsCheckedListBox));
        }

        private void Keys_Click(object sender, EventArgs e) => CopyKeys(ModsCheckedListBox, textBoxMods.Text, progressBar);

        private void ServerKeys_Click(object sender, EventArgs e) => CopyKeys(ServerModsCheckedListBox, textBoxServerMods.Text, progressBar2);

        private void Mods_Click(object sender, EventArgs e)
        {
            CopyMods(ModsCheckedListBox, textBoxMods.Text, progressBar1, "mod", "Mods copied successfully.");
        }

        private void ServerMods_Click(object sender, EventArgs e)
        {
            CopyMods(ServerModsCheckedListBox, textBoxServerMods.Text, progressBar3, "server mod", "Server mods copied successfully.");
        }

        private bool ModFieldsFilled()
        {
            if (!string.IsNullOrEmpty(modDir.Text) && !string.IsNullOrEmpty(textBoxExePath.Text)) return true;

            MessageBox.Show("Please make sure modDir and textBoxExePath fields are populated.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }

        private void CopyKeys(CheckedListBox list, string modsText, ProgressBar progress)
        {
            if (!ModFieldsFilled()) return;

            string destination = Path.Combine(Path.GetDirectoryName(textBoxExePath.Text)!, "keys");
            Directory.CreateDirectory(destination);

            List<string> mods = CheckedMods(list).Concat(SplitMods(modsText)).Distinct().ToList();
            progress.Value = 0;
            progress.Maximum = mods.Count;

            foreach (string mod in mods)
            {
                string modPath = Path.Combine(modDir.Text, mod);
                if (Directory.Exists(modPath))
                {
                    var keyFolders = Directory.GetDirectories(modPath)
                        .Where(folder => folder.EndsWith("key", StringComparison.OrdinalIgnoreCase)
                                         || folder.EndsWith("keys", StringComparison.OrdinalIgnoreCase));
                    foreach (string keyFolder in keyFolders)
                    {
                        try
                        {
                            CopyDirectory(keyFolder, destination);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Error copying files from {keyFolder}: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
                else
                {
                    MessageBox.Show($"Mod directory '{mod}' not found in '{modDir.Text}'.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                progress.Value += 1;
            }

            MessageBox.Show("Key files copied successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void CopyMods(CheckedListBox list, string modsText, ProgressBar progress, string kind, string done)
        {
            if (!ModFieldsFilled()) return;

            string serverFolder = Path.GetDirectoryName(textBoxExePath.Text)!;
            if (!Directory.Exists(serverFolder))
            {
                MessageBox.Show($"Destination directory '{serverFolder}' does not exist.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // The ticked ones and those typed into the start list
            List<string> mods = CheckedMods(list).Concat(SplitMods(modsText)).Distinct().ToList();
            progress.Value = 0;
            progress.Maximum = mods.Count;

            foreach (string mod in mods)
            {
                string source = Path.Combine(modDir.Text, mod);
                if (Directory.Exists(source))
                {
                    try
                    {
                        CopyDirectory(source, Path.Combine(serverFolder, mod));
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error copying {kind} '{mod}': {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                else
                {
                    MessageBox.Show($"Mod directory '{mod}' not found in '{modDir.Text}'.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                progress.Value += 1;
            }

            MessageBox.Show(done, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Copies a folder with everything in it, overwriting existing files
        private static void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);

            foreach (string file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);

            foreach (string folder in Directory.GetDirectories(source))
                CopyDirectory(folder, Path.Combine(destination, Path.GetFileName(folder)));
        }
    }
}
