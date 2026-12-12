namespace DayZ_Server_Tool
{
    /// <summary>A small window that asks for one line of text.</summary>
    public sealed class InputDialog : Form
    {
        private readonly TextBox messageBox = new();

        public string Value => messageBox.Text.Trim();

        public InputDialog(string title, string heading, string buttonText, bool required)
        {
            Text = title;
            ClientSize = new Size(360, 120);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;

            var nameLabel = new Label { Text = heading, Font = new Font(Font, FontStyle.Bold), AutoSize = true, Location = new Point(12, 12), UseMnemonic = false };
            messageBox.SetBounds(12, 42, 336, 23);
            messageBox.MaxLength = 200;

            var sendButton = new Button { Text = buttonText, Enabled = !required, DialogResult = DialogResult.OK };
            sendButton.SetBounds(192, 82, 75, 26);
            var cancelButton = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
            cancelButton.SetBounds(273, 82, 75, 26);
            messageBox.TextChanged += (s, e) => sendButton.Enabled = !required || Value.Length > 0;

            AcceptButton = sendButton;
            CancelButton = cancelButton;
            Controls.AddRange(new Control[] { nameLabel, messageBox, sendButton, cancelButton });
            ActiveControl = messageBox;
        }
    }
}
