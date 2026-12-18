using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Keepus;

public sealed class PasswordPromptWindow : Window
{
	private readonly PasswordBox _passwordBox = new PasswordBox
	{
		Padding = new Thickness(10.0, 8.0, 10.0, 8.0),
		FontSize = 12.0
	};

	public string Password => _passwordBox.Password;

	public PasswordPromptWindow(string fileName)
	{
		Title = "Unlock vault";
		Width = 390.0;
		Height = 245.0;
		MinWidth = 350.0;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		ResizeMode = ResizeMode.NoResize;
		Background = Brushes.White;
		FontFamily = new FontFamily("Segoe UI");
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(25.0)
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		Button element = new Button
		{
			Content = "Cancel",
			MinWidth = 78.0,
			IsCancel = true,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0),
			Background = ThemeManager.Brush("DialogCancelBrush"),
			Foreground = ThemeManager.Brush("DialogCancelTextBrush"),
			BorderBrush = ThemeManager.Brush("DialogCancelBorderBrush")
		};
		Button button = new Button
		{
			Content = "Unlock vault",
			MinWidth = 105.0,
			IsDefault = true,
			Background = ThemeManager.Brush("DialogPrimaryBrush"),
			Foreground = ThemeManager.Brush("DialogPrimaryTextBrush"),
			BorderBrush = ThemeManager.Brush("DialogPrimaryBorderBrush"),
			FontWeight = FontWeights.SemiBold
		};
		button.Click += (object _, RoutedEventArgs _) =>
		{
			if (!string.IsNullOrEmpty(_passwordBox.Password))
			{
				DialogResult = true;
			}
		};
		stackPanel.Children.Add(element);
		stackPanel.Children.Add(button);
		DockPanel.SetDock(stackPanel, Dock.Bottom);
		dockPanel.Children.Add(stackPanel);
		StackPanel element2 = new StackPanel
		{
			Children = 
			{
				(UIElement)new TextBlock
				{
					Text = "OPEN ENCRYPTED VAULT",
					Foreground = Brush("#86948A"),
					FontSize = 9.0,
					FontWeight = FontWeights.Bold
				},
				(UIElement)new TextBlock
				{
					Text = fileName,
					Foreground = Brush("#1D2925"),
					FontFamily = new FontFamily("Georgia"),
					FontSize = 22.0,
					TextTrimming = TextTrimming.CharacterEllipsis,
					Margin = new Thickness(0.0, 8.0, 0.0, 3.0)
				},
				(UIElement)new TextBlock
				{
					Text = "Master password",
					Foreground = Brush("#334139"),
					FontSize = 11.0,
					FontWeight = FontWeights.SemiBold,
					Margin = new Thickness(0.0, 11.0, 0.0, 6.0)
				},
				(UIElement)_passwordBox
			}
		};
		dockPanel.Children.Add(element2);
		Content = dockPanel;
		Loaded += (object _, RoutedEventArgs _) =>
		{
			_passwordBox.Focus();
		};
	}

	private static SolidColorBrush Brush(string color)
	{
		return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
	}
}
