namespace DayZ_Server_Tool
{
    /// <summary>
    /// How a control uses room beyond the design size of its container.
    /// 0 is not at all, 1 is all of it, 0.5 is half.
    /// </summary>
    public readonly record struct Stretch(float MoveX = 0, float MoveY = 0, float GrowWidth = 0, float GrowHeight = 0);

    /// <summary>
    /// Zooms a form and lets chosen controls grow with the window. Everything is worked out from the sizes
    /// recorded at the start (design units), so zooming in and out never adds up rounding errors.
    /// </summary>
    public sealed class FluidLayout
    {
        private sealed record Original(Rectangle Bounds, Font Font);

        private readonly Control root;
        private readonly Dictionary<Control, Original> originals = new();
        private readonly Dictionary<Control, Stretch> stretches = new();
        private readonly Dictionary<Control, Size> designSizes = new();
        private readonly Dictionary<Control, Rectangle> designBounds = new();
        private readonly HashSet<Control> centered = new();
        private readonly Dictionary<(string, float, FontStyle), Font> fonts = new();
        private float boundsScale = 1;

        public FluidLayout(Control root) => this.root = root;

        public void Set(Control control, Stretch stretch) => stretches[control] = stretch;

        /// <summary>The size the container's content was drawn for.</summary>
        public void SetDesignSize(Control container, Size size) => designSizes[container] = size;

        /// <summary>Replaces the position and size the control had in the designer.</summary>
        public void SetDesignBounds(Control control, Rectangle bounds) => designBounds[control] = bounds;

        /// <summary>Keeps the container's content, as one block, in the middle when there is room to spare.</summary>
        public void Center(Control container) => centered.Add(container);

        /// <summary>Records the controls as they are now. Call once, after all settings and before Apply.</summary>
        public void Capture() => Capture(root);

        // Only these are looked into: standard controls such as NumericUpDown have parts of their own
        private static bool IsContainer(Control control) => control is Form or TabControl or Panel;

        private void Capture(Control control)
        {
            Rectangle bounds = designBounds.TryGetValue(control, out Rectangle set) ? set : control.Bounds;
            originals[control] = new Original(bounds, control.Font);
            if (control != root && control.Dock == DockStyle.None && control is not TabPage)
                control.Anchor = AnchorStyles.Top | AnchorStyles.Left; // positions are handled here

            if (!IsContainer(control)) return;

            foreach (Control child in control.Controls) Capture(child);
        }

        /// <param name="bounds">Factor for positions and sizes (screen DPI times zoom).</param>
        /// <param name="text">Factor for fonts (zoom only: point sizes already follow the DPI).</param>
        public void Apply(float bounds, float text)
        {
            boundsScale = bounds;
            ApplyFonts(text);
            Arrange();
        }

        private void ApplyFonts(float scale)
        {
            // Parents come before their children, in the order they were recorded
            foreach (var (control, original) in originals)
            {
                Font font = original.Font;
                var key = (font.FontFamily.Name, font.SizeInPoints * scale, font.Style);
                if (!fonts.TryGetValue(key, out Font? scaled))
                    fonts[key] = scaled = new Font(font.FontFamily, key.Item2, font.Style);
                control.Font = scaled;
            }
        }

        /// <summary>Places everything again, for example after the window changed size.</summary>
        public void Arrange() => Arrange(root);

        private void Arrange(Control container)
        {
            if (!originals.TryGetValue(container, out Original? original)) return;

            if (container is TabControl tabs)
            {
                foreach (TabPage page in tabs.TabPages) Arrange(page);
                return;
            }

            Size design = designSizes.TryGetValue(container, out Size size) ? size : original.Bounds.Size;
            Size actual = container is TabPage { Parent: TabControl owner } ? owner.DisplayRectangle.Size : container.ClientSize;
            float extraWidth = actual.Width / boundsScale - design.Width;
            float extraHeight = actual.Height / boundsScale - design.Height;

            var children = container.Controls.Cast<Control>()
                .Where(child => originals.ContainsKey(child) && child.Dock == DockStyle.None && child is not TabPage)
                .ToList();

            float offset = 0;
            if (centered.Contains(container) && children.Count > 0)
            {
                int left = children.Min(child => originals[child].Bounds.Left);
                int right = children.Max(child => originals[child].Bounds.Right);
                offset = Math.Max(0, (actual.Width / boundsScale - (right - left)) / 2 - left);
            }

            // Scrolling is switched off while placing: a scrollbar left over from a smaller size would
            // otherwise take room from the controls it is no longer needed for, and so never go away
            var scrollPage = container as TabPage;
            bool scrolls = scrollPage?.AutoScroll == true;
            if (scrolls) scrollPage!.AutoScroll = false;

            container.SuspendLayout();
            foreach (Control child in children)
            {
                Rectangle from = originals[child].Bounds;
                stretches.TryGetValue(child, out Stretch stretch);

                // Tab controls follow the window down as well (their pages scroll). Other controls never get smaller.
                float width = child is TabControl ? extraWidth : Math.Max(0, extraWidth);
                float height = child is TabControl ? extraHeight : Math.Max(0, extraHeight);

                child.Bounds = new Rectangle(
                    Scale(from.X + offset + stretch.MoveX * width),
                    Scale(from.Y + stretch.MoveY * height),
                    Scale(Math.Max(100, from.Width + stretch.GrowWidth * width), from.Width, stretch.GrowWidth),
                    Scale(Math.Max(100, from.Height + stretch.GrowHeight * height), from.Height, stretch.GrowHeight));
            }
            container.ResumeLayout();
            if (scrolls) scrollPage!.AutoScroll = true;

            foreach (Control child in children.Where(IsContainer)) Arrange(child);
            foreach (TabPage page in container.Controls.OfType<TabPage>()) Arrange(page);
        }

        private int Scale(float value) => (int)Math.Round(value * boundsScale);

        private int Scale(float stretched, int fixedSize, float grow) => Scale(grow > 0 ? stretched : fixedSize);
    }
}
