using System.Windows;
using System.Windows.Controls;

namespace Keepus;

public sealed class MasterPasswordWindow : Window
{
    private readonly PasswordBox _password = new() { Padding = new Thickness(10, 8, 10, 8), FontSize = 12 };
    private readonly PasswordBox _confirmation = new() { Padding = new Thickness(10, 8, 10, 8), FontSize = 12 };
    private readonly TextBlock _error = new() { Foreground = Brush("#B04C37"), FontSize = 10, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };

    public string Password => _password.Password;

    public MasterPasswordWindow()
    {
        Title = "Create Keepus vault";
        Width = 420;
        Height = 355;
        MinWidth = 370;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = System.Windows.Media.Brushes.White;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI");

        var root = new DockPanel { Margin = new Thickness(28) };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "Cancel", MinWidth = 78, IsCancel = true, Margin = new Thickness(0, 0, 8, 0), Background = ThemeManager.Brush("DialogCancelBrush"), Foreground = ThemeManager.Brush("DialogCancelTextBrush"), BorderBrush = ThemeManager.Brush("DialogCancelBorderBrush") };
        var create = new Button
        {
            Content = "Create vault",
            MinWidth = 105,
            IsDefault = true,
            Background = ThemeManager.Brush("DialogPrimaryBrush"),
            Foreground = ThemeManager.Brush("DialogPrimaryTextBrush"),
            BorderBrush = ThemeManager.Brush("DialogPrimaryBorderBrush"),
            FontWeight = FontWeights.SemiBold,
        };
        create.Click += Create_Click;
        actions.Children.Add(cancel);
        actions.Children.Add(create);
        DockPanel.SetDock(actions, Dock.Bottom);
        root.Children.Add(actions);

        var content = new StackPanel();
        content.Children.Add(new TextBlock { Text = "CREATE NATIVE KDBX VAULT", Foreground = Brush("#86948A"), FontSize = 9, FontWeight = FontWeights.Bold });
        content.Children.Add(new TextBlock { Text = "Choose a master password", FontFamily = new System.Windows.Media.FontFamily("Georgia"), FontSize = 24, Foreground = Brush("#1D2925"), Margin = new Thickness(0, 8, 0, 2) });
        content.Children.Add(new TextBlock { Text = "At least 4 characters; longer is safer. You can also import an existing KeePass database after unlocking.", Foreground = Brush("#748078"), FontSize = 10, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 7) });
        content.Children.Add(FieldLabel("Master password"));
        content.Children.Add(_password);
        content.Children.Add(FieldLabel("Confirm master password"));
        content.Children.Add(_confirmation);
        content.Children.Add(_error);
        root.Children.Add(content);
        Content = root;
        Loaded += (_, _) => _password.Focus();
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        if (_password.Password.Length < 4)
        {
            ShowError("Use at least 4 characters. A longer password is safer.");
            return;
        }
        if (_password.Password != _confirmation.Password)
        {
            ShowError("The passwords do not match.");
            return;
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
        Margin = new Thickness(0, 11, 0, 5),
    };

    private static System.Windows.Media.SolidColorBrush Brush(string color) => new((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color));
}