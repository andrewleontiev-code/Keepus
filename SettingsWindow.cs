using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Keepus;

public sealed class SettingsWindow : Window
{
	private readonly ComboBox _theme = new ComboBox
	{
		HorizontalAlignment = HorizontalAlignment.Stretch,
		Height = 34.0,
		Background = ThemeManagerBrush("FieldBrush"),
		Foreground = ThemeManagerBrush("InkBrush"),
		BorderBrush = ThemeManagerBrush("LineBrush"),
		SelectedIndex = ThemeSettings.Current == AppTheme.Black ? 1 : 0
	};

	private readonly TextBox _passwordLength = new TextBox
	{
		Text = PasswordGeneratorSettings.DefaultLength.ToString(),
		Width = 40.0,
		Height = 34.0,
		HorizontalAlignment = HorizontalAlignment.Left,
		HorizontalContentAlignment = HorizontalAlignment.Left,
		Padding = new Thickness(8.0, 6.0, 8.0, 6.0),
		Background = ThemeManagerBrush("FieldBrush"),
		Foreground = ThemeManagerBrush("InkBrush"),
		BorderBrush = ThemeManagerBrush("LineBrush")
	};

	private readonly TextBox _useCredentialsShortcut = new TextBox
	{
		Text = UseCredentialsSettings.Shortcut,
		Height = 34.0,
		HorizontalAlignment = HorizontalAlignment.Left,
		Width = 140.0,
		IsReadOnly = false,
		Padding = new Thickness(8.0, 6.0, 8.0, 6.0),
		Background = ThemeManagerBrush("FieldBrush"),
		Foreground = ThemeManagerBrush("InkBrush"),
		BorderBrush = ThemeManagerBrush("LineBrush")
	};

	private readonly TextBox _autoTypeShortcut = new TextBox
	{
		Text = AutoTypeSettings.Shortcut,
		Height = 34.0,
		HorizontalAlignment = HorizontalAlignment.Left,
		Width = 140.0,
		IsReadOnly = false,
		Padding = new Thickness(8.0, 6.0, 8.0, 6.0),
		Background = ThemeManagerBrush("FieldBrush"),
		Foreground = ThemeManagerBrush("InkBrush"),
		BorderBrush = ThemeManagerBrush("LineBrush")
	};

	private readonly TextBox _lockTimeout = new TextBox
	{
		Text = LockTimeoutSettings.Minutes.ToString(),
		Width = 40.0,
		Height = 34.0,
		HorizontalAlignment = HorizontalAlignment.Left,
		HorizontalContentAlignment = HorizontalAlignment.Left,
		Padding = new Thickness(8.0, 6.0, 8.0, 6.0),
		Background = ThemeManagerBrush("FieldBrush"),
		Foreground = ThemeManagerBrush("InkBrush"),
		BorderBrush = ThemeManagerBrush("LineBrush")
	};

	private readonly PasswordBox _newPassword = new PasswordBox
	{
		Height = 34.0,
		Padding = new Thickness(8.0, 6.0, 32.0, 6.0),
		Background = ThemeManagerBrush("FieldBrush"),
		Foreground = ThemeManagerBrush("InkBrush"),
		BorderBrush = ThemeManagerBrush("LineBrush")
	};

	private readonly TextBox _visibleNewPassword = new TextBox
	{
		Height = 34.0,
		Padding = new Thickness(8.0, 6.0, 32.0, 6.0),
		Visibility = Visibility.Collapsed,
		Background = ThemeManagerBrush("FieldBrush"),
		Foreground = ThemeManagerBrush("InkBrush"),
		BorderBrush = ThemeManagerBrush("LineBrush")
	};

	private readonly PasswordBox _confirmation = new PasswordBox
	{
		Height = 34.0,
		Padding = new Thickness(8.0, 6.0, 8.0, 6.0),
		Background = ThemeManagerBrush("FieldBrush"),
		Foreground = ThemeManagerBrush("InkBrush"),
		BorderBrush = ThemeManagerBrush("LineBrush")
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
		Height = 520.0;
		MinHeight = 520.0;
		MinWidth = 500.0;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		ResizeMode = ResizeMode.NoResize;
		Background = ThemeManagerBrush("PanelBrush");
		Foreground = ThemeManagerBrush("InkBrush");
		FontFamily = new FontFamily("Segoe UI");
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(28.0)
		};
		StackPanel actions = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 24.0, 0.0, 0.0)
		};
		Button cancelButton = new Button
		{
			Content = "Cancel",
			IsCancel = true,
			MinWidth = 84.0,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0),
			Background = ThemeManagerBrush("DialogCancelBrush"),
			Foreground = ThemeManagerBrush("DialogCancelTextBrush"),
			BorderBrush = ThemeManagerBrush("DialogCancelBorderBrush")
		};
		Button saveButton = new Button
		{
			Content = "Save",
			MinWidth = 84.0,
			IsDefault = true,
			Background = ThemeManagerBrush("DialogPrimaryBrush"),
			Foreground = ThemeManagerBrush("DialogPrimaryTextBrush"),
			BorderBrush = ThemeManagerBrush("DialogPrimaryBorderBrush"),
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
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

		_theme.Items.Clear();
		_theme.Template = SettingsComboBoxTemplate();
		_theme.Items.Add("Default");
		_theme.Items.Add("Dark");
		_theme.SelectedIndex = ThemeSettings.Current == AppTheme.Black ? 1 : 0;
		AddFieldRow(form, 0, "Interface theme", _theme);
		AddFieldRow(form, 1, "Generator password length", _passwordLength);
		AddFieldRow(form, 2, "Lock timeout (minutes)", _lockTimeout);
		AddFieldRow(form, 3, "Use username and password", _useCredentialsShortcut);
		AddFieldRow(form, 4, "Use autotype", _autoTypeShortcut);
		Button revealButton = new Button
		{
			Content = "\uE890",
			Style = ThemeManagerBrush("FieldBrush") == ThemeManagerBrush("FieldBrush")
				? Application.Current.TryFindResource("DetailActionButton") as Style
				: Application.Current.TryFindResource("DetailActionButton") as Style,
			FontFamily = new FontFamily("Segoe MDL2 Assets"),
			Width = 28.0,
			Height = 28.0,
			Padding = new Thickness(0.0),
			BorderThickness = new Thickness(0.0),
			Background = Brushes.Transparent,
			ToolTip = "Show password"
		};
		System.Windows.Automation.AutomationProperties.SetName(revealButton, "Show password");
		revealButton.Click += (object _, RoutedEventArgs _) => TogglePasswordVisibility(revealButton);
		Grid passwordField = new Grid();
		passwordField.Height = 34.0;
		Grid passwordInputs = new Grid();
		passwordInputs.Children.Add(_newPassword);
		passwordInputs.Children.Add(_visibleNewPassword);
		passwordField.Children.Add(passwordInputs);
		Grid.SetColumn(revealButton, 0);
		revealButton.HorizontalAlignment = HorizontalAlignment.Right;
		revealButton.VerticalAlignment = VerticalAlignment.Center;
		revealButton.Margin = new Thickness(0.0, 0.0, 2.0, 0.0);
		passwordField.Children.Add(revealButton);
		AddFieldRow(form, 5, "Change current vault password", passwordField);
		Grid confirmationField = new Grid();
		confirmationField.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		confirmationField.Children.Add(_confirmation);
		AddFieldRow(form, 6, "Confirm new vault password", confirmationField);
		Grid.SetColumn(_error, 1);
		Grid.SetRow(_error, 7);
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
		AttachShortcutCapture(_useCredentialsShortcut);
		AttachShortcutCapture(_autoTypeShortcut);
		Loaded += (object _, RoutedEventArgs _) => Dispatcher.BeginInvoke(
			System.Windows.Threading.DispatcherPriority.Input,
			new Action(() =>
			{
				_passwordLength.Focus();
				_passwordLength.CaretIndex = _passwordLength.Text.Length;
			}));
	}

	private void AttachShortcutCapture(TextBox textBox)
	{
		textBox.PreviewKeyDown += Shortcut_PreviewKeyDown;
		textBox.MouseDown += (object sender, System.Windows.Input.MouseButtonEventArgs _) =>
		{
			TextBox field = (TextBox)sender;
			field.Focus();
			field.SelectAll();
		};
	}

	private void Shortcut_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
	{
		TextBox field = (TextBox)sender;
		e.Handled = true;
		System.Windows.Input.Key key = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key;
		if (key == System.Windows.Input.Key.Escape)
		{
			field.Text = ReferenceEquals(field, _useCredentialsShortcut)
				? UseCredentialsSettings.DefaultShortcut
				: AutoTypeSettings.DefaultShortcut;
			return;
		}
		if (key == System.Windows.Input.Key.LeftCtrl || key == System.Windows.Input.Key.RightCtrl ||
			key == System.Windows.Input.Key.LeftAlt || key == System.Windows.Input.Key.RightAlt ||
			key == System.Windows.Input.Key.LeftShift || key == System.Windows.Input.Key.RightShift ||
			key == System.Windows.Input.Key.LWin || key == System.Windows.Input.Key.RWin)
		{
			return;
		}
		System.Collections.Generic.List<string> parts = new System.Collections.Generic.List<string>();
		System.Windows.Input.ModifierKeys modifiers = e.KeyboardDevice.Modifiers;
		if ((modifiers & System.Windows.Input.ModifierKeys.Control) != 0) parts.Add("Ctrl");
		if ((modifiers & System.Windows.Input.ModifierKeys.Alt) != 0) parts.Add("Alt");
		if ((modifiers & System.Windows.Input.ModifierKeys.Shift) != 0) parts.Add("Shift");
		if ((modifiers & System.Windows.Input.ModifierKeys.Windows) != 0) parts.Add("Win");
		if (parts.Count == 0)
		{
			return;
		}
		string keyName = key.ToString();
		if (keyName.StartsWith("D") && keyName.Length == 2) keyName = keyName[1].ToString();
		parts.Add(keyName.Length == 1 ? keyName.ToUpperInvariant() : keyName);
		field.Text = string.Join("+", parts);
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

		if (!GlobalShortcutManager.TryParse(_useCredentialsShortcut.Text, out _, out _))
		{
			ShowError("Use a shortcut with a modifier, for example Ctrl+Alt+A.");
			_useCredentialsShortcut.Focus();
			return;
		}
		if (!GlobalShortcutManager.TryParse(_autoTypeShortcut.Text, out uint autoTypeModifiers, out uint autoTypeKey))
		{
			ShowError("Use a shortcut with a modifier, for example Ctrl+Alt+T.");
			_autoTypeShortcut.Focus();
			return;
		}
		GlobalShortcutManager.TryParse(_useCredentialsShortcut.Text, out uint credentialsModifiers, out uint credentialsKey);
		if (credentialsModifiers == autoTypeModifiers && credentialsKey == autoTypeKey)
		{
			ShowError("Use different shortcuts for username and password and autotype.");
			_autoTypeShortcut.Focus();
			return;
		}
		PasswordGeneratorSettings.DefaultLength = length;
		UseCredentialsSettings.Shortcut = _useCredentialsShortcut.Text.Trim();
		AutoTypeSettings.Shortcut = _autoTypeShortcut.Text.Trim();
		LockTimeoutSettings.Minutes = lockTimeout;
		ThemeSettings.Current = _theme.SelectedIndex == 1
			? AppTheme.Black
			: AppTheme.Default;
		ThemeManager.Apply(ThemeSettings.Current);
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

	private static ControlTemplate SettingsComboBoxTemplate()
	{
		FrameworkElementFactory toggle = new FrameworkElementFactory(typeof(System.Windows.Controls.Primitives.ToggleButton));
		if (ThemeSettings.Current == AppTheme.Black)
		{
			toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.BackgroundProperty, ThemeManagerBrush("FieldBrush"));
			toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.ForegroundProperty, ThemeManagerBrush("InkBrush"));
			toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.BorderBrushProperty, ThemeManagerBrush("LineBrush"));
		}
		else
		{
			toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.BackgroundProperty, ThemeManagerBrush("FieldBrush"));
		}
		toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.ForegroundProperty, ThemeManagerBrush("InkBrush"));
		toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.BorderBrushProperty, ThemeManagerBrush("LineBrush"));
		toggle.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, new System.Windows.Data.Binding("IsDropDownOpen")
		{
			RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(ComboBox), 1),
			Mode = System.Windows.Data.BindingMode.TwoWay
		});
		toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.FocusableProperty, false);
		FrameworkElementFactory toggleBorder = new FrameworkElementFactory(typeof(Border));
		toggleBorder.SetValue(Border.NameProperty, "ToggleBorder");
		toggleBorder.SetValue(Border.BackgroundProperty, ThemeManagerBrush("FieldBrush"));
		toggleBorder.SetValue(Border.BorderBrushProperty, ThemeManagerBrush("LineBrush"));
		toggleBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1.0));
		FrameworkElementFactory toggleTemplateGrid = new FrameworkElementFactory(typeof(Grid));
		toggleTemplateGrid.AppendChild(toggleBorder);
		ControlTemplate toggleTemplate = new ControlTemplate(typeof(System.Windows.Controls.Primitives.ToggleButton));
		toggleTemplate.VisualTree = toggleTemplateGrid;
		FrameworkElementFactory toggleTemplateFactory = new FrameworkElementFactory(typeof(System.Windows.Controls.Primitives.ToggleButton));
		toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.TemplateProperty, toggleTemplate);

		FrameworkElementFactory text = new FrameworkElementFactory(typeof(ContentPresenter));
		text.SetValue(ContentPresenter.MarginProperty, new Thickness(8.0, 6.0, 28.0, 6.0));
		text.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
		text.SetBinding(ContentPresenter.ContentProperty, new System.Windows.Data.Binding("SelectionBoxItem")
		{
			RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(ComboBox), 1)
		});
		text.SetBinding(System.Windows.Documents.TextElement.ForegroundProperty, new System.Windows.Data.Binding("Foreground")
		{
			RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(ComboBox), 1)
		});

		FrameworkElementFactory arrow = new FrameworkElementFactory(typeof(TextBlock));
		arrow.SetValue(TextBlock.TextProperty, "\uE70D");
		arrow.SetValue(TextBlock.FontFamilyProperty, new FontFamily("Segoe MDL2 Assets"));
		arrow.SetValue(TextBlock.FontSizeProperty, 10.0);
		arrow.SetValue(TextBlock.ForegroundProperty, ThemeManagerBrush("MutedBrush"));
		arrow.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Right);
		arrow.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
		arrow.SetValue(TextBlock.MarginProperty, new Thickness(0.0, 0.0, 10.0, 0.0));
		arrow.SetValue(TextBlock.IsHitTestVisibleProperty, false);

		FrameworkElementFactory popupBorder = new FrameworkElementFactory(typeof(Border));
		popupBorder.SetValue(Border.BackgroundProperty, ThemeManagerBrush("FieldBrush"));
		popupBorder.SetValue(Border.BorderBrushProperty, ThemeManagerBrush("LineBrush"));
		popupBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1.0));
		FrameworkElementFactory items = new FrameworkElementFactory(typeof(StackPanel));
		items.SetValue(StackPanel.IsItemsHostProperty, true);
		popupBorder.AppendChild(items);

		FrameworkElementFactory popup = new FrameworkElementFactory(typeof(System.Windows.Controls.Primitives.Popup));
		popup.SetValue(System.Windows.Controls.Primitives.Popup.PlacementProperty, System.Windows.Controls.Primitives.PlacementMode.Bottom);
		popup.SetValue(System.Windows.Controls.Primitives.Popup.AllowsTransparencyProperty, true);
		popup.SetBinding(System.Windows.Controls.Primitives.Popup.IsOpenProperty, new System.Windows.Data.Binding("IsDropDownOpen")
		{
			RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(ComboBox), 1)
		});
		popup.AppendChild(popupBorder);

		FrameworkElementFactory grid = new FrameworkElementFactory(typeof(Grid));
		grid.AppendChild(toggle);
		grid.AppendChild(text);
		grid.AppendChild(arrow);
		grid.AppendChild(popup);

		return new ControlTemplate(typeof(ComboBox)) { VisualTree = grid };
	}

	private static void AddFieldRow(Grid grid, int row, string labelText, FrameworkElement field)
	{
		TextBlock label = new TextBlock
		{
			Text = labelText,
			Foreground = ThemeManagerBrush("MutedBrush"),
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

	private static SolidColorBrush ThemeManagerBrush(string key)
	{
		return Application.Current.TryFindResource(key) as SolidColorBrush ?? Brush("#FFFFFF");
	}
}
