using System.Diagnostics;

namespace DayZ_Server_Tool
{
    // CPU and RAM usage on the Server tab
    public partial class Form1
    {
        private PerformanceCounter cpuCounterApp = null!;
        private PerformanceCounter ramCounterApp = null!;
        private PerformanceCounter cpuCounterDayZ = null!;
        private PerformanceCounter ramCounterDayZ = null!;

        private void InitializeUsageMonitor()
        {
            string appName = Process.GetCurrentProcess().ProcessName;
            cpuCounterApp = new PerformanceCounter("Process", "% Processor Time", appName);
            ramCounterApp = new PerformanceCounter("Process", "Working Set - Private", appName);
            cpuCounterDayZ = new PerformanceCounter("Process", "% Processor Time", ServerProcessName);
            ramCounterDayZ = new PerformanceCounter("Process", "Working Set - Private", ServerProcessName);

            timerUpdateUsage.Tick += timerUpdateUsage_Tick;
            timerUpdateUsage.Start();
        }

        private void timerUpdateUsage_Tick(object? sender, EventArgs e)
        {
            try
            {
                // Fetch current values for this application
                float appCpu = cpuCounterApp.NextValue() / Environment.ProcessorCount; // Divide by processor count for accurate percentage
                float appRam = ramCounterApp.NextValue() / (1024 * 1024); // Convert bytes to MB

                // Update labels for the application
                lblAppCpuUsage.Text = $"CPU: {appCpu:F2}%";
                lblAppRamUsage.Text = $"Memory: {appRam:F0} MB";

                // Check if DayZServer_x64 is running
                bool running = Process.GetProcessesByName(ServerProcessName).Length > 0;
                serverStateLabel.Text = running ? "●  The server is running" : "●  The server is stopped";
                serverStateLabel.ForeColor = running ? Theme.Good : Theme.Muted;

                if (running)
                {
                    float processCpu = cpuCounterDayZ.NextValue() / Environment.ProcessorCount;
                    float processRam = ramCounterDayZ.NextValue() / (1024 * 1024); // bytes to MB
                    lblProcessCpuUsage.Text = $"CPU: {processCpu:F2}%";
                    lblProcessRamUsage.Text = $"Memory: {processRam:F0} MB";
                }
                else
                {
                    lblProcessCpuUsage.Text = "CPU: not running";
                    lblProcessRamUsage.Text = "Memory: not running";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error retrieving usage data: " + ex.Message);
            }
        }
    }
}
