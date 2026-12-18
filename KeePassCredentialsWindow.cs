using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Keepus;

public sealed class KeePassCredentialsWindow : Window
{
    private readonly bool _isExport;
    private readonly bool _isVaultUnlock;
    private readonly PasswordBox _password = new() { Padding = new Thickness(10, 8, 10, 8), FontSize = 12 };
    private readonly PasswordBox _confirmation = new() { Padding = new Thickness(10, 8, 10, 8), FontSize = 12 };
    private readonly TextBox _keyFilePath = new() { IsReadOnly = true, Padding = new Thickness(10, 8, 10, 8), FontSize = 11 };
    private readonly TextBox _databasePath = new() { IsReadOnly = true, Padding = new Thickness(10, 8, 10, 8), FontSize = 11 };
    private readonly TextBlock _error = new() { Foreground = Brush("#B04C37"), FontSize = 10, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
    private Button? _submitButton;
    private string? _selectedDatabasePath;

    public string Password => _password.Password;

    public string? KeyFilePath => string.IsNullOrWhiteSpace(_keyFilePath.Text) ? null : _keyFilePath.Text;

    public string? DatabasePath => _selectedDatabasePath;

    public KeePassCredentialsWindow(bool isExport, string? windowTitle = null, string? initialVaultPath = null)
    {
        _isExport = isExport;
        _isVaultUnlock = !isExport && !string.IsNullOrWhiteSpace(initialVaultPath);
        Title = windowTitle ?? (isExport ? "Export KeePass database" : "Open KeePass database");
        Width = _isVaultUnlock ? 500 : 455;
        Height = isExport ? 410 : _isVaultUnlock ? 375 : 340;
        MinWidth = 390;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = System.Windows.Media.Brushes.White;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI");

        var root = new DockPanel { Margin = new Thickness(28) };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "Cancel", MinWidth = 78, IsCancel = true, Margin = new Thickness(0, 0, 8, 0), Background = ThemeManager.Brush("DialogCancelBrush"), Foreground = ThemeManager.Brush("DialogCancelTextBrush"), BorderBrush = ThemeManager.Brush("DialogCancelBorderBrush") };
        var submit = new Button
        {
            Content = isExport ? "Export database" : "Open database",
            MinWidth = 120,
            IsDefault = true,
            Background = ThemeManager.Brush("DialogPrimaryBrush"),
            Foreground = ThemeManager.Brush("DialogPrimaryTextBrush"),
            BorderBrush = ThemeManager.Brush("DialogPrimaryBorderBrush"),
            FontWeight = FontWeights.SemiBold,
        };
        _submitButton = submit;
        submit.Click += Submit_Click;
        actions.Children.Add(cancel);
        actions.Children.Add(submit);
        DockPanel.SetDock(actions, Dock.Bottom);
        root.Children.Add(actions);

        var content = new StackPanel();
        if (_isVaultUnlock)
        {
            _selectedDatabasePath = initialVaultPath;
            _databasePath.Text = System.IO.Path.GetFileName(initialVaultPath);
            _databasePath.ToolTip = initialVaultPath;
            submit.Content = System.IO.File.Exists(initialVaultPath) ? "Unlock vault" : "Create vault";
            content.Children.Add(FieldLabel("Select vault"));
            var databaseRow = new DockPanel();
            var browseDatabase = new Button { Content = "Browse...", MinWidth = 82, Margin = new Thickness(8, 0, 0, 0) };
            browseDatabase.Click += BrowseDatabase_Click;
            DockPanel.SetDock(browseDatabase, Dock.Right);
            databaseRow.Children.Add(browseDatabase);
            databaseRow.Children.Add(_databasePath);
            content.Children.Add(databaseRow);
        }
        else
        {
            content.Children.Add(new TextBlock
            {
                Text = isExport ? "PROTECT YOUR KDBX FILE" : "UNLOCK KDBX FILE",
                Foreground = Brush("#86948A"),
                FontSize = 9,
                FontWeight = FontWeights.Bold,
            });
            content.Children.Add(new TextBlock
            {
                Text = isExport ? "Set a KeePass password" : "KeePass credentials",
                FontFamily = new System.Windows.Media.FontFamily("Georgia"),
                FontSize = 25,
                Foreground = Brush("#1D2925"),
                Margin = new Thickness(0, 8, 0, 2),
            });
            content.Children.Add(new TextBlock
            {
                Text = isExport
                    ? "Use at least 4 characters, or protect the file with a key file."
                    : "Enter the database password and select its key file if it uses one.",
                Foreground = Brush("#748078"),
                FontSize = 10,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6),
            });
        }
        content.Children.Add(FieldLabel("Database password"));
        content.Children.Add(_password);

        var confirmationPanel = new StackPanel { Visibility = isExport ? Visibility.Visible : Visibility.Collapsed };
        confirmationPanel.Children.Add(FieldLabel("Confirm password"));
        confirmationPanel.Children.Add(_confirmation);
        content.Children.Add(confirmationPanel);

        content.Children.Add(FieldLabel("Key file (optional)"));
        var keyFileRow = new DockPanel();
        var browse = new Button { Content = "Browse...", MinWidth = 82, Margin = new Thickness(8, 0, 0, 0) };
        browse.Click += BrowseKeyFile_Click;
        DockPanel.SetDock(browse, Dock.Right);
        keyFileRow.Children.Add(browse);
        keyFileRow.Children.Add(_keyFilePath);
        content.Children.Add(keyFileRow);
        content.Children.Add(_error);
        root.Children.Add(content);
        Content = root;
        Loaded += (_, _) => _password.Focus();
    }

    private void BrowseKeyFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select KeePass key file",
            CheckFileExists = true,
            Filter = "All files (*.*)|*.*|KeePass key files (*.key;*.keyx;*.xml)|*.key;*.keyx;*.xml",
        };
        if (dialog.ShowDialog(this) == true) _keyFilePath.Text = dialog.FileName;
    }

    private void BrowseDatabase_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select KeePass vault",
            CheckFileExists = false,
            CheckPathExists = true,
            Filter = "KeePass database (*.kdbx)|*.kdbx",
        };
        if (dialog.ShowDialog(this) == true)
        {
            string path = dialog.FileName;
            if (string.IsNullOrEmpty(System.IO.Path.GetExtension(path))) path += ".kdbx";
            _selectedDatabasePath = System.IO.Path.GetFullPath(path);
            _databasePath.Text = System.IO.Path.GetFileName(_selectedDatabasePath);
            _databasePath.ToolTip = _selectedDatabasePath;
            if (_isVaultUnlock && _submitButton != null)
                _submitButton.Content = System.IO.File.Exists(_selectedDatabasePath) ? "Unlock vault" : "Create vault";
        }
    }

    private void Submit_Click(object sender, RoutedEventArgs e)
    {
        bool createNewVault = _isVaultUnlock && _selectedDatabasePath != null && !System.IO.File.Exists(_selectedDatabasePath);
        if (createNewVault && _password.Password.Length < 4 && KeyFilePath == null)
        {
            ShowError("Use at least 4 password characters or select a key file to create a vault.");
            return;
        }
        if (_isExport)
        {
            if (_password.Password.Length < 4 && KeyFilePath == null)
            {
                ShowError("Use at least 4 password characters or select a key file.");
                return;
            }
            if (_password.Password != _confirmation.Password)
            {
                ShowError("The passwords do not match.");
                return;
            }
        }
        DialogResult = true;
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.Visibility = Visibility.Visible;
    }

    private static TextBlock FieldLabel(string text) => new()
    {
        Text = text,
        Foreground = Brush("#334139"),
        FontSize = 11,
        FontWeight = FontWeights.SemiBold,
        Margin = new Thickness(0, 10, 0, 5),
    };

    private static System.Windows.Media.SolidColorBrush Brush(string color) => new((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color));
}