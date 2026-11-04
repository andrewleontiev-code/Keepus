using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Keepus;

public sealed class SettingsWindow : Window
{
	private readonly TextBox _passwordLength = new TextBox
	{
		Text = PasswordGeneratorSettings.DefaultLength.ToString(),
		Width = 40.0,
		HorizontalAlignment = HorizontalAlignment.Left,
		HorizontalContentAlignment = HorizontalAlignment.Left,
		Padding = new Thickness(8.0, 6.0, 8.0, 6.0)
	};

	private readonly TextBox _lockTimeout = new TextBox
	{
		Text = LockTimeoutSettings.Minutes.ToString(),
		Width = 40.0,
		HorizontalAlignment = HorizontalAlignment.Left,
		HorizontalContentAlignment = HorizontalAlignment.Left,
		Padding = new Thickness(8.0, 6.0, 8.0, 6.0)
	};

	private readonly PasswordBox _newPassword = new PasswordBox
	{
		Padding = new Thickness(8.0, 6.0, 8.0, 6.0)
	};

	private readonly TextBox _visibleNewPassword = new TextBox
	{
		Padding = new Thickness(8.0, 6.0, 8.0, 6.0),
		Visibility = Visibility.Collapsed
	};

	private readonly PasswordBox _confirmation = new PasswordBox
	{
		Padding = new Thickness(8.0, 6.0, 8.0, 6.0)
	};

	private readonly TextBlock _error = new TextBlock
	{
		Foreground = Brush("#B04C37"),
		FontSize = 10.0,
		TextWrapping = TextWrapping.Wrap,
		Visibility = Visibility.Collapsed
	};

	private bool _showPassword;
	private bool _syncingPassword;

	public string? NewVaultPassword { get; private set; }

	public SettingsWindow()
	{
		Title = "Settings";
		Width = 560.0;
		Height = 360.0;
		MinWidth = 500.0;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		ResizeMode = ResizeMode.NoResize;
		Background = Brushes.White;
		FontFamily = new FontFamily("Segoe UI");
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(28.0)
		};
		StackPanel actions = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		Button cancelButton = new Button
		{
			Content = "Cancel",
			IsCancel = true,
			MinWidth = 84.0,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		};
		Button saveButton = new Button
		{
			Content = "Save",
			MinWidth = 84.0,
			IsDefault = true,
			Background = Brush("#245C48"),
			Foreground = Brushes.White,
			BorderBrush = Brush("#245C48"),
			FontWeight = FontWeights.SemiBold
		};
		saveButton.Click += Save_Click;
		actions.Children.Add(cancelButton);
		actions.Children.Add(saveButton);
		DockPanel.SetDock(actions, Dock.Bottom);
		dockPanel.Children.Add(actions);

		Grid form = new Grid();
		form.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190.0) });
		form.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

		AddFieldRow(form, 0, "Generator password length", _passwordLength);
		AddFieldRow(form, 1, "Lock timeout (minutes)", _lockTimeout);
		Button revealButton = new Button
		{
			Content = "\uE890",
			FontFamily = new FontFamily("Segoe MDL2 Assets"),
			FontSize = 14.0,
			Width = 32.0,
			Height = 30.0,
			Padding = new Thickness(0.0),
			BorderThickness = new Thickness(0.0),
			Background = Brushes.Transparent,
			ToolTip = "Show password"
		};
		System.Windows.Automation.AutomationProperties.SetName(revealButton, "Show password");
		revealButton.Click += (object _, RoutedEventArgs _) => TogglePasswordVisibility(revealButton);
		DockPanel passwordField = new DockPanel();
		DockPanel.SetDock(revealButton, Dock.Right);
		passwordField.Children.Add(revealButton);
		Grid passwordInputs = new Grid();
		passwordInputs.Children.Add(_newPassword);
		passwordInputs.Children.Add(_visibleNewPassword);
		passwordField.Children.Add(passwordInputs);
		AddFieldRow(form, 2, "Change current vault password", passwordField);
		Grid confirmationField = new Grid();
		confirmationField.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		confirmationField.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32.0) });
		confirmationField.Children.Add(_confirmation);
		AddFieldRow(form, 3, "Confirm new vault password", confirmationField);
		Grid.SetColumn(_error, 1);
		Grid.SetRow(_error, 4);
		_error.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
		form.Children.Add(_error);
		dockPanel.Children.Add(form);
		Content = dockPanel;
		_passwordLength.GotKeyboardFocus += (object _, System.Windows.Input.KeyboardFocusChangedEventArgs _) =>
			_passwordLength.CaretIndex = _passwordLength.Text.Length;
		_lockTimeout.GotKeyboardFocus += (object _, System.Windows.Input.KeyboardFocusChangedEventArgs _) =>
			_lockTimeout.CaretIndex = _lockTimeout.Text.Length;
		_newPassword.PasswordChanged += (object _, RoutedEventArgs _) => SyncPasswordField();
		_visibleNewPassword.TextChanged += (object _, TextChangedEventArgs _) => SyncPasswordField();
		Loaded += (object _, RoutedEventArgs _) => Dispatcher.BeginInvoke(
			System.Windows.Threading.DispatcherPriority.Input,
			new Action(() =>
			{
				_passwordLength.Focus();
				_passwordLength.CaretIndex = _passwordLength.Text.Length;
			}));
	}

	private void Save_Click(object sender, RoutedEventArgs e)
	{
		if (!int.TryParse(_passwordLength.Text.Trim(), out int length) || length < 4 || length > 40)
		{
			ShowError("Password length must be between 4 and 40");
			_passwordLength.Focus();
			return;
		}
		if (!int.TryParse(_lockTimeout.Text.Trim(), out int lockTimeout) || lockTimeout < 1 || lockTimeout > 1440)
		{
			ShowError("Lock timeout must be between 1 and 1440 minutes.");
			_lockTimeout.Focus();
			_lockTimeout.CaretIndex = _lockTimeout.Text.Length;
			return;
		}

		string newPassword = _showPassword ? _visibleNewPassword.Text : _newPassword.Password;
		if (!string.IsNullOrEmpty(newPassword))
		{
			if (newPassword.Length < 4)
			{
				ShowError("The new vault password must be at least 4 characters");
				return;
			}
			if (newPassword != _confirmation.Password)
			{
				ShowError("The new passwords do not match");
				_confirmation.Focus();
				return;
			}
			NewVaultPassword = newPassword;
		}

		PasswordGeneratorSettings.DefaultLength = length;
		LockTimeoutSettings.Minutes = lockTimeout;
		DialogResult = true;
	}

	private void TogglePasswordVisibility(Button button)
	{
		_showPassword = !_showPassword;
		_syncingPassword = true;
		if (_showPassword)
		{
			_visibleNewPassword.Text = _newPassword.Password;
			_newPassword.Visibility = Visibility.Collapsed;
			_visibleNewPassword.Visibility = Visibility.Visible;
			_visibleNewPassword.Focus();
			_visibleNewPassword.CaretIndex = _visibleNewPassword.Text.Length;
			button.Content = "\uE7B3";
			button.ToolTip = "Hide password";
			System.Windows.Automation.AutomationProperties.SetName(button, "Hide password");
		}
		else
		{
			_newPassword.Password = _visibleNewPassword.Text;
			_visibleNewPassword.Visibility = Visibility.Collapsed;
			_newPassword.Visibility = Visibility.Visible;
			_newPassword.Focus();
			button.Content = "\uE890";
			button.ToolTip = "Show password";
			System.Windows.Automation.AutomationProperties.SetName(button, "Show password");
		}
		_syncingPassword = false;
	}

	private void SyncPasswordField()
	{
		if (_syncingPassword)
		{
			return;
		}
		_syncingPassword = true;
		if (_showPassword)
		{
			_newPassword.Password = _visibleNewPassword.Text;
		}
		else
		{
			_visibleNewPassword.Text = _newPassword.Password;
		}
		_syncingPassword = false;
	}

	private static void AddFieldRow(Grid grid, int row, string labelText, FrameworkElement field)
	{
		TextBlock label = new TextBlock
		{
			Text = labelText,
			Foreground = Brush("#334139"),
			FontSize = 11.0,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 6.0, 16.0, 6.0)
		};
		Grid.SetRow(label, row);
		grid.Children.Add(label);
		Grid.SetRow(field, row);
		Grid.SetColumn(field, 1);
		field.Margin = new Thickness(0.0, 6.0, 0.0, 6.0);
		grid.Children.Add(field);
	}

	private void ShowError(string message)
	{
		_error.Text = message;
		_error.Visibility = Visibility.Visible;
	}

	private static SolidColorBrush Brush(string color)
	{
		return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
	}
}
