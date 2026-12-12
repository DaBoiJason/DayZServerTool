namespace DayZ_Server_Tool
{
    /// <summary>Asks for the reason and length of a ban.</summary>
    public sealed class BanDialog : Form
    {
        private readonly TextBox reasonBox = new();
        private readonly NumericUpDown durationBox = new();
        private readonly ComboBox unitBox = new();
        private readonly CheckBox permanentBox = new();

        public string Reason => reasonBox.Text.Trim();

        /// <summary>Length of the ban in minutes. BattlEye uses 0 for permanent.</summary>
        public int Minutes => permanentBox.Checked
            ? 0
            : (int)durationBox.Value * (unitBox.SelectedIndex switch { 0 => 1, 1 => 60, _ => 1440 });

        public string DurationText => permanentBox.Checked ? "permanently" : $"for {durationBox.Value} {(durationBox.Value == 1 ? unitBox.Text.TrimEnd('s') : unitBox.Text).ToLower()}";

        public BanDialog(string name, string guid, bool permanent)
        {
            Text = "Ban player";
            ClientSize = new Size(340, 200);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;

            var nameLabel = new Label { Text = name, Font = new Font(Font, FontStyle.Bold), AutoSize = true, Location = new Point(12, 10), UseMnemonic = false };
            var guidLabel = new Label { Text = guid, AutoSize = true, Location = new Point(12, 32), ForeColor = Color.Gray };

            var reasonLabel = new Label { Text = "Reason:", AutoSize = true, Location = new Point(12, 66) };
            reasonBox.SetBounds(90, 63, 238, 23);
            reasonBox.MaxLength = 100;

            var durationLabel = new Label { Text = "Duration:", AutoSize = true, Location = new Point(12, 100) };
            durationBox.SetBounds(90, 97, 70, 23);
            durationBox.Minimum = 1;
            durationBox.Maximum = 10000;
            unitBox.SetBounds(168, 97, 100, 23);
            unitBox.DropDownStyle = ComboBoxStyle.DropDownList;
            unitBox.Items.AddRange(new object[] { "Minutes", "Hours", "Days" });
            unitBox.SelectedIndex = 2;

            permanentBox.Text = "Permanent";
            permanentBox.AutoSize = true;
            permanentBox.Location = new Point(90, 128);
            permanentBox.CheckedChanged += (s, e) => durationBox.Enabled = unitBox.Enabled = !permanentBox.Checked;
            permanentBox.Checked = permanent;

            var banButton = new Button { Text = "Ban", DialogResult = DialogResult.OK };
            banButton.SetBounds(172, 162, 75, 26);
            var cancelButton = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
            cancelButton.SetBounds(253, 162, 75, 26);

            AcceptButton = banButton;
            CancelButton = cancelButton;
            Controls.AddRange(new Control[] { nameLabel, guidLabel, reasonLabel, reasonBox, durationLabel, durationBox, unitBox, permanentBox, banButton, cancelButton });
            ActiveControl = reasonBox;
        }
    }
}
