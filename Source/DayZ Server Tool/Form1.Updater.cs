using System.Diagnostics;
using System.IO.Compression;
using Newtonsoft.Json.Linq;

namespace DayZ_Server_Tool
{
    // Checking GitHub for a newer version and updating
    public partial class Form1
    {
        private const string CurrentVersion = "4.1.1";
        private const string LatestReleaseApi = "https://api.github.com/repos/DaBoiJason/DayZServerTool/releases/latest";
        private const string LatestReleasePage = "https://github.com/DaBoiJason/DayZServerTool/releases/latest";
        private const string RepoZipUrl = "https://github.com/DaBoiJason/DayZServerTool/archive/refs/heads/main.zip";

        private async void UpdateChecker_Click(object sender, EventArgs e)
        {
            await CheckForUpdatesAsync();
        }

        private async Task CheckForUpdatesAsync()
        {
            try
            {
                using var client = CreateGitHubClient();
                HttpResponseMessage response = await client.GetAsync(LatestReleaseApi);
                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Error checking for updates.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Release tags look like DzSTv3.0.0
                var release = JObject.Parse(await response.Content.ReadAsStringAsync());
                string latestVersion = release["tag_name"]!.ToString().Replace("DzSTv", "");

                if (new Version(latestVersion) > new Version(CurrentVersion))
                {
                    UpdateVersionLabel.ForeColor = Theme.Warning;
                    UpdateVersionLabel.Text = $"Outdated version ..{CurrentVersion} \nLatest version ..{latestVersion}";
                    if (DontShowAgainCheckbox.Checked) return;

                    var answer = MessageBox.Show($"You are running {CurrentVersion}\nA new version {latestVersion} is available. Would you like to update now?",
                        "Update Available", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                    if (answer != DialogResult.Yes) return;

                    MessageBox.Show($"Updating the tool from {LatestReleasePage} to install the latest version ({latestVersion}).",
                        "Update Instructions", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    await DownloadAndUpdateAsync();
                }
                else
                {
                    UpdateVersionLabel.ForeColor = Theme.Good;
                    UpdateVersionLabel.Text = $"Up To Date ..{latestVersion}";
                    if (!DontShowAgainCheckbox.Checked)
                    {
                        MessageBox.Show("You're using the latest version!", "No Update Available", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred while checking for updates: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static HttpClient CreateGitHubClient()
        {
            var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("request"); // GitHub requires a User-Agent header
            return client;
        }

        private async Task DownloadAndUpdateAsync()
        {
            try
            {
                string currentDir = AppDomain.CurrentDomain.BaseDirectory;
                string zipPath = Path.Combine(Path.GetTempPath(), "DayZServerToolUpdate.zip");
                string extractPath = Path.Combine(Path.GetTempPath(), "DayZServerToolUpdate");

                using (var client = CreateGitHubClient())
                {
                    await File.WriteAllBytesAsync(zipPath, await client.GetByteArrayAsync(RepoZipUrl));
                }
                ZipFile.ExtractToDirectory(zipPath, extractPath);

                string newFiles = Path.Combine(extractPath, "DayZServerTool-main", "DayZServerTool");
                if (!Directory.Exists(newFiles))
                {
                    MessageBox.Show("The DayZServerTool directory could not be found in the extracted content.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string script = Path.Combine(currentDir, "Updater.bat");
                File.WriteAllText(script, CreateBatchScript(currentDir, newFiles, Environment.ProcessId));
                Process.Start(new ProcessStartInfo { FileName = script, CreateNoWindow = true, UseShellExecute = false });

                Application.Exit(); // so the script can replace the files
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred while updating: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Waits for this app to close, copies the new files over it and starts it again
        private static string CreateBatchScript(string appDir, string extractedRepoPath, int processId)
        {
            return $@"
@echo off
:: Kill the current process by PID
taskkill /PID {processId} /F

:: Wait until the process is completely killed
:waitloop
tasklist /FI ""PID eq {processId}"" | find /I ""{processId}""
if not errorlevel 1 (
    timeout /t 1 /nobreak
    goto waitloop
)

:: Wait an additional second to be sure the process is terminated
timeout /t 1 /nobreak

:: Copy new files from temp folder to the main app directory
xcopy /E /Y ""{extractedRepoPath}\*"" ""{appDir}""
.
:: Clean up temp folder
rmdir /S /Q ""{Path.GetTempPath()}DayZServerToolUpdate""

:: Start the application again
start """" ""{"DayZ Server Tool.exe"}""

:: Log restart status to a file for debugging
echo Application restarted at %date% %time% >> ""{Path.Combine(appDir, "update_log.txt")}""
";
        }
    }
}
