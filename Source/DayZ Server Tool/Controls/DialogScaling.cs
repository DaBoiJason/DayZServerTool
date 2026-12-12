namespace DayZ_Server_Tool
{
    /// <summary>Gives the small pop-up windows the same zoom as the main window.</summary>
    public static class DialogScaling
    {
        /// <param name="bounds">Factor for positions and sizes (screen DPI times zoom).</param>
        /// <param name="text">Factor for fonts (zoom only).</param>
        public static void Apply(Form dialog, float bounds, float text)
        {
            var controls = new[] { (Control)dialog }.Concat(dialog.Controls.Cast<Control>()).ToList();
            var fonts = controls.Select(control => control.Font).ToList(); // read before any of them changes

            dialog.SuspendLayout();
            dialog.Scale(new SizeF(bounds, bounds));
            for (int i = 0; i < controls.Count; i++)
                controls[i].Font = new Font(fonts[i].FontFamily, fonts[i].SizeInPoints * text, fonts[i].Style);

            foreach (ListView list in controls.OfType<ListView>())
                foreach (ColumnHeader column in list.Columns)
                    column.Width = (int)(column.Width * bounds);
            dialog.ResumeLayout();
        }
    }
}
