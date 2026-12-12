using System.Runtime.InteropServices;
using System.Text;

namespace DayZ_Server_Tool
{
    // Voice alert when someone says "admin" in chat
    public partial class Form1
    {
        private const string AlertAlias = "adminAlert";
        private const int DefaultAlertVolume = 8;
        private static readonly TimeSpan AlertCooldown = TimeSpan.FromSeconds(10); // no repeats while it is being spammed
        private DateTime lastAdminAlert = DateTime.MinValue;

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern int mciSendString(string command, StringBuilder? result, int resultLength, IntPtr callback);

        private void InitializeAdminAlert()
        {
            AdminSoundTest.Click += (s, e) => PlayAdminAlert(reportErrors: true);
        }

        private void CheckForAdminAlert(string message)
        {
            if (!checkBox1.Checked || !AdminChatDetector.IsAdminCall(message)) return;
            if (DateTime.Now - lastAdminAlert < AlertCooldown) return;

            lastAdminAlert = DateTime.Now;
            PlayAdminAlert(reportErrors: false);
        }

        // The sound is read from the tool's folder only: admin-alert.mp3, or admin-alert.wav
        private static string AdminAlertFile()
        {
            string folder = AppDomain.CurrentDomain.BaseDirectory;
            foreach (string name in new[] { "admin-alert.mp3", "admin-alert.wav" })
            {
                string path = Path.Combine(folder, name);
                if (File.Exists(path)) return path;
            }
            throw new FileNotFoundException($"Put an admin-alert.mp3 or admin-alert.wav in {folder}");
        }

        // Windows media commands play in the background and allow a volume, also while the app is not in front
        private void PlayAdminAlert(bool reportErrors)
        {
            try
            {
                mciSendString($"close {AlertAlias}", null, 0, IntPtr.Zero);
                Mci($"open \"{AdminAlertFile()}\" type mpegvideo alias {AlertAlias}");
                Mci($"setaudio {AlertAlias} volume to {AdminVolume.Value * 100}");
                Mci($"play {AlertAlias}");
            }
            catch (Exception ex)
            {
                AppendToConsole("Could not play the admin alert: " + ex.Message);
                if (reportErrors) MessageBox.Show("Could not play the admin alert: " + ex.Message, "Admin Alert", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static void Mci(string command)
        {
            int error = mciSendString(command, null, 0, IntPtr.Zero);
            if (error != 0) throw new InvalidOperationException($"Windows media error {error}.");
        }
    }
}
