namespace DayZ_Server_Tool
{
    // Minimising the tool to the icons by the clock instead of to the taskbar
    public partial class Form1
    {
        private readonly CheckBox trayCheckBox = new();
        private readonly NotifyIcon trayIcon = new() { Text = "DayZ Server Tool" };
        private FormWindowState stateBeforeTray = FormWindowState.Normal;

        private void InitializeTray()
        {
            trayIcon.Icon = Icon;
            trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) RestoreFromTray();
            };
            trayIcon.ContextMenuStrip = new ContextMenuStrip();
            trayIcon.ContextMenuStrip.Items.Add("Open", null, (s, e) => RestoreFromTray());
            trayIcon.ContextMenuStrip.Items.Add("Exit", null, (s, e) =>
            {
                RestoreFromTray(); // so that a question about unsaved changes can be seen
                Close();
            });

            Resize += (s, e) =>
            {
                if (WindowState != FormWindowState.Minimized)
                {
                    stateBeforeTray = WindowState;
                }
                else if (trayCheckBox.Checked)
                {
                    trayIcon.Visible = true;
                    BeginInvoke(Hide); // after Windows has finished minimising
                }
            };
            FormClosed += (s, e) => trayIcon.Dispose(); // or the icon stays behind until the mouse passes over it
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = stateBeforeTray;
            Activate();
            trayIcon.Visible = false;
        }
    }
}
