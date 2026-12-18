using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Keepus;

public sealed class ChangePasswordWindow : Window
{
	private readonly PasswordBox _password = new PasswordBox
	{
		Padding = new Thickness(10.0, 8.0, 10.0, 8.0),
		FontSize = 12.0
	};

	private readonly PasswordBox _confirmation = new PasswordBox
	{
		Padding = new Thickness(10.0, 8.0, 10.0, 8.0),
		FontSize = 12.0
	};

	private readonly TextBlock _error = new TextBlock
	{
		Foreground = Brush("#B04C37"),
		FontSize = 10.0,
		TextWrapping = TextWrapping.Wrap,
		Margin = new Thickness(0.0, 9.0, 0.0, 0.0),
		Visibility = Visibility.Collapsed
	};

	public string NewPassword { get; private set; } = "";

	public ChangePasswordWindow()
	{
		Title = "Change master password";
		Width = 420.0;
		Height = 390.0;
		MinWidth = 370.0;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		ResizeMode = ResizeMode.NoResize;
		Background = Brushes.White;
		FontFamily = new FontFamily("Segoe UI");
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(28.0)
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
			Content = "Change password",
			MinWidth = 130.0,
			IsDefault = true,
			Background = ThemeManager.Brush("DialogPrimaryBrush"),
			Foreground = ThemeManager.Brush("DialogPrimaryTextBrush"),
			BorderBrush = ThemeManager.Brush("DialogPrimaryBorderBrush"),
			FontWeight = FontWeights.SemiBold
		};
		button.Click += Save_Click;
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
					Text = "MASTER PASSWORD",
					Foreground = Brush("#86948A"),
					FontSize = 9.0,
					FontWeight = FontWeights.Bold
				},
				(UIElement)new TextBlock
				{
					Text = "Change password",
					FontFamily = new FontFamily("Georgia"),
					FontSize = 26.0,
					Foreground = Brush("#1D2925"),
					Margin = new Thickness(0.0, 8.0, 0.0, 2.0)
				},
				(UIElement)new TextBlock
				{
					Text = "Enter a new password and confirm it. Four characters minimum; longer is safer.",
					Foreground = Brush("#748078"),
					FontSize = 10.0,
					TextWrapping = TextWrapping.Wrap,
					Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
				},
				(UIElement)FieldLabel("New password"),
				(UIElement)_password,
				(UIElement)FieldLabel("Confirm new password"),
				(UIElement)_confirmation,
				(UIElement)_error
			}
		};
		dockPanel.Children.Add(element2);
		Content = dockPanel;
		Loaded += (object _, RoutedEventArgs _) =>
		{
			_password.Focus();
		};
	}

	private void Save_Click(object sender, RoutedEventArgs e)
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
		NewPassword = _password.Password;
		DialogResult = true;
	}

	private void ShowError(string message)
	{
		_error.Text = message;
		_error.Visibility = Visibility.Visible;
	}

	private static TextBlock FieldLabel(string text)
	{
		return new TextBlock
		{
			Text = text,
			Foreground = Brush("#334139"),
			FontSize = 11.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 12.0, 0.0, 6.0)
		};
	}

	private static SolidColorBrush Brush(string color)
	{
		return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
	}
}
