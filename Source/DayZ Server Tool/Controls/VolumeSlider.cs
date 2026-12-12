using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace DayZ_Server_Tool
{
    /// <summary>A flat volume slider from 0 to 10, shown as a percentage. Click, drag, scroll or use the arrow keys.</summary>
    public sealed class VolumeSlider : Control
    {
        private const int Steps = 10;
        // Sizes follow the control's height, so the slider zooms with the window
        private float Scaling => Height / 28f;
        private int Knob => (int)(14 * Scaling);
        private int TextWidth => (int)(42 * Scaling);
        private int _value;

        [DefaultValue(0)]
        public int Value
        {
            get => _value;
            set
            {
                value = Math.Clamp(value, 0, Steps);
                if (value == _value) return;

                _value = value;
                Invalidate();
            }
        }

        public VolumeSlider()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        private int TrackWidth => Width - TextWidth - Knob;

        private void SetFromMouse(int x) => Value = (int)Math.Round((x - Knob / 2.0) * Steps / TrackWidth);

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Left) SetFromMouse(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (e.Button == MouseButtons.Left) SetFromMouse(e.X);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Value += Math.Sign(e.Delta);
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode is Keys.Left or Keys.Down) Value--;
            if (e.KeyCode is Keys.Right or Keys.Up) Value++;
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int middle = Height / 2;
            int start = Knob / 2;
            int position = start + TrackWidth * _value / Steps;

            using (var track = new Pen(Theme.Border, 4 * Scaling) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(track, start, middle, start + TrackWidth, middle);

            if (_value > 0)
            {
                using var filled = new Pen(Color.DodgerBlue, 4 * Scaling) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawLine(filled, start, middle, position, middle);
            }

            var knob = new Rectangle(position - Knob / 2, middle - Knob / 2, Knob, Knob);
            g.FillEllipse(Focused ? Brushes.RoyalBlue : Brushes.DodgerBlue, knob);

            TextRenderer.DrawText(g, $"{_value * 100 / Steps}%", Font, new Rectangle(Width - TextWidth, 0, TextWidth, Height),
                Theme.Text, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }
}
