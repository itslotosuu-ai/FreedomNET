using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Button = System.Windows.Controls.Button;
using ListBox = System.Windows.Controls.ListBox;
using TextBox = System.Windows.Controls.TextBox;

namespace FreedomNET;

public sealed class DomainSettingsWindow : Window
{
    private readonly ListBox _domains = new();
    private readonly TextBox _newDomain = new();

    public DomainSettingsWindow()
    {
        Title = "FreedomNET — Custom Domains";
        Width = 540;
        Height = 590;
        MinWidth = 460;
        MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(37, 38, 43));
        Foreground = Brushes.White;
        ResizeMode = ResizeMode.CanResize;

        var root = new Grid { Margin = new Thickness(24) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Content = root;

        var heading = new StackPanel { Margin = new Thickness(0, 0, 0, 18) };
        heading.Children.Add(new TextBlock { Text = "Custom Domains", FontSize = 25, FontWeight = FontWeights.SemiBold });
        heading.Children.Add(new TextBlock
        {
            Text = "One domain per line. Changes are saved locally in general.list.",
            Foreground = new SolidColorBrush(Color.FromRgb(170, 170, 178)),
            Margin = new Thickness(0, 5, 0, 0),
            TextWrapping = TextWrapping.Wrap
        });
        root.Children.Add(heading);

        var addRow = new DockPanel { Margin = new Thickness(0, 0, 0, 14), LastChildFill = false };
        Grid.SetRow(addRow, 1);
        _newDomain = new TextBox
        {
            Height = 38, Padding = new Thickness(10, 8, 10, 8),
            Background = new SolidColorBrush(Color.FromRgb(29, 30, 35)),
            Foreground = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(80, 81, 89)),
            VerticalContentAlignment = VerticalAlignment.Center
        };
        _newDomain.ToolTip = "Example: discord.com";
        addRow.Children.Add(_newDomain);
        var add = MakeButton("Add");
        add.Margin = new Thickness(10, 0, 0, 0);
        add.Click += (_, _) => AddDomain();
        DockPanel.SetDock(add, Dock.Right);
        addRow.Children.Add(add);
        root.Children.Add(addRow);

        _domains.Background = new SolidColorBrush(Color.FromRgb(45, 46, 52));
        _domains.Foreground = Brushes.White;
        _domains.BorderBrush = new SolidColorBrush(Color.FromRgb(65, 66, 73));
        _domains.Padding = new Thickness(8);
        _domains.FontSize = 14;
        Grid.SetRow(_domains, 2);
        root.Children.Add(_domains);

        var footer = new DockPanel { Margin = new Thickness(0, 16, 0, 0), LastChildFill = false };
        Grid.SetRow(footer, 3);

        var fileActions = new StackPanel { Orientation = Orientation.Horizontal };
        var import = MakeButton("Import");
        import.Background = new SolidColorBrush(Color.FromRgb(65, 66, 73));
        import.Foreground = Brushes.White;
        import.Click += (_, _) => ImportDomains();
        fileActions.Children.Add(import);

        var export = MakeButton("Export");
        export.Background = new SolidColorBrush(Color.FromRgb(65, 66, 73));
        export.Foreground = Brushes.White;
        export.Margin = new Thickness(8, 0, 0, 0);
        export.Click += (_, _) => ExportDomains();
        fileActions.Children.Add(export);
        DockPanel.SetDock(fileActions, Dock.Left);
        footer.Children.Add(fileActions);
        var remove = MakeButton("Remove selected");
        remove.Background = new SolidColorBrush(Color.FromRgb(65, 66, 73));
        remove.Foreground = Brushes.White;
        remove.Click += (_, _) =>
        {
            if (_domains.SelectedItem is string selected)
                _domains.Items.Remove(selected);
        };
        remove.Margin = new Thickness(8, 0, 0, 0);
        fileActions.Children.Add(remove);

        var save = MakeButton("Save changes");
        save.Margin = new Thickness(10, 0, 0, 0);
        save.Click += (_, _) => SaveAndClose();
        DockPanel.SetDock(save, Dock.Right);
        footer.Children.Add(save);

        var cancel = MakeButton("Cancel");
        cancel.Background = new SolidColorBrush(Color.FromRgb(65, 66, 73));
        cancel.Foreground = Brushes.White;
        cancel.Margin = new Thickness(10, 0, 0, 0);
        cancel.Click += (_, _) => Close();
        DockPanel.SetDock(cancel, Dock.Right);
        footer.Children.Add(cancel);
        root.Children.Add(footer);

        foreach (var domain in DomainListStore.Load())
            _domains.Items.Add(domain);

        _newDomain.KeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Enter)
                AddDomain();
        };
    }


    private void ImportDomains()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import FreedomNET domain list",
            Filter = "Domain lists (*.list;*.txt)|*.list;*.txt|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            var lines = File.ReadAllLines(dialog.FileName);
            var imported = lines
                .Select(line => line.Trim().TrimEnd('.').ToLowerInvariant())
                .Where(line => !string.IsNullOrWhiteSpace(line) && !line.StartsWith("#"))
                .ToList();

            var valid = imported.Where(DomainListStore.IsValid).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var invalidCount = imported.Count - valid.Count;
            var existing = _domains.Items.Cast<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
            var added = 0;

            foreach (var domain in valid)
            {
                if (existing.Add(domain))
                {
                    _domains.Items.Add(domain);
                    added++;
                }
            }

            MessageBox.Show(this,
                $"Import complete. Added: {added}. Invalid or duplicate lines skipped: {invalidCount + valid.Count - added}.",
                "FreedomNET", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not import the file: {ex.Message}",
                "Import error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExportDomains()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export FreedomNET domain list",
            Filter = "Domain lists (*.list)|*.list|Text files (*.txt)|*.txt",
            DefaultExt = ".list",
            AddExtension = true,
            FileName = "general.list"
        };

        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            var domains = _domains.Items.Cast<string>()
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase);
            File.WriteAllLines(dialog.FileName, domains, new System.Text.UTF8Encoding(false));
            MessageBox.Show(this, $"Exported {_domains.Items.Count} domains.",
                "FreedomNET", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not export the file: {ex.Message}",
                "Export error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static Button MakeButton(string text) => new()
    {
        Content = text,
        Padding = new Thickness(16, 9, 16, 9),
        Background = Brushes.White,
        Foreground = new SolidColorBrush(Color.FromRgb(32, 33, 38)),
        BorderThickness = new Thickness(0),
        Cursor = System.Windows.Input.Cursors.Hand
    };

    private void AddDomain()
    {
        var domain = _newDomain.Text.Trim().TrimEnd('.').ToLowerInvariant();
        if (!DomainListStore.IsValid(domain))
        {
            MessageBox.Show(this, "Enter a valid domain, for example discord.com. Do not include https:// or a page path.",
                "Invalid domain", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (_domains.Items.Cast<string>().Any(x => x.Equals(domain, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show(this, "This domain is already in the list.", "Duplicate domain",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _domains.Items.Add(domain);
        _newDomain.Clear();
        _newDomain.Focus();
    }

    private void SaveAndClose()
    {
        try
        {
            DomainListStore.Save(_domains.Items.Cast<string>());
            MessageBox.Show(this, $"Saved {_domains.Items.Count} domains.\n\n{DomainListStore.FilePath}",
                "FreedomNET", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not save the domain list: {ex.Message}",
                "Save error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
