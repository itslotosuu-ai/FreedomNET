using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Net.NetworkInformation;
using System.Net;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FreedomNET;

public partial class MainWindow : Window
{
    private const int SampleCount = 10;
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "FreedomNET";

    private readonly NotifyIcon _trayIcon;
    private bool _allowExit;

    public MainWindow()
    {
        InitializeComponent();
        AutoStartToggle.IsChecked = IsAutoStartEnabled();
        _trayIcon = CreateTrayIcon();
        Closed += (_, _) => _trayIcon.Dispose();
        Log("FreedomNET started. Closing the window keeps the app in the system tray.");
    }

    private NotifyIcon CreateTrayIcon()
    {
        var menu = new ContextMenuStrip();
        var openItem = new ToolStripMenuItem("Open FreedomNET");
        openItem.Click += (_, _) => Dispatcher.BeginInvoke(new Action(ShowMainWindow));
        menu.Items.Add(openItem);
        menu.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => Dispatcher.BeginInvoke(new Action(ExitApplication));
        menu.Items.Add(exitItem);

        var icon = new NotifyIcon
        {
            Text = "FreedomNET",
            Icon = System.Drawing.SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };
        icon.DoubleClick += (_, _) => Dispatcher.BeginInvoke(new Action(ShowMainWindow));
        return icon;
    }

    private void ShowMainWindow()
    {
        Show();
        ShowInTaskbar = true;
        WindowState = WindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _allowExit = true;
        _trayIcon.Visible = false;
        Close();
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_allowExit)
            return;

        e.Cancel = true;
        Hide();
        ShowInTaskbar = false;
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            Hide();
            ShowInTaskbar = false;
        }
    }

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

                key.SetValue(RunValueName, $"\"{executable}\"");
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
            System.Windows.MessageBox.Show(this, $"Could not update startup setting: {ex.Message}",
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


    private async void ConnectionCheckButton_Click(object sender, RoutedEventArgs e)
    {
        var host = HostTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(host))
        {
            StatusText.Text = "Enter a hostname or IP address.";
            return;
        }

        ConnectionCheckButton.IsEnabled = false;
        TestButton.IsEnabled = false;
        HostTextBox.IsEnabled = false;
        StatusText.Text = $"Resolving {host} and testing TCP port 443…";
        Log($"Starting DNS and TCP/443 check for {host}.");

        try
        {
            var addresses = await Dns.GetHostAddressesAsync(host).WaitAsync(TimeSpan.FromSeconds(6));
            if (addresses.Length == 0)
                throw new InvalidOperationException("DNS returned no addresses.");

            var addressText = string.Join(", ", addresses.Select(a => a.ToString()));
            Log($"DNS resolved {host}: {addressText}");

            string tcpResult = "TCP/443 unavailable";
            foreach (var address in addresses)
            {
                try
                {
                    using var client = new TcpClient(address.AddressFamily);
                    await client.ConnectAsync(address, 443).WaitAsync(TimeSpan.FromSeconds(3));
                    tcpResult = $"TCP/443 reachable via {address}";
                    break;
                }
                catch (Exception ex) when (ex is SocketException || ex is TimeoutException)
                {
                    // Try the next address family/address before reporting failure.
                }
            }

            StatusText.Text = $"DNS OK ({addresses.Length} address(es)); {tcpResult}.";
            Log(tcpResult + ".");
        }
        catch (TimeoutException)
        {
            StatusText.Text = "DNS lookup timed out after 6 seconds.";
            Log("DNS lookup timed out.");
        }
        catch (SocketException ex)
        {
            StatusText.Text = $"DNS/network error: {ex.Message}";
            Log($"DNS/network error: {ex.Message}");
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Connection check failed: {ex.Message}";
            Log($"Connection check failed: {ex.Message}");
        }
        finally
        {
            ConnectionCheckButton.IsEnabled = true;
            TestButton.IsEnabled = true;
            HostTextBox.IsEnabled = true;
        }
    }


    private async void DiscordCheckButton_Click(object sender, RoutedEventArgs e)
    {
        DiscordCheckButton.IsEnabled = false;
        ConnectionCheckButton.IsEnabled = false;
        TestButton.IsEnabled = false;
        HostTextBox.IsEnabled = false;

        var hosts = new[]
        {
            "discord.com",
            "gateway.discord.gg",
            "cdn.discordapp.com",
            "media.discordapp.net",
            "status.discord.com"
        };
        var passed = 0;
        Log("Starting Discord connectivity diagnostics (DNS + TCP/443).");

        try
        {
            foreach (var host in hosts)
            {
                try
                {
                    var addresses = await Dns.GetHostAddressesAsync(host).WaitAsync(TimeSpan.FromSeconds(5));
                    if (addresses.Length == 0)
                        throw new InvalidOperationException("DNS returned no addresses.");

                    var connected = false;
                    foreach (var address in addresses)
                    {
                        try
                        {
                            using var client = new TcpClient(address.AddressFamily);
                            await client.ConnectAsync(address, 443).WaitAsync(TimeSpan.FromSeconds(3));
                            connected = true;
                            break;
                        }
                        catch (Exception ex) when (ex is SocketException || ex is TimeoutException)
                        {
                            // Try another resolved address.
                        }
                    }

                    if (connected)
                    {
                        passed++;
                        Log($"[OK] {host}: DNS resolved; TCP/443 reachable.");
                    }
                    else
                    {
                        Log($"[FAIL] {host}: DNS resolved, but TCP/443 was unreachable.");
                    }
                }
                catch (Exception ex)
                {
                    Log($"[FAIL] {host}: {ex.Message}");
                }
            }

            StatusText.Text = $"Discord network check: {passed}/{hosts.Length} endpoints reachable on TCP/443. This is a connectivity test, not a bypass.";
            Log($"Discord diagnostics finished: {passed}/{hosts.Length} endpoints reachable.");
        }
        finally
        {
            DiscordCheckButton.IsEnabled = true;
            ConnectionCheckButton.IsEnabled = true;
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
