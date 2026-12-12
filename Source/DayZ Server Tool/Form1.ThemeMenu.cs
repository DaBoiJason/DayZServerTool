namespace DayZ_Server_Tool
{
    // Theme menu: light, or a soft dark grey. Remembered with the window size.
    public partial class Form1
    {
        private readonly ToolStripMenuItem themeMenu = new("Theme");

        private void InitializeThemeMenu()
        {
            themeMenu.DropDownItems.Add("Light", null, (s, e) => ChangeTheme(dark: false));
            themeMenu.DropDownItems.Add("Dark", null, (s, e) => ChangeTheme(dark: true));
            menuStrip1.Items.Add(themeMenu);
            MainMenuStrip = menuStrip1;

            if (window.Dark) ChangeTheme(dark: true);
            else TickTheme();
        }

        private void ChangeTheme(bool dark)
        {
            window.Dark = Theme.Dark = dark;
            ToolStripManager.Renderer = dark ? new DarkMenuRenderer() : new ToolStripProfessionalRenderer();
            ThemePainter.Apply(this);
            ToggleWarningFields(); // the warnings list is grey while it cannot be changed
            TickTheme();
        }

        private void TickTheme()
        {
            ((ToolStripMenuItem)themeMenu.DropDownItems[0]).Checked = !Theme.Dark;
            ((ToolStripMenuItem)themeMenu.DropDownItems[1]).Checked = Theme.Dark;
        }

        // For the small pop-up windows
        private void StyleDialog(Form dialog)
        {
            DialogScaling.Apply(dialog, BoundsScale, zoom);
            if (Theme.Dark) ThemePainter.Apply(dialog);
        }
    }
}
