using System.Windows;
using System.Windows.Controls;

namespace Keepus;

public sealed class FolderDialog : Window
{
    private readonly TextBox _name = new() { Padding = new Thickness(10, 8, 10, 8), FontSize = 12 };

    public string FolderName => _name.Text;

    public FolderDialog(string title, string initialName = "")
    {
        Title = title;
        Width = 380;
        Height = 210;
        MinWidth = 340;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = System.Windows.Media.Brushes.White;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        _name.Text = initialName;

        var root = new DockPanel { Margin = new Thickness(25) };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "Cancel", MinWidth = 76, IsCancel = true, Margin = new Thickness(0, 0, 8, 0), Background = ThemeManager.Brush("DialogCancelBrush"), Foreground = ThemeManager.Brush("DialogCancelTextBrush"), BorderBrush = ThemeManager.Brush("DialogCancelBorderBrush") };
        var save = new Button
        {
            Content = "Save",
            MinWidth = 85,
            IsDefault = true,
            Background = ThemeManager.Brush("DialogPrimaryBrush"),
            Foreground = ThemeManager.Brush("DialogPrimaryTextBrush"),
            BorderBrush = ThemeManager.Brush("DialogPrimaryBorderBrush"),
            FontWeight = FontWeights.SemiBold,
        };
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_name.Text))
            {
                MessageBox.Show(this, "Enter a folder name.", "Name required", MessageBoxButton.OK, MessageBoxImage.Information);
                _name.Focus();
                return;
            }
            DialogResult = true;
        };
        actions.Children.Add(cancel);
        actions.Children.Add(save);
        DockPanel.SetDock(actions, Dock.Bottom);
        root.Children.Add(actions);

        var content = new StackPanel();
        content.Children.Add(new TextBlock { Text = "FOLDER NAME", Foreground = Brush("#748078"), FontSize = 9, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10) });
        content.Children.Add(_name);
        root.Children.Add(content);
        Content = root;
        Loaded += (_, _) =>
        {
            _name.Focus();
            _name.SelectAll();
        };
    }

    private static System.Windows.Media.SolidColorBrush Brush(string color) => new((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color));
}
