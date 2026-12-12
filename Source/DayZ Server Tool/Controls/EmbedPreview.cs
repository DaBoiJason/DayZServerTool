using System.Drawing.Drawing2D;

namespace DayZ_Server_Tool
{
    /// <summary>A drawing of a Discord message that shows where each webhook setting ends up.</summary>
    public sealed class EmbedPreview : Control
    {
        private static readonly Size Drawing = new(566, 366);

        public EmbedPreview()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(49, 51, 56));
            // Drawn at one size and zoomed to whatever the control is
            float scale = Math.Min((float)Width / Drawing.Width, (float)Height / Drawing.Height);
            g.ScaleTransform(scale, scale);

            var white = Color.FromArgb(242, 243, 245);
            var grey = Color.FromArgb(181, 186, 193);
            var link = Color.FromArgb(0, 168, 252);
            var picture = Color.FromArgb(78, 80, 88);

            void Write(string text, float x, float y, Color colour, float size = 13, bool bold = false)
            {
                using var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
                using var brush = new SolidBrush(colour);
                g.DrawString(text, font, brush, x, y);
            }
            void Block(Color colour, float x, float y, float width, float height, bool round = false)
            {
                using var brush = new SolidBrush(colour);
                if (round) g.FillEllipse(brush, x, y, width, height);
                else g.FillRectangle(brush, x, y, width, height);
            }

            Block(picture, 14, 14, 40, 40, round: true);
            Write("1", 28, 24, white, 14, true);
            Write("Bot name", 64, 12, white, 15, true);
            Write("Text above the box", 64, 34, grey);

            Block(Color.FromArgb(43, 45, 49), 64, 60, 486, 294);
            Block(Color.FromArgb(35, 165, 90), 64, 60, 5, 294); // the side line

            Block(picture, 82, 72, 24, 24, round: true);
            Write("2", 89, 75, white, 12, true);
            Write("Server name", 112, 75, white, 13, true);
            Write("Title", 82, 102, link, 16, true);
            Write("The DayZ server is starting.", 82, 126, grey);

            Write("Status", 82, 150, white, 13, true);
            Write("Server Is Starting", 82, 168, grey);
            Write("Server Time", 240, 150, white, 13, true);
            Write("18:00:00", 240, 168, grey);
            Write("Bottom heading", 82, 192, white, 13, true);
            Write("Bottom link text", 82, 210, link);

            Block(picture, 462, 74, 72, 72);
            Write("4", 492, 100, white, 16, true);
            Block(picture, 82, 236, 452, 88);
            Write("3   Large picture", 250, 270, white, 15, true);
            Write("Powered By | DzST | DayZ Server Tool by DaBoiJason", 82, 331, grey, 11);
        }
    }
}
