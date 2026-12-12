namespace DayZ_Server_Tool
{
    /// <summary>A white box with a heading that groups related settings.</summary>
    public sealed class Card : Panel
    {
        public Card(string title, int x, int y, int width, int height)
        {
            BackColor = Color.White;
            BorderStyle = BorderStyle.FixedSingle;
            SetBounds(x, y, width, height);

            Controls.Add(new Label
            {
                Text = title,
                AutoSize = true,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 64, 175),
                Location = new Point(14, 8)
            });
        }
    }
}
