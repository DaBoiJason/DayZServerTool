namespace DayZ_Server_Tool
{
    // Mods tab: which mods the server starts with and in what order. The start list (the text box) holds it:
    // ticking adds to its end, unticking removes, and the "Load order" list next to it moves mods up and down.
    // A running server cannot take on other mods, so all of this is locked until it is stopped.
    public partial class Form1
    {
        private sealed record ModColumn(CheckedListBox Installed, TextBox StartList, ListBox Order);

        private readonly List<ModColumn> modColumns = new();
        private bool showingMods;

        private void InitializeModColumn(ModColumn column)
        {
            modColumns.Add(column);
            var (installed, startList, order) = column;

            startList.TextChanged += (s, e) => ShowMods(column);
            installed.ItemCheck += (s, e) =>
            {
                if (showingMods) return;

                string mod = installed.Items[e.Index].ToString()!;
                List<string> mods = StartMods(column);
                mods.RemoveAll(other => other.Equals(mod, StringComparison.OrdinalIgnoreCase));
                if (e.NewValue == CheckState.Checked) mods.Add(mod);

                showingMods = true; // the tick itself is still being changed
                startList.Text = string.Join(";", mods);
                showingMods = false;
                ShowOrder(column, null);
            };

            // Numbers in front, so the order can be read at a glance
            order.FormattingEnabled = true;
            order.Format += (s, e) => e.Value = $"{order.Items.IndexOf(e.ListItem!) + 1}.  {e.ListItem}";

            // Drag a mod to another place
            order.AllowDrop = true;
            Point grabbed = Point.Empty;
            order.MouseDown += (s, e) => grabbed = e.Location;
            order.MouseMove += (s, e) =>
            {
                if (e.Button != MouseButtons.Left || order.SelectedItem == null) return;
                if (Math.Abs(e.X - grabbed.X) < SystemInformation.DragSize.Width
                    && Math.Abs(e.Y - grabbed.Y) < SystemInformation.DragSize.Height) return;

                order.DoDragDrop(order.SelectedItem, DragDropEffects.Move);
            };
            order.DragOver += (s, e) => e.Effect = e.Data!.GetDataPresent(typeof(string)) ? DragDropEffects.Move : DragDropEffects.None;
            order.DragDrop += (s, e) =>
            {
                if (e.Data!.GetData(typeof(string)) is not string mod) return;

                int target = order.IndexFromPoint(order.PointToClient(new Point(e.X, e.Y)));
                MoveMod(column, order.Items.IndexOf(mod), target < 0 ? order.Items.Count - 1 : target);
            };

            // Or Alt with the arrow keys
            order.KeyDown += (s, e) =>
            {
                if (!e.Alt || (e.KeyCode != Keys.Up && e.KeyCode != Keys.Down)) return;

                MoveMod(column, order.SelectedIndex, order.SelectedIndex + (e.KeyCode == Keys.Up ? -1 : 1));
                e.Handled = true;
            };

            ShowMods(column);
        }

        private static List<string> StartMods(ModColumn column) =>
            SplitMods(column.StartList.Text).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        private void MoveMod(ModColumn column, int from, int to)
        {
            List<string> mods = StartMods(column);
            if (from < 0 || from >= mods.Count) return;

            to = Math.Clamp(to, 0, mods.Count - 1);
            string mod = mods[from];
            mods.RemoveAt(from);
            mods.Insert(to, mod);

            column.StartList.Text = string.Join(";", mods);
            column.Order.SelectedIndex = to;
        }

        private void ShowOrder(ModColumn column, string? selected)
        {
            ListBox order = column.Order;
            selected ??= order.SelectedItem as string;
            int top = order.TopIndex;

            order.BeginUpdate();
            order.Items.Clear();
            order.Items.AddRange(StartMods(column).ToArray<object>());
            if (selected != null) order.SelectedItem = selected;
            if (top < order.Items.Count) order.TopIndex = top;
            order.EndUpdate();
        }

        // Makes the ticks and the order list agree with the start list
        private void ShowMods(ModColumn column)
        {
            if (showingMods) return;

            showingMods = true;
            var mods = new HashSet<string>(StartMods(column), StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < column.Installed.Items.Count; i++)
                column.Installed.SetItemChecked(i, mods.Contains(column.Installed.Items[i].ToString()!));
            showingMods = false;
            ShowOrder(column, null);
        }

        private void ShowAllMods() => modColumns.ForEach(ShowMods);

        private void LockMods(bool locked)
        {
            foreach (Control card in modColumns.Select(column => column.Installed.Parent!))
                card.Enabled = !locked;
            buttonBrowseMods.Enabled = !locked;
            modsLockedLabel.Visible = locked;
        }

        private readonly Label modsLockedLabel = new();
    }
}
