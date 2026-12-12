using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace DayZ_Server_Tool
{
    /// <summary>
    /// Puts the current theme on a window and everything in it. .NET 8 has no dark mode of its own, so the parts
    /// Windows draws (title bar, tabs, list headings, menus, scroll bars) are each dealt with here.
    /// </summary>
    public static class ThemePainter
    {
        // What a control looked like before it was first painted, to go back to in the light theme
        private sealed record Original(Color Back, BorderStyle? Border, FlatStyle? Flat, bool GridLines);

        private static readonly ConditionalWeakTable<Control, Original> originals = new();
        private static readonly ConditionalWeakTable<Control, object> hooked = new();

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr window, string? app, string? ids);

        public static void Apply(Control root)
        {
            Remember(root); // all of them first: many controls take their colour from the one around them
            Paint(root);
        }

        private static bool HasParts(Control control) => control is not (UpDownBase or ComboBox or DateTimePicker or DataGridView);

        private static void Remember(Control control)
        {
            if (!originals.TryGetValue(control, out _))
            {
                originals.Add(control, new Original(control.BackColor,
                    control switch
                    {
                        TextBox box => box.BorderStyle,
                        ListBox list => list.BorderStyle,
                        ListView view => view.BorderStyle,
                        UpDownBase number => number.BorderStyle,
                        _ => null
                    },
                    (control as ComboBox)?.FlatStyle,
                    (control as ListView)?.GridLines ?? false));
            }
            if (!HasParts(control)) return;

            foreach (Control child in control.Controls) Remember(child);
        }

        private static void Paint(Control control)
        {
            originals.TryGetValue(control, out Original? original);
            Color Back(Color dark) => Theme.Dark ? dark : original!.Back;
            BorderStyle Edge() => Theme.Dark ? BorderStyle.FixedSingle : original!.Border!.Value;

            control.ForeColor = control is Button ? control.ForeColor : Theme.Translate(control.ForeColor);

            switch (control)
            {
                case Form form:
                    form.BackColor = Back(form.Owner == null && form.MainMenuStrip != null ? Theme.Window : Theme.Page);
                    Native(form, window =>
                    {
                        int dark = Theme.Dark ? 1 : 0;
                        DwmSetWindowAttribute(window, 20, ref dark, sizeof(int)); // the title bar
                        // Its colour too, or Windows may paint it in its accent colour (-1: leave it to Windows)
                        Color bar = Theme.Window;
                        int colour = Theme.Dark ? bar.R | bar.G << 8 | bar.B << 16 : -1;
                        DwmSetWindowAttribute(window, 35, ref colour, sizeof(int));
                    });
                    break;
                case Button button:
                    Theme.Colour(button);
                    break;
                case TabControl tabs:
                    PaintTabs(tabs);
                    break;
                case TabPage page:
                    page.BackColor = Back(page.Parent?.Name == "tabControl2" ? Theme.Surface : Theme.Page);
                    ScrollBars(page);
                    break;
                case Card card:
                    card.BackColor = Back(Theme.Surface);
                    break;
                case MenuStrip menu:
                    menu.BackColor = Back(Theme.Window);
                    break;
                case TextBox box:
                    box.BackColor = Back(box.Multiline && box.ReadOnly ? Color.FromArgb(30, 30, 30) : Theme.Input);
                    box.BorderStyle = Edge();
                    if (box.Multiline) ScrollBars(box);
                    break;
                case UpDownBase number:
                    number.BackColor = Back(Theme.Input);
                    number.BorderStyle = Edge();
                    break;
                case ListBox list: // ticked lists too
                    list.BackColor = Back(Theme.Input);
                    list.BorderStyle = Edge();
                    ScrollBars(list);
                    break;
                case ListView view:
                    PaintList(view, original!);
                    view.BackColor = Back(Theme.Input);
                    view.BorderStyle = Edge();
                    break;
                case ComboBox combo:
                    combo.FlatStyle = Theme.Dark ? FlatStyle.Flat : original!.Flat!.Value;
                    combo.BackColor = Back(Theme.Input);
                    Native(combo, window => SetWindowTheme(window, Theme.Dark ? "DarkMode_CFD" : null, null));
                    break;
                case ProgressBar progress:
                    progress.BackColor = Back(Theme.Input);
                    progress.ForeColor = Theme.Accent;
                    // Only the old style of bar takes colours
                    Native(progress, window => SetWindowTheme(window, Theme.Dark ? "" : null, Theme.Dark ? "" : null));
                    break;
                case DataGridView grid:
                    Theme.Grid(grid);
                    if (!hooked.TryGetValue(grid, out _))
                    {
                        hooked.Add(grid, grid);
                        grid.CellPainting += DrawDropDownCell;
                    }
                    foreach (Control bar in grid.Controls) ScrollBars(bar);
                    break;
                case Label or CheckBox:
                    control.BackColor = Back(Color.Transparent);
                    break;
                case Panel or UserControl:
                    control.BackColor = Back(Theme.Page);
                    break;
            }

            if (HasParts(control))
                foreach (Control child in control.Controls) Paint(child);
            control.Invalidate();
        }

        // The arrow of a drop-down cell is white whatever the colours, so dark cells are drawn here
        private static void DrawDropDownCell(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            var grid = (DataGridView)sender!;
            if (!Theme.Dark || e.RowIndex < 0 || e.ColumnIndex < 0 || grid[e.ColumnIndex, e.RowIndex] is not DataGridViewComboBoxCell) return;

            e.PaintBackground(e.ClipBounds, true);
            Rectangle area = e.CellBounds;
            int arrow = area.Height;
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(e.Graphics!, e.FormattedValue?.ToString(), e.CellStyle!.Font,
                new Rectangle(area.X + 2, area.Y, area.Width - arrow - 2, area.Height), Theme.Text, flags | TextFormatFlags.Left);
            TextRenderer.DrawText(e.Graphics!, "\u25BE", e.CellStyle.Font,
                new Rectangle(area.Right - arrow, area.Y, arrow, area.Height), Theme.Muted, flags | TextFormatFlags.HorizontalCenter);
            e.Handled = true;
        }

        // Some things can only be done once Windows has made the control, which may be later
        private static void Native(Control control, Action<IntPtr> action)
        {
            if (control.IsHandleCreated) action(control.Handle);
            if (hooked.TryGetValue(control, out _)) return;

            hooked.Add(control, action);
            control.HandleCreated += (s, e) => action(control.Handle);
        }

        private static void ScrollBars(Control control) =>
            Native(control, window => SetWindowTheme(window, Theme.Dark ? "DarkMode_Explorer" : null, null));

        // ---- tabs: drawn completely by the tool while dark ----

        private static readonly System.Reflection.MethodInfo SetStyle = typeof(Control).GetMethod("SetStyle",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;

        private static void PaintTabs(TabControl tabs)
        {
            if (!hooked.TryGetValue(tabs, out _))
            {
                hooked.Add(tabs, tabs);
                tabs.Paint += DrawTabs;
                tabs.SelectedIndexChanged += (s, e) => tabs.Invalidate();
            }
            SetStyle.Invoke(tabs, new object[]
                { ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, Theme.Dark });
        }

        private static void DrawTabs(object? sender, PaintEventArgs e)
        {
            var tabs = (TabControl)sender!;
            if (!Theme.Dark) return;

            e.Graphics.Clear(Theme.Window);
            for (int i = 0; i < tabs.TabCount; i++)
            {
                Rectangle area = tabs.GetTabRect(i);
                bool selected = i == tabs.SelectedIndex;
                using (var back = new SolidBrush(selected ? Theme.Page : Theme.Window))
                    e.Graphics.FillRectangle(back, area);
                if (selected)
                {
                    using var line = new SolidBrush(Theme.Accent);
                    e.Graphics.FillRectangle(line, area.X, area.Y, area.Width, 2);
                }
                TextRenderer.DrawText(e.Graphics, tabs.TabPages[i].Text, tabs.Font, area, selected ? Color.White : Theme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        // ---- lists: the column headings are drawn by the tool while dark ----

        private static void PaintList(ListView view, Original original)
        {
            if (!hooked.TryGetValue(view, out _))
            {
                hooked.Add(view, view);
                view.DrawItem += (s, e) => e.DrawDefault = true;
                view.DrawSubItem += (s, e) => e.DrawDefault = true;
                view.DrawColumnHeader += DrawHeading;
                view.HandleCreated += (s, e) => { ScrollTheme(view); new HeadingRest(view); };
                if (view.IsHandleCreated) new HeadingRest(view);
            }
            view.OwnerDraw = Theme.Dark;
            view.GridLines = !Theme.Dark && original.GridLines; // the grid lines are always light
            if (view.IsHandleCreated) ScrollTheme(view);
        }

        private static void ScrollTheme(ListView view) =>
            SetWindowTheme(view.Handle, Theme.Dark ? "DarkMode_Explorer" : null, null);

        private static void DrawHeading(object? sender, DrawListViewColumnHeaderEventArgs e)
        {
            var view = (ListView)sender!;
            Rectangle area = e.Bounds;

            using (var back = new SolidBrush(Theme.Highlight)) e.Graphics.FillRectangle(back, area);
            using (var line = new Pen(Theme.Border)) e.Graphics.DrawLine(line, e.Bounds.Right - 1, area.Top, e.Bounds.Right - 1, area.Bottom);
            TextRenderer.DrawText(e.Graphics, e.Header!.Text, view.Font, Rectangle.Inflate(e.Bounds, -4, 0), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Paints the empty part of a list's heading row, which Windows leaves white.</summary>
    internal sealed class HeadingRest : NativeWindow
    {
        private const int GetHeading = 0x101F, GetItemCount = 0x1200, GetItemRect = 0x1207, Paint = 0x000F;

        [StructLayout(LayoutKind.Sequential)]
        private struct Area { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr first, IntPtr second);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr first, ref Area second);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr window, out Area area);

        public HeadingRest(ListView view)
        {
            IntPtr heading = SendMessage(view.Handle, GetHeading, IntPtr.Zero, IntPtr.Zero);
            if (heading == IntPtr.Zero) return;

            AssignHandle(heading);
            view.HandleDestroyed += (s, e) => ReleaseHandle();
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != Paint || !Theme.Dark) return;

            int count = (int)SendMessage(Handle, GetItemCount, IntPtr.Zero, IntPtr.Zero);
            var last = new Area();
            if (count > 0) SendMessage(Handle, GetItemRect, count - 1, ref last);
            GetClientRect(Handle, out Area all);
            if (last.Right >= all.Right) return;

            using Graphics g = Graphics.FromHwnd(Handle);
            using var back = new SolidBrush(Theme.Highlight);
            g.FillRectangle(back, last.Right, all.Top, all.Right - last.Right, all.Bottom - all.Top);
        }
    }

    /// <summary>Menus and right-click menus in the dark theme.</summary>
    public sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new Colours()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Text : Theme.Muted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Theme.Text;
            base.OnRenderArrow(e);
        }

        private sealed class Colours : ProfessionalColorTable
        {
            public override Color MenuStripGradientBegin => Theme.Window;
            public override Color MenuStripGradientEnd => Theme.Window;
            public override Color ToolStripDropDownBackground => Theme.Page;
            public override Color ImageMarginGradientBegin => Theme.Page;
            public override Color ImageMarginGradientMiddle => Theme.Page;
            public override Color ImageMarginGradientEnd => Theme.Page;
            public override Color MenuBorder => Theme.Border;
            public override Color MenuItemBorder => Theme.Selection;
            public override Color MenuItemSelected => Theme.Selection;
            public override Color MenuItemSelectedGradientBegin => Theme.Highlight;
            public override Color MenuItemSelectedGradientEnd => Theme.Highlight;
            public override Color MenuItemPressedGradientBegin => Theme.Page;
            public override Color MenuItemPressedGradientMiddle => Theme.Page;
            public override Color MenuItemPressedGradientEnd => Theme.Page;
            public override Color CheckBackground => Theme.Selection;
            public override Color CheckSelectedBackground => Theme.Selection;
            public override Color CheckPressedBackground => Theme.Selection;
            public override Color SeparatorDark => Theme.Border;
            public override Color SeparatorLight => Theme.Page;
        }
    }
}
