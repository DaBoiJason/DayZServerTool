namespace DayZ_Server_Tool
{
    // How the Restart tab looks: a status bar, the two ways of restarting on the left, the warnings on the right
    public partial class Form1
    {
        private readonly Card statusCard = new("Status", 16, 12, 1116, 104);
        private readonly Card countdownCard = new("Restart after a countdown", 16, 128, 380, 190);
        private readonly Card setTimesCard = new("Restart at set times", 16, 330, 380, 342);
        private readonly Card warningsCard = new("Restart warnings in game", 408, 128, 724, 544);
        private readonly Label setTimesHint = new();
        private readonly Label settingsLockedLabel = new();

        private readonly CheckBox scheduleCheckBox = new();
        private readonly DomainUpDown scheduleTimePicker = new(); // the Windows time picker cannot be coloured
        private readonly Button addTimeButton = new();
        private readonly Button removeTimeButton = new();
        private readonly ListBox scheduleListBox = new();

        private readonly CheckBox warningsCheckBox = new();
        private readonly Label warningsPathLabel = new();
        private readonly Label warningsStatusLabel = new();
        private readonly NumericUpDown loadMinutesBox = new();
        private readonly Button openMessagesButton = new();
        private readonly DataGridView warningsGrid = new();
        private readonly NumericUpDown warningHoursBox = new();
        private readonly NumericUpDown warningMinutesBox = new();
        private readonly TextBox warningTextBox = new();
        private readonly Button addWarningButton = new();
        private readonly Button removeWarningButton = new();
        private readonly Button defaultWarningsButton = new();

        private void BuildRestartPage()
        {
            tabPage6.UseVisualStyleBackColor = false;
            tabPage6.BackColor = Theme.Page;
            tabPage6.Controls.AddRange(new Control[] { statusCard, countdownCard, setTimesCard, warningsCard });

            BuildStatusCard();
            BuildCountdownCard();
            BuildSetTimesCard();
            BuildWarningsCard();
        }

        private void BuildStatusCard()
        {
            statusCard.Controls.Add(timeremaininglabel);
            timeremaininglabel.Location = new Point(130, 14);
            timeremaininglabel.Text = IdleCountdownText;

            settingsLockedLabel.Text = "The server is running: stop it to change these settings or load another profile.";
            settingsLockedLabel.AutoSize = true;
            settingsLockedLabel.ForeColor = Color.Firebrick;
            settingsLockedLabel.Location = new Point(132, 80);
            settingsLockedLabel.Visible = false;
            statusCard.Controls.Add(settingsLockedLabel);
        }

        private void BuildCountdownCard()
        {
            countdownCard.Controls.AddRange(new Control[]
                { checkBoxEnableTimer, label6, label10, label11, numericUpDownHours, numericUpDownMinutes, numericUpDownSeconds, label15 });

            StyleSwitch(checkBoxEnableTimer, "Enabled", 16, 42);
            label6.Location = new Point(16, 78);
            label10.Location = new Point(116, 78);
            label11.Location = new Point(216, 78);
            numericUpDownHours.Location = new Point(16, 102);
            numericUpDownMinutes.Location = new Point(116, 102);
            numericUpDownSeconds.Location = new Point(216, 102);

            label15.Text = "Counts down from the moment you press Start.";
            label15.ForeColor = Color.DimGray;
            label15.Location = new Point(16, 148);
        }

        private void BuildSetTimesCard()
        {
            StyleSwitch(scheduleCheckBox, "Enabled", 16, 42);
            scheduleCheckBox.CheckedChanged += (s, e) => ScheduleChanged();

            // Every five minutes, latest first so that the up arrow counts up. Any other time can be typed.
            for (int minute = 24 * 60 - 5; minute >= 0; minute -= 5)
                scheduleTimePicker.Items.Add($"{minute / 60:00}:{minute % 60:00}");
            scheduleTimePicker.SelectedItem = DateTime.Now.ToString("HH:00");
            scheduleTimePicker.Font = numericUpDownHours.Font;
            scheduleTimePicker.SetBounds(16, 76, 90, 29);

            StyleButton(addTimeButton, "Add time", 116, 76, 110, ButtonKind.Primary);
            addTimeButton.Click += (s, e) => SetScheduleTimes(ScheduleTimes().Append(scheduleTimePicker.Text).ToList());
            StyleButton(removeTimeButton, "Remove selected", 236, 76, 128);
            removeTimeButton.Click += (s, e) => SetScheduleTimes(ScheduleTimes().Except(scheduleListBox.SelectedItems.Cast<string>()).ToList());

            scheduleListBox.SelectionMode = SelectionMode.MultiExtended;
            scheduleListBox.Font = numericUpDownHours.Font;
            scheduleListBox.IntegralHeight = false;
            scheduleListBox.SetBounds(16, 116, 348, 180);

            setTimesHint.Text = "Every day at these times (24-hour clock, this PC's time).";
            setTimesHint.AutoSize = true;
            setTimesHint.ForeColor = Color.DimGray;
            setTimesHint.Location = new Point(16, 306);

            setTimesCard.Controls.AddRange(new Control[]
                { scheduleCheckBox, scheduleTimePicker, addTimeButton, removeTimeButton, scheduleListBox, setTimesHint });
        }

        private void BuildWarningsCard()
        {
            StyleSwitch(warningsCheckBox, "Warn players before a restart", 16, 42);
            warningsCheckBox.CheckedChanged += (s, e) => ToggleWarningFields();

            warningsPathLabel.SetBounds(16, 74, 692, 36);
            warningsPathLabel.ForeColor = Color.DimGray;
            warningsCard.Controls.AddRange(new Control[] { warningsCheckBox, warningsPathLabel });

            BuildWarningList();

            var loadLabel = new Label { Text = "Minutes the server needs to load:", AutoSize = true, Location = new Point(16, 418) };
            loadMinutesBox.SetBounds(230, 415, 60, 23);
            loadMinutesBox.Maximum = 30;
            loadMinutesBox.Value = 1;

            var help = new Label
            {
                Text = "#tmin becomes the minutes left, #name the server's name.\n"
                     + "A warning is skipped when the restart is closer than its time.",
                AutoSize = true,
                ForeColor = Color.DimGray,
                Location = new Point(16, 448)
            };

            StyleButton(openMessagesButton, "Open messages.xml", 16, 492, 160);
            openMessagesButton.Click += (s, e) => OpenMessagesXml();
            warningsStatusLabel.SetBounds(188, 492, 520, 40);

            warningsCard.Controls.AddRange(new Control[] { loadLabel, loadMinutesBox, help, openMessagesButton, warningsStatusLabel });
        }

        // A row per warning: tick box, how long before the restart, and the message
        private void BuildWarningList()
        {
            warningHoursBox.SetBounds(16, 116, 50, 23);
            warningHoursBox.Maximum = 48;
            var hoursLabel = new Label { Text = "hours", AutoSize = true, Location = new Point(68, 119) };
            warningMinutesBox.SetBounds(120, 116, 50, 23);
            warningMinutesBox.Maximum = 59;
            warningMinutesBox.Value = 20;
            var minutesLabel = new Label { Text = "min", AutoSize = true, Location = new Point(172, 119) };

            warningTextBox.SetBounds(210, 116, 394, 23);
            warningTextBox.MaxLength = 160;
            warningTextBox.PlaceholderText = "Message (leave empty for the standard text)";
            StyleButton(addWarningButton, "Add warning", 612, 113, 96, ButtonKind.Primary);
            addWarningButton.Click += (s, e) => AddWarning();

            warningsGrid.SetBounds(16, 150, 692, 218);
            Theme.Grid(warningsGrid);
            warningsGrid.AllowUserToAddRows = false;
            warningsGrid.AllowUserToDeleteRows = false;
            warningsGrid.AllowUserToResizeRows = false;
            warningsGrid.RowHeadersVisible = false;
            warningsGrid.BackgroundColor = Color.White;
            warningsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            warningsGrid.EditMode = DataGridViewEditMode.EditOnEnter;
            warningsGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            warningsGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            warningsGrid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "On", Width = 44, SortMode = DataGridViewColumnSortMode.NotSortable });
            warningsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Before restart", Width = 130, ReadOnly = true, SortMode = DataGridViewColumnSortMode.NotSortable });
            warningsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Message", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MaxInputLength = 160, SortMode = DataGridViewColumnSortMode.NotSortable });
            // A tick counts at once, not only after leaving the cell
            warningsGrid.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (warningsGrid.CurrentCell is DataGridViewCheckBoxCell && warningsGrid.IsCurrentCellDirty)
                    warningsGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };

            StyleButton(removeWarningButton, "Remove selected", 16, 376, 140);
            removeWarningButton.Click += (s, e) => RemoveSelectedWarnings();
            StyleButton(defaultWarningsButton, "Restore standard list", 164, 376, 160);
            defaultWarningsButton.Click += (s, e) => SetWarnings(RestartWarnings.Defaults);

            warningsCard.Controls.AddRange(new Control[] { warningHoursBox, hoursLabel, warningMinutesBox, minutesLabel,
                warningTextBox, addWarningButton, warningsGrid, removeWarningButton, defaultWarningsButton });
            SetWarnings(RestartWarnings.Defaults);
        }

        private void ScaleWarningGrid(float scale)
        {
            warningsGrid.Columns[0].Width = (int)(44 * scale);
            warningsGrid.Columns[1].Width = (int)(130 * scale);
        }

        private static void StyleSwitch(CheckBox box, string text, int x, int y)
        {
            box.Text = text;
            box.AutoSize = true;
            box.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            box.ForeColor = Color.FromArgb(31, 41, 55);
            box.Location = new Point(x, y);
        }

        private static void StyleButton(Button button, string text, int x, int y, int width, ButtonKind kind = ButtonKind.Secondary)
        {
            button.Text = text;
            button.SetBounds(x, y, width, 29);
            Theme.Button(button, kind);
        }

        private void DescribeRestartLayout(FluidLayout fluid)
        {
            fluid.Set(statusCard, new Stretch(GrowWidth: 1));
            fluid.Set(setTimesCard, new Stretch(GrowHeight: 1));
            fluid.Set(scheduleListBox, new Stretch(GrowHeight: 1));
            fluid.Set(setTimesHint, new Stretch(MoveY: 1));
            fluid.Set(warningsCard, new Stretch(GrowWidth: 1, GrowHeight: 1));
            fluid.Set(warningsPathLabel, new Stretch(GrowWidth: 1));
            fluid.Set(warningTextBox, new Stretch(GrowWidth: 1));
            fluid.Set(addWarningButton, new Stretch(MoveX: 1));
            fluid.Set(warningsGrid, new Stretch(GrowWidth: 1, GrowHeight: 1));
            // Everything below the list moves down as it grows
            foreach (Control control in warningsCard.Controls)
                if (control.Top > warningsGrid.Bottom) fluid.Set(control, new Stretch(MoveY: 1));
            fluid.Set(warningsStatusLabel, new Stretch(MoveY: 1, GrowWidth: 1));
        }
    }
}
