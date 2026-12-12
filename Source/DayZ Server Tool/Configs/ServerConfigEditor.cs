namespace DayZ_Server_Tool
{
    /// <summary>The Configs tab: serverDZ.cfg shown as one row per variable.</summary>
    public sealed class ServerConfigEditor : UserControl
    {
        private sealed record RowState(SettingInfo Info, string Original);

        private readonly ComboBox fileSelector = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Button saveButton = new() { Text = "Save", Enabled = false };
        private readonly Button reloadButton = new() { Text = "Reload", Enabled = false };
        private readonly CheckBox additionalBox = new() { Text = "Show additional parameters", AutoSize = true };
        private readonly Label status = new() { AutoSize = true };
        private readonly DataGridView grid = new();
        private ConfigFile? file;
        private string? path;

        /// <summary>The server's mpmissions folder. Its subfolders are offered for "template".</summary>
        public string? MissionsFolder { get; set; }

        public bool HasChanges => file != null && ChangedRows().Any();
        public string? FilePath => file?.Path;

        public ServerConfigEditor()
        {
            Size = new Size(892, 674);
            fileSelector.SetBounds(10, 12, 300, 23);
            saveButton.SetBounds(320, 10, 90, 28);
            reloadButton.SetBounds(416, 10, 90, 28);
            additionalBox.Location = new Point(520, 14);
            status.Location = new Point(10, 46);

            grid.SetBounds(10, 68, Width - 20, Height - 78);
            grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            grid.RowHeadersVisible = false;
            grid.BackgroundColor = Color.White;
            grid.EditMode = DataGridViewEditMode.EditOnEnter; // one click to type or pick
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Setting", Width = 270, ReadOnly = true, SortMode = DataGridViewColumnSortMode.NotSortable });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Value", Width = 300, SortMode = DataGridViewColumnSortMode.NotSortable });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Description", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, ReadOnly = true, SortMode = DataGridViewColumnSortMode.NotSortable });
            grid.Columns[2].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.Columns[2].DefaultCellStyle.ForeColor = Color.DimGray;

            Controls.AddRange(new Control[] { fileSelector, saveButton, reloadButton, additionalBox, status, grid });
            BackColor = Theme.Page;
            Theme.Button(saveButton, ButtonKind.Primary);
            Theme.Button(reloadButton, ButtonKind.Secondary);
            Theme.Grid(grid);

            saveButton.Click += (s, e) => Save();
            reloadButton.Click += (s, e) => Reload();
            additionalBox.CheckedChanged += (s, e) => ShowAdditional();
            grid.CellValueChanged += (s, e) => ShowState();
            // Report a dropdown pick at once, not only after leaving the cell
            grid.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (grid.CurrentCell is DataGridViewComboBoxCell && grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            grid.CellEndEdit += (s, e) => ShowState();
        }

        /// <summary>Places the bar above the grid and the columns for the given zoom.</summary>
        public void ApplyScale(float scale)
        {
            int S(int value) => (int)Math.Round(value * scale);

            fileSelector.SetBounds(S(10), S(12), S(300), S(23));
            saveButton.SetBounds(S(320), S(10), S(90), S(28));
            reloadButton.SetBounds(S(416), S(10), S(90), S(28));
            additionalBox.Location = new Point(S(520), S(14));
            status.Location = new Point(S(10), S(46));
            grid.SetBounds(S(10), S(68), ClientSize.Width - S(20), ClientSize.Height - S(78));
            grid.Columns[0].Width = S(270);
            grid.Columns[1].Width = S(300);
        }

        /// <summary>Loads the config. Unsaved edits to the same file are left alone.</summary>
        public void Open(string? configPath)
        {
            grid.EndEdit();
            if (HasChanges)
            {
                if (string.Equals(file!.Path, configPath, StringComparison.OrdinalIgnoreCase)) return;

                if (MessageBox.Show($"The server config has changed. Save your edits to the previous file first?\n\n{file.Path}",
                        "Unsaved Config", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes && !Save()) return;
            }

            path = configPath;
            fileSelector.Items.Clear();
            if (path != null)
            {
                fileSelector.Items.Add(System.IO.Path.GetFileName(path));
                fileSelector.SelectedIndex = 0;
            }
            Load();
        }

        private void Reload()
        {
            grid.EndEdit();
            if (HasChanges && MessageBox.Show("Discard your unsaved changes and load the file again?", "Reload Config",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            Load();
        }

        private new void Load()
        {
            file = null;
            grid.Rows.Clear();
            string problem = path == null ? "Set the server's executable path and config name on the Main tab."
                : $"File not found: {path}";
            if (path != null && File.Exists(path))
            {
                try
                {
                    file = ConfigFile.Load(path);
                    Fill(file.Text);
                }
                catch (Exception ex)
                {
                    file = null;
                    problem = "Could not open the file: " + ex.Message;
                }
            }

            reloadButton.Enabled = path != null;
            ShowAdditional();
            ShowState();
            if (file == null) status.Text = problem;
        }

        private void Fill(string text)
        {
            Dictionary<string, ServerConfig.Entry> entries = ServerConfig.Read(text);
            foreach (SettingInfo info in ServerConfig.Settings)
            {
                entries.TryGetValue(info.Name, out ServerConfig.Entry? entry);
                AddRow(info, entry == null ? "" : info.ToDisplay(entry.Raw), entry != null);
            }

            // Anything else in the file stays editable too
            var known = ServerConfig.Settings.Select(s => s.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (ServerConfig.Entry entry in entries.Values.Where(e => !known.Contains(e.Name)).OrderBy(e => e.Start))
            {
                SettingKind kind = entry.IsArray ? SettingKind.Array : entry.Raw.StartsWith('"') ? SettingKind.Text : SettingKind.Number;
                var info = new SettingInfo(entry.Name, kind, true, "Other setting found in your file");
                AddRow(info, info.ToDisplay(entry.Raw), true);
            }
        }

        private string[] MissionNames()
        {
            if (!Directory.Exists(MissionsFolder)) return Array.Empty<string>();

            return Directory.GetDirectories(MissionsFolder)
                .Select(folder => System.IO.Path.GetFileName(folder))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private void AddRow(SettingInfo info, string value, bool inFile)
        {
            // Without the folder, the mission name can still be typed
            if (info.Name == "template") info = info with { Choices = MissionNames() };

            int index = grid.Rows.Add(info.FileName, null, inFile ? info.Description : "(not in your file) " + info.Description);
            DataGridViewRow row = grid.Rows[index];
            row.Tag = new RowState(info, value);

            if (info.Choices.Length > 0)
            {
                var cell = new DataGridViewComboBoxCell { FlatStyle = FlatStyle.Flat };
                if (!inFile) cell.Items.Add("");
                cell.Items.AddRange(info.Choices.Cast<object>().ToArray());
                if (inFile && !info.Choices.Contains(value)) cell.Items.Add(value); // keep an unusual value as it is
                row.Cells[1] = cell;
            }
            row.Cells[1].Value = value;
        }

        private IEnumerable<DataGridViewRow> ChangedRows() => grid.Rows.Cast<DataGridViewRow>()
            .Where(row => Convert.ToString(row.Cells[1].Value) != ((RowState)row.Tag!).Original);

        private void ShowAdditional()
        {
            grid.EndEdit();
            grid.CurrentCell = null; // a selected row cannot be hidden
            foreach (DataGridViewRow row in grid.Rows) row.Visible = additionalBox.Checked || !((RowState)row.Tag!).Info.Additional;
        }

        private void ShowState()
        {
            if (file == null)
            {
                saveButton.Enabled = false;
                return;
            }

            bool changed = HasChanges;
            saveButton.Enabled = changed;
            status.ForeColor = changed ? Theme.Warning : Theme.Muted;
            status.Text = changed ? "Unsaved changes - " + file.Path : file.Path;
        }

        public bool Save()
        {
            if (file == null) return false;

            grid.EndEdit();
            var changes = new List<(string Name, bool IsArray, string Raw)>();
            foreach (DataGridViewRow row in ChangedRows())
            {
                SettingInfo info = ((RowState)row.Tag!).Info;
                string? raw = info.ToRaw(Convert.ToString(row.Cells[1].Value) ?? "", out string problem);
                if (raw == null)
                {
                    MessageBox.Show($"{info.FileName} {problem}.", "Save Config", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
                changes.Add((info.Name, info.Kind == SettingKind.Array, raw));
            }
            if (changes.Count == 0) return true;

            if (file.ChangedOnDisk && MessageBox.Show("The file was changed outside the tool since you opened it. Save your changes into the new version?",
                    "Save Config", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return false;

            try
            {
                // Read again, so that edits made outside the tool are kept
                ConfigFile latest = ConfigFile.Load(file.Path);
                latest.Save(ServerConfig.Apply(latest.Text, changes));
                Load();
                status.Text = $"Saved at {DateTime.Now:HH:mm:ss}. Restart the server to apply. - {path}";
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not save the config: " + ex.Message, "Save Config", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
    }
}
