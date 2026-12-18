using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;
using Microsoft.Win32;

namespace Keepus;

public sealed class EntryDialog : Window
{
	private readonly TextBox _name = new TextBox();

	private readonly TextBox _username = new TextBox();

	private readonly TextBox _website = new TextBox();

	private readonly PasswordBox _password = new PasswordBox();
	private readonly TextBox _visiblePassword = new TextBox();
	private bool _showPassword;
	private bool _syncingPassword;

	private readonly TextBox _notes = new TextBox();
	private readonly ListBox _attachments = new ListBox();
	private readonly List<PasswordAttachment> _attachmentData = new List<PasswordAttachment>();

	private readonly string _folder;

	private readonly string _id;

	private readonly string _keepassId;

	public PasswordEntry? Result { get; private set; }

	public string? GeneratedPassword { get; set; }

	public EntryDialog(PasswordEntry? entry = null, string? folder = null)
	{
		_folder = entry?.Folder ?? folder ?? "";
		_id = entry?.Id ?? Guid.NewGuid().ToString("N");
		_keepassId = entry?.KeePassId ?? "";
		Title = ((entry == null) ? "Add a password" : "Edit password");
		Width = 530.0;
		Height = 620.0;
		MinWidth = 460.0;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		ResizeMode = ResizeMode.CanResizeWithGrip;
		Background = ThemeManager.Brush("PanelBrush");
		FontFamily = new FontFamily("Segoe UI");
		_name.Text = entry?.Name ?? "";
		_username.Text = entry?.Username ?? "";
		_website.Text = entry?.Website ?? "";
		_password.Password = GeneratedPassword ?? entry?.Password ?? "";
		_visiblePassword.Text = _password.Password;
		_visiblePassword.Visibility = Visibility.Collapsed;
		_notes.Text = entry?.Notes ?? "";
		_notes.AcceptsReturn = true;
		_notes.TextWrapping = TextWrapping.Wrap;
		_notes.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		_notes.Height = 75.0;
		if (entry != null)
		{
			_attachmentData.AddRange(entry.Attachments.Select(attachment => new PasswordAttachment
			{
				Name = attachment.Name,
				Data = attachment.Data.ToArray(),
				IsProtected = attachment.IsProtected
			}));
		}
		_attachments.ItemsSource = _attachmentData.Select(attachment => attachment.Name).ToList();
		ThemePalette palette = new ThemePalette();
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(28.0)
		};
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 20.0, 0.0, 0.0)
		};
		Button button = new Button
		{
			Content = "Cancel",
			MinWidth = 84.0,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0),
			Background = ThemeManager.Brush("DialogCancelBrush"),
			Foreground = ThemeManager.Brush("DialogCancelTextBrush"),
			BorderBrush = ThemeManager.Brush("DialogCancelBorderBrush")
		};
		button.Click += (object _, RoutedEventArgs _) =>
		{
			DialogResult = false;
			Close();
		};
		Button button2 = new Button
		{
			Content = ((entry == null) ? "Save password" : "Save changes"),
			MinWidth = 84.0,
			Background = ThemeManager.Brush("DialogPrimaryBrush"),
			Foreground = ThemeManager.Brush("DialogPrimaryTextBrush"),
			BorderBrush = ThemeManager.Brush("DialogPrimaryBorderBrush"),
			FontWeight = FontWeights.SemiBold
		};
		button2.Click += Save_Click;
		stackPanel.Children.Add(button);
		stackPanel.Children.Add(button2);
		DockPanel.SetDock(stackPanel, Dock.Bottom);
		dockPanel.Children.Add(stackPanel);
		Grid form = new Grid();
		form.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190.0) });
		form.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		AddDialogField(form, 0, "Name", _name, palette);
		AddDialogField(form, 1, "Username or email", _username, palette);
		AddDialogField(form, 2, "Website", _website, palette);
		Grid passwordField = new Grid { Height = 34.0 };
		_password.Height = 34.0;
		_password.Padding = new Thickness(8.0, 6.0, 32.0, 6.0);
		_password.Background = palette.Field;
		_password.Foreground = palette.Text;
		_password.BorderBrush = palette.Border;
		_visiblePassword.Height = 34.0;
		_visiblePassword.Padding = new Thickness(8.0, 6.0, 32.0, 6.0);
		_visiblePassword.Background = palette.Field;
		_visiblePassword.Foreground = palette.Text;
		_visiblePassword.BorderBrush = palette.Border;
		passwordField.Children.Add(_password);
		passwordField.Children.Add(_visiblePassword);
		Button revealPasswordButton = new Button
		{
			Content = "\uE890",
			Style = Application.Current.TryFindResource("DetailActionButton") as Style,
			Width = 28.0,
			Height = 28.0,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 2.0, 0.0),
			ToolTip = "Show password"
		};
		revealPasswordButton.Click += (object _, RoutedEventArgs _) => TogglePasswordVisibility(revealPasswordButton);
		passwordField.Children.Add(revealPasswordButton);
		_password.PasswordChanged += (object _, RoutedEventArgs _) => SyncPasswordField();
		_visiblePassword.TextChanged += (object _, TextChangedEventArgs _) => SyncPasswordField();
		AddDialogField(form, 3, "Password", passwordField, palette);
		AddDialogField(form, 4, "Notes", _notes, palette);
		Grid.SetColumn(_attachments, 1);
		Grid.SetRow(_attachments, 5);
		_attachments.Height = 75.0;
		_attachments.Background = palette.Field;
		_attachments.BorderBrush = palette.Border;
		_attachments.Foreground = palette.Text;
		TextBlock attachmentLabel = new TextBlock
		{
			Text = "Attachments",
			Foreground = palette.MutedText,
			FontSize = 11.0,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 6.0, 16.0, 6.0)
		};
		Grid.SetRow(attachmentLabel, 5);
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.Children.Add(attachmentLabel);
		form.Children.Add(_attachments);
		DockPanel attachmentActions = new DockPanel
		{
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		};
		Button removeAttachment = new Button { Content = "Remove", HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 78.0, Background = palette.Field, Foreground = palette.Text, BorderBrush = palette.Border };
		removeAttachment.Click += RemoveAttachment_Click;
		Button addAttachment = new Button { Content = "Add attachment", HorizontalAlignment = HorizontalAlignment.Right, MinWidth = 110.0, Background = palette.Field, Foreground = palette.Text, BorderBrush = palette.Border };
		addAttachment.Click += AddAttachment_Click;
		attachmentActions.Children.Add(removeAttachment);
		attachmentActions.Children.Add(addAttachment);
		Grid.SetColumn(attachmentActions, 1);
		Grid.SetRow(attachmentActions, 6);
		form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		form.Children.Add(attachmentActions);
		dockPanel.Children.Add(new ScrollViewer
		{
			Content = form,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		});
		Content = dockPanel;
		Loaded += (object _, RoutedEventArgs _) =>
		{
			_name.Focus();
		};
	}

	private void AddAttachment_Click(object sender, RoutedEventArgs e)
	{
		OpenFileDialog dialog = new OpenFileDialog
		{
			Title = "Attach file",
			CheckFileExists = true,
			Multiselect = true
		};
		if (dialog.ShowDialog(this) != true)
		{
			return;
		}
		foreach (string fileName in dialog.FileNames)
		{
			try
			{
				string attachmentName = System.IO.Path.GetFileName(fileName);
				if (_attachmentData.Any(attachment => string.Equals(attachment.Name, attachmentName, StringComparison.OrdinalIgnoreCase)))
				{
					continue;
				}
				_attachmentData.Add(new PasswordAttachment
				{
					Name = attachmentName,
					Data = System.IO.File.ReadAllBytes(fileName),
					IsProtected = true
				});
			}
			catch (Exception exception)
			{
				MessageBox.Show(this, exception.Message, "Could not attach file", MessageBoxButton.OK, MessageBoxImage.Warning);
			}
		}
		_attachments.ItemsSource = _attachmentData.Select(attachment => attachment.Name).ToList();
	}

	private void RemoveAttachment_Click(object sender, RoutedEventArgs e)
	{
		string? selectedName = _attachments.SelectedItem as string;
		if (selectedName == null)
		{
			return;
		}
		PasswordAttachment? attachment = _attachmentData.FirstOrDefault(item => string.Equals(item.Name, selectedName, StringComparison.OrdinalIgnoreCase));
		if (attachment != null)
		{
			_attachmentData.Remove(attachment);
			_attachments.ItemsSource = _attachmentData.Select(item => item.Name).ToList();
		}
	}

	private void TogglePasswordVisibility(Button button)
	{
		_showPassword = !_showPassword;
		_syncingPassword = true;
		if (_showPassword)
		{
			_visiblePassword.Text = _password.Password;
			_password.Visibility = Visibility.Collapsed;
			_visiblePassword.Visibility = Visibility.Visible;
			_visiblePassword.Focus();
			_visiblePassword.CaretIndex = _visiblePassword.Text.Length;
			button.Content = "\uE7B3";
			button.ToolTip = "Hide password";
		}
		else
		{
			_password.Password = _visiblePassword.Text;
			_visiblePassword.Visibility = Visibility.Collapsed;
			_password.Visibility = Visibility.Visible;
			_password.Focus();
			button.Content = "\uE890";
			button.ToolTip = "Show password";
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
			_password.Password = _visiblePassword.Text;
		}
		else
		{
			_visiblePassword.Text = _password.Password;
		}
		_syncingPassword = false;
	}

	private void Save_Click(object sender, RoutedEventArgs e)
	{
		if (string.IsNullOrWhiteSpace(_name.Text))
		{
			MessageBox.Show(this, "Enter a name for this login.", "Name required", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			_name.Focus();
			return;
		}
		string password = _showPassword ? _visiblePassword.Text : _password.Password;
		if (string.IsNullOrEmpty(password))
		{
			MessageBox.Show(this, "Enter a password for this login.", "Password required", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			_password.Focus();
			return;
		}
		Result = new PasswordEntry
		{
			Id = _id,
			KeePassId = _keepassId,
			Name = _name.Text.Trim(),
			Username = _username.Text.Trim(),
			Website = _website.Text.Trim(),
			Password = password,
			Notes = _notes.Text.Trim(),
			Attachments = _attachmentData.Select(attachment => new PasswordAttachment
			{
				Name = attachment.Name,
				Data = attachment.Data.ToArray(),
				IsProtected = true
			}).ToList(),
			Folder = _folder,
			UpdatedAt = DateTime.Now
		};
		DialogResult = true;
		Close();
	}

	private static void AddDialogField(Grid grid, int row, string label, FrameworkElement control, ThemePalette palette)
	{
		TextBlock labelBlock = new TextBlock
		{
			Text = label,
			Foreground = palette.MutedText,
			FontSize = 11.0,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 6.0, 16.0, 6.0)
		};
		Grid.SetRow(labelBlock, row);
		grid.Children.Add(labelBlock);
		Grid.SetRow(control, row);
		Grid.SetColumn(control, 1);
		control.Margin = new Thickness(0.0, 6.0, 0.0, 6.0);
		control.Height = control is TextBox ? (label.Contains("Notes") ? 75.0 : 34.0) : 34.0;
		if (control is Control styledControl)
		{
			styledControl.Padding = new Thickness(8.0, 6.0, 8.0, 6.0);
			styledControl.BorderBrush = palette.Border;
			styledControl.BorderThickness = new Thickness(1.0);
			styledControl.Background = palette.Field;
			styledControl.Foreground = palette.Text;
		}
		grid.Children.Add(control);
	}

	private static SolidColorBrush Brush(string color)
	{
		return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
	}
}
