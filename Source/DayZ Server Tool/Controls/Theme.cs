using System.Runtime.CompilerServices;

namespace DayZ_Server_Tool
{
    public enum ButtonKind { Secondary, Primary, Success, Danger }

    /// <summary>The colours and fonts shared by all pages, in a light and a dark (soft grey) version.</summary>
    public static class Theme
    {
        public static bool Dark { get; set; }

        private static Color Rgb(int r, int g, int b) => Color.FromArgb(r, g, b);
        private static Color Pick(Color light, Color dark) => Dark ? dark : light;

        // Backgrounds, from the window behind everything up to the boxes that are typed in
        public static Color Window => Pick(Rgb(209, 213, 219), Rgb(37, 37, 38));
        public static Color Page => Pick(Rgb(243, 244, 246), Rgb(45, 45, 48));
        public static Color Surface => Pick(Color.White, Rgb(53, 53, 57));
        public static Color Input => Pick(Color.White, Rgb(64, 64, 68));
        public static Color Border => Pick(Color.Gainsboro, Rgb(86, 86, 92));
        public static Color Highlight => Pick(Rgb(239, 246, 255), Rgb(62, 62, 68));
        public static Color Selection => Pick(Rgb(191, 219, 254), Rgb(38, 79, 120));
        public static Color Accent => Pick(Rgb(37, 99, 235), Rgb(0, 122, 204));

        public static Color Text => Pick(Rgb(31, 41, 55), Rgb(214, 214, 214));
        public static Color Muted => Pick(Rgb(107, 114, 128), Rgb(165, 165, 172));
        public static Color Heading => Pick(Rgb(30, 64, 175), Rgb(117, 190, 255));
        public static Color Warning => Pick(Rgb(185, 28, 28), Rgb(244, 135, 113));
        public static Color Good => Pick(Rgb(22, 163, 74), Rgb(137, 209, 133));

        public static Font Body => new("Segoe UI", 9.75F);
        public static Font Strong => new("Segoe UI", 10.5F, FontStyle.Bold);

        /// <summary>The same kind of text colour in the current theme. Colours that mean nothing here are kept.</summary>
        public static Color Translate(Color colour)
        {
            bool dark = Dark;
            var roles = new (Func<Color> Now, Color[] Also)[]
            {
                (() => Text, new[] { Color.Black, SystemColors.ControlText }),
                (() => Muted, new[] { Color.Gray, Color.DimGray }),
                (() => Heading, new[] { Color.FromArgb(0, 0, 192) }),
                (() => Warning, new[] { Color.Red, Color.Firebrick }),
                (() => Good, new[] { Color.Green, Color.SeaGreen }),
            };

            int value = colour.ToArgb();
            foreach (var (now, also) in roles)
            {
                Dark = false;
                Color light = now();
                Dark = true;
                Color night = now();
                Dark = dark;
                if (value == light.ToArgb() || value == night.ToArgb() || also.Any(other => other.ToArgb() == value))
                    return now();
            }
            return colour;
        }

        private static readonly ConditionalWeakTable<Button, object> kinds = new();

        public static void Button(Button button, ButtonKind kind)
        {
            kinds.AddOrUpdate(button, kind);
            button.FlatStyle = FlatStyle.Flat;
            button.UseVisualStyleBackColor = false;
            button.Cursor = Cursors.Hand;
            button.FlatAppearance.BorderSize = 1;
            button.EnabledChanged += (s, e) => Colour(button);
            Colour(button);
        }

        /// <summary>Flat buttons with their own colours do not grey themselves out, so it is done here.</summary>
        public static void Colour(Button button)
        {
            if (!kinds.TryGetValue(button, out object? kind)) return;

            var (back, fore, border) = (ButtonKind)kind switch
            {
                ButtonKind.Primary => (Accent, Color.White, Accent),
                ButtonKind.Success => (Pick(Rgb(22, 163, 74), Rgb(45, 134, 74)), Color.White, Pick(Rgb(22, 163, 74), Rgb(45, 134, 74))),
                ButtonKind.Danger => (Pick(Rgb(220, 38, 38), Rgb(190, 64, 64)), Color.White, Pick(Rgb(220, 38, 38), Rgb(190, 64, 64))),
                _ => (Highlight, Pick(Rgb(30, 64, 175), Rgb(214, 214, 214)), Pick(Rgb(147, 197, 253), Rgb(104, 104, 112))),
            };

            button.BackColor = button.Enabled ? back : Pick(Rgb(229, 231, 235), Rgb(58, 58, 62));
            button.ForeColor = button.Enabled ? fore : Pick(Muted, Rgb(130, 130, 136));
            button.FlatAppearance.BorderColor = button.Enabled ? border : Border;
        }

        public static void Grid(DataGridView grid)
        {
            grid.BackgroundColor = Surface;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.GridColor = Pick(Rgb(229, 231, 235), Rgb(75, 75, 80));
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Highlight;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Heading;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Highlight;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Heading;
            grid.DefaultCellStyle.BackColor = Input;
            grid.DefaultCellStyle.ForeColor = Text;
            grid.DefaultCellStyle.SelectionBackColor = Selection;
            grid.DefaultCellStyle.SelectionForeColor = Text;
            foreach (DataGridViewColumn column in grid.Columns)
            {
                if (!column.DefaultCellStyle.ForeColor.IsEmpty)
                    column.DefaultCellStyle.ForeColor = Translate(column.DefaultCellStyle.ForeColor);
            }
        }
    }
}
