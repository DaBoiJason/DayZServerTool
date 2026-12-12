using Newtonsoft.Json;

namespace DayZ_Server_Tool
{
    // Window size and zoom: the window can be resized, and everything can be enlarged for high resolution screens
    public partial class Form1
    {
        private sealed class WindowSettings
        {
            public int Zoom { get; set; }   // percent, 0 = chosen from the screen size
            public int Width { get; set; }  // window content at 100% DPI, 0 = not saved yet
            public int Height { get; set; }
            public bool Maximized { get; set; }
            public bool Dark { get; set; }
        }

        private static readonly int[] ZoomChoices = { 100, 125, 150, 175, 200, 250 };
        private static readonly Size DesignSize = new(1180, 760);

        private static readonly string WindowSettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DayZServerTool", "window.json");

        private readonly ToolStripMenuItem viewMenu = new("View");
        private readonly Dictionary<ListView, (int ListWidth, int[] Columns)> listColumns = new();
        private WindowSettings window = new();
        private FluidLayout? layout;
        private float zoom = 1;

        private float DpiFactor => DeviceDpi / 96f;
        private float BoundsScale => DpiFactor * zoom;

        private void InitializeScaling()
        {
            window = LoadWindowSettings();
            layout = new FluidLayout(this);
            DescribeLayout(layout);
            layout.Capture();

            foreach (ListView list in new[] { onlinePlayerListView, offlinePlayerListView })
                listColumns[list] = (list.Width, list.Columns.Cast<ColumnHeader>().Select(column => column.Width).ToArray());

            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            SizeGripStyle = SizeGripStyle.Auto;
            MinimumSize = new Size((int)(700 * DpiFactor), (int)(500 * DpiFactor));
            StartPosition = FormStartPosition.CenterScreen;

            InitializeViewMenu();
            ApplyZoom(window.Zoom, window.Width > 0 ? new Size(window.Width, window.Height) : null);
            if (window.Maximized) WindowState = FormWindowState.Maximized;

            Resize += (s, e) => ArrangeWindow();
            Shown += (s, e) => ArrangeWindow();
            FormClosed += (s, e) => SaveWindowSettings();
        }

        // What grows when the window is larger than the design. Everything not listed keeps its place.
        private void DescribeLayout(FluidLayout fluid)
        {
            fluid.SetDesignSize(this, DesignSize);
            fluid.SetDesignBounds(tabControl1, new Rectangle(12, 31, 1156, 717));
            fluid.SetDesignBounds(tabControl3, new Rectangle(2, 2, 1144, 680));
            fluid.Set(tabControl1, new Stretch(GrowWidth: 1, GrowHeight: 1));
            fluid.Set(tabControl3, new Stretch(GrowWidth: 1, GrowHeight: 1));

            foreach (TabPage page in tabControl1.TabPages)
            {
                fluid.SetDesignSize(page, new Size(1148, 684));
                page.AutoScroll = true;
            }
            foreach (TabPage page in tabControl3.TabPages)
            {
                fluid.SetDesignSize(page, new Size(1136, 650));
                page.AutoScroll = true;
            }

            foreach (var (control, stretch) in pageStretches) fluid.Set(control, stretch);
            foreach (TabPage page in tabControl2.TabPages) fluid.SetDesignSize(page, new Size(1074, 410));

            DescribeRestartLayout(fluid);
        }

        private void InitializeViewMenu()
        {
            var automatic = new ToolStripMenuItem("Automatic size (Ctrl+0)") { Tag = 0 };
            viewMenu.DropDownItems.Add(automatic);
            foreach (int percent in ZoomChoices)
                viewMenu.DropDownItems.Add(new ToolStripMenuItem($"{percent}%") { Tag = percent });
            foreach (ToolStripMenuItem item in viewMenu.DropDownItems)
                item.Click += (s, e) => ChangeZoom((int)item.Tag!);

            menuStrip1.Items.Add(viewMenu);
        }

        // Ctrl with + or - steps through the sizes, Ctrl+0 goes back to automatic
        private bool HandleZoomKey(Keys keyData)
        {
            int current = (int)Math.Round(zoom * 100);
            switch (keyData)
            {
                case Keys.Control | Keys.Oemplus:
                case Keys.Control | Keys.Add:
                    ChangeZoom(ZoomChoices.FirstOrDefault(percent => percent > current, ZoomChoices[^1]));
                    return true;
                case Keys.Control | Keys.OemMinus:
                case Keys.Control | Keys.Subtract:
                    ChangeZoom(ZoomChoices.LastOrDefault(percent => percent < current, ZoomChoices[0]));
                    return true;
                case Keys.Control | Keys.D0:
                case Keys.Control | Keys.NumPad0:
                    ChangeZoom(0);
                    return true;
                default:
                    return false;
            }
        }

        private void ChangeZoom(int percent)
        {
            window.Zoom = percent;
            ApplyZoom(percent, windowSize: null);
        }

        // 1080p gives 100%, 1440p 125%, 4K 200% (less if Windows already scales the display)
        private int AutomaticZoom()
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            float fits = Math.Min(area.Width / DpiFactor / 1920, area.Height / DpiFactor / 1040);
            return Math.Clamp((int)(fits * 4) * 25, 100, 250);
        }

        private void ApplyZoom(int percent, Size? windowSize)
        {
            zoom = (percent > 0 ? percent : AutomaticZoom()) / 100f;
            foreach (ToolStripMenuItem item in viewMenu.DropDownItems)
                item.Checked = (int)item.Tag! == percent;

            Rectangle area = Screen.FromControl(this).WorkingArea;
            if (WindowState == FormWindowState.Normal)
            {
                Size frame = Size - ClientSize;
                Size wanted = windowSize is { } saved
                    ? new Size((int)(saved.Width * DpiFactor), (int)(saved.Height * DpiFactor))
                    : new Size((int)(DesignSize.Width * BoundsScale), (int)(DesignSize.Height * BoundsScale));
                ClientSize = new Size(Math.Min(wanted.Width, area.Width - frame.Width), Math.Min(wanted.Height, area.Height - frame.Height));

                if (Visible)
                    Location = new Point(Math.Max(area.Left, Math.Min(Left, area.Right - Width)), Math.Max(area.Top, Math.Min(Top, area.Bottom - Height)));
            }

            SuspendLayout();
            foreach (TabControl tabs in new[] { tabControl1, tabControl2, tabControl3 })
                tabs.Padding = new Point((int)(12 * BoundsScale), (int)(5 * BoundsScale)); // roomier tab headers
            layout!.Apply(BoundsScale, zoom);
            onlinePlayerContextMenu.Font = menuStrip1.Font;
            configEditor.ApplyScale(BoundsScale);
            ScaleWarningGrid(BoundsScale);
            ResumeLayout(true);
            ArrangeWindow(); // once more, now that the menu and tab headers have their new height
        }

        private void ArrangeWindow()
        {
            if (layout == null || WindowState == FormWindowState.Minimized) return;

            layout.Arrange();
            foreach (var (list, original) in listColumns)
                for (int i = 0; i < original.Columns.Length; i++)
                    list.Columns[i].Width = original.Columns[i] * list.Width / original.ListWidth;
        }

        private static WindowSettings LoadWindowSettings()
        {
            try
            {
                return JsonConvert.DeserializeObject<WindowSettings>(File.ReadAllText(WindowSettingsPath)) ?? new WindowSettings();
            }
            catch (Exception)
            {
                return new WindowSettings(); // first start, or a damaged file
            }
        }

        private void SaveWindowSettings()
        {
            Rectangle normal = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            Size frame = Size - ClientSize;
            window.Maximized = WindowState == FormWindowState.Maximized;
            window.Width = (int)((normal.Width - frame.Width) / DpiFactor);
            window.Height = (int)((normal.Height - frame.Height) / DpiFactor);

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(WindowSettingsPath)!);
                File.WriteAllText(WindowSettingsPath, JsonConvert.SerializeObject(window));
            }
            catch (Exception)
            {
                // Not being able to remember the window size is no reason to bother the user
            }
        }

        // Called while the form is still being built as well, before the layout exists
        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabControl1.SelectedTab == tabPage11) tabControl3_SelectedIndexChanged(sender, e);
            ArrangeWindow();
        }

        private void tabControl3_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabControl1.SelectedTab == tabPage11 && tabControl3.SelectedTab == tabPage13) PopulateRconConfigFileComboBox();
            ArrangeWindow();
        }
    }
}
