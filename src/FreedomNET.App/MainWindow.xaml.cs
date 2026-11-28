using System.Net.NetworkInformation;
using System.Windows;
using Microsoft.Win32;

namespace FreedomNET;

public partial class MainWindow : Window
{
    private const int SampleCount = 10;

    public MainWindow()
    {
        InitializeComponent();
        AutoStartToggle.IsChecked = IsAutoStartEnabled();
        Log("FreedomNET started. Network-changing controls are not enabled in this MVP.");
    }

    private const string RunKeyPath = @"Software\\Microsoft\\Windows\\CurrentVersion\\Run";
    private const string RunValueName = "FreedomNET";

    private static bool IsAutoStartEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(RunValueName) is string;
    }

    private void AutoStartToggle_Changed(object sender, RoutedEventArgs e)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);

            if (AutoStartToggle.IsChecked == true)
            {
                var executable = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(executable))
                    throw new InvalidOperationException("Could not determine the application executable path.");

                key.SetValue(RunValueName, $"\\\"{executable}\\\"");
                Log("Automatic startup enabled for the current Windows user.");
            }
            else
            {
                key.DeleteValue(RunValueName, throwOnMissingValue: false);
                Log("Automatic startup disabled for the current Windows user.");
            }
        }
        catch (Exception ex)
        {
            AutoStartToggle.Checked -= AutoStartToggle_Changed;
            AutoStartToggle.Unchecked -= AutoStartToggle_Changed;
            AutoStartToggle.IsChecked = !AutoStartToggle.IsChecked;
            AutoStartToggle.Checked += AutoStartToggle_Changed;
            AutoStartToggle.Unchecked += AutoStartToggle_Changed;
            MessageBox.Show(this, $"Could not update startup setting: {ex.Message}",
                "FreedomNET", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var settings = new DomainSettingsWindow { Owner = this };
        settings.ShowDialog();
        Log($"Custom domain settings file: {DomainListStore.FilePath}");
    }

    private async void TestButton_Click(object sender, RoutedEventArgs e)
    {
        var host = HostTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(host))
        {
            StatusText.Text = "Enter a hostname or IP address.";
            return;
        }

        TestButton.IsEnabled = false;
        HostTextBox.IsEnabled = false;
        LatencyValue.Text = "…";
        JitterValue.Text = "…";
        LossValue.Text = "— %";
        SamplesValue.Text = "0";
        StatusText.Text = $"Testing {host}…";
        Log($"Starting {SampleCount} ICMP samples to {host}.");

        var values = new List<long>();
        var lost = 0;

        try
        {
            using var ping = new Ping();
            for (var i = 0; i < SampleCount; i++)
            {
                try
                {
                    var reply = await ping.SendPingAsync(host, 1800);
                    if (reply.Status == IPStatus.Success)
                    {
                        values.Add(reply.RoundtripTime);
                        LatencyValue.Text = $"{reply.RoundtripTime} ms";
                    }
                    else
                    {
                        lost++;
                    }
                }
                catch (PingException)
                {
                    lost++;
                }

                SamplesValue.Text = (i + 1).ToString();
                LossValue.Text = $"{lost * 100.0 / (i + 1):0.#} %";
                await Task.Delay(250);
            }

            if (values.Count == 0)
            {
                LatencyValue.Text = "—";
                JitterValue.Text = "—";
                StatusText.Text = "No ICMP replies. The host may block ping; this does not prove the service is offline.";
                Log("No ICMP replies received.");
                return;
            }

            var average = values.Average();
            var jitter = values.Count > 1
                ? values.Zip(values.Skip(1), (a, b) => Math.Abs(b - a)).Average()
                : 0;

            LatencyValue.Text = $"{average:0} ms";
            JitterValue.Text = $"{jitter:0.0} ms";
            LossValue.Text = $"{lost * 100.0 / SampleCount:0.#} %";
            StatusText.Text = $"Finished. Average RTT to {host}: {average:0} ms. This may differ from in-game latency.";
            Log($"Finished: avg {average:0} ms, jitter {jitter:0.0} ms, loss {lost * 100.0 / SampleCount:0.#}%.");
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Test failed: {ex.Message}";
            Log($"Test failed: {ex.Message}");
        }
        finally
        {
            TestButton.IsEnabled = true;
            HostTextBox.IsEnabled = true;
        }
    }

    private void Log(string message)
    {
        LogTextBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        LogTextBox.ScrollToEnd();
    }
}
