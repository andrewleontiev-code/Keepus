using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Keepus;

public sealed class AutoTypeEntryDialog : Window
{
	private readonly TextBox _name = new TextBox();
	private readonly TextBox _key = new TextBox { IsReadOnly = true };
	private readonly TextBox _autoType = new TextBox
	{
		AcceptsReturn = true,
		TextWrapping = TextWrapping.Wrap,
		VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
		ToolTip = "Text to type when this key is pressed"
	};
	private readonly IReadOnlyCollection<PasswordEntry> _entries;
	private readonly string _id;
	private readonly string _keepassId;
	private readonly string _folder;

	public PasswordEntry? Result { get; private set; }

	public AutoTypeEntryDialog(IReadOnlyCollection<PasswordEntry> entries, PasswordEntry? entry = null)
	{
		_entries = entries;
		_id = entry?.Id ?? Guid.NewGuid().ToString("N");
		_keepassId = entry?.KeePassId ?? "";
		_folder = entry?.Folder ?? "";
		Title = entry == null ? "Add an autotype entry" : "Edit autotype entry";
		Width = 540.0;
		Height = 440.0;
		MinWidth = 460.0;
		MinHeight = 400.0;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		ResizeMode = ResizeMode.CanResizeWithGrip;
		Background = ThemeManager.Brush("PanelBrush");
		FontFamily = new FontFamily("Segoe UI");

		_name.Text = entry?.Name ?? "";
		_key.Text = entry?.Username ?? "";
		_key.ToolTip = "Click here, then press one key or key combination";
		_autoType.Text = entry?.Password ?? "";
		StyleField(_name);
		StyleField(_key);
		StyleField(_autoType);
		_autoType.Height = 160.0;
		_key.PreviewKeyDown += Key_PreviewKeyDown;
		_key.MouseDown += (object sender, MouseButtonEventArgs _) =>
		{
			_key.Focus();
			_key.SelectAll();
		};

		DockPanel dock = new DockPanel { Margin = new Thickness(28.0) };
		StackPanel actions = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 20.0, 0.0, 0.0)
		};
		Button cancel = new Button
		{
			Content = "Cancel",
			IsCancel = true,
			MinWidth = 84.0,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0),
			Background = ThemeManager.Brush("DialogCancelBrush"),
			Foreground = ThemeManager.Brush("DialogCancelTextBrush"),
			BorderBrush = ThemeManager.Brush("DialogCancelBorderBrush")
		};
		Button save = new Button
		{
			Content = entry == null ? "Save autotype" : "Save changes",
			MinWidth = 100.0,
			IsDefault = true,
			Background = ThemeManager.Brush("DialogPrimaryBrush"),
			Foreground = ThemeManager.Brush("DialogPrimaryTextBrush"),
			BorderBrush = ThemeManager.Brush("DialogPrimaryBorderBrush"),
			FontWeight = FontWeights.SemiBold
		};
		save.Click += Save_Click;
		actions.Children.Add(cancel);
		actions.Children.Add(save);
		DockPanel.SetDock(actions, Dock.Bottom);
		dock.Children.Add(actions);

		Grid form = new Grid();
		form.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130.0) });
		form.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		for (int index = 0; index < 3; index++)
		{
			form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		}
		AddField(form, 0, "Name", _name);
		AddField(form, 1, "Key", _key);
		AddField(form, 2, "Autotype", _autoType);
		dock.Children.Add(new ScrollViewer
		{
			Content = form,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		});
		Content = dock;
		Loaded += (object _, RoutedEventArgs _) => _name.Focus();
	}

	private void Key_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		e.Handled = true;
		Key key = e.Key == Key.System ? e.SystemKey : e.Key;
		if (key == Key.Escape)
		{
			_key.Clear();
			return;
		}
		if (key == Key.LeftCtrl || key == Key.RightCtrl ||
			key == Key.LeftAlt || key == Key.RightAlt ||
			key == Key.LeftShift || key == Key.RightShift ||
			key == Key.LWin || key == Key.RWin)
		{
			return;
		}

		List<string> parts = new List<string>();
		ModifierKeys modifiers = e.KeyboardDevice.Modifiers;
		if ((modifiers & ModifierKeys.Control) != 0) parts.Add("Ctrl");
		if ((modifiers & ModifierKeys.Alt) != 0) parts.Add("Alt");
		if ((modifiers & ModifierKeys.Shift) != 0) parts.Add("Shift");
		if ((modifiers & ModifierKeys.Windows) != 0) parts.Add("Win");
		string keyName = key.ToString();
		if (keyName.StartsWith("D", StringComparison.Ordinal) && keyName.Length == 2 && char.IsDigit(keyName[1]))
		{
			keyName = keyName[1].ToString();
		}
		parts.Add(keyName.Length == 1 ? keyName.ToUpperInvariant() : keyName);
		_key.Text = string.Join("+", parts);
	}

	private void Save_Click(object sender, RoutedEventArgs e)
	{
		if (string.IsNullOrWhiteSpace(_name.Text))
		{
			ShowError("Enter a name for this autotype entry.", _name);
			return;
		}
		if (!GlobalShortcutManager.TryParseAutoTypeKey(_key.Text, out uint keyModifiers, out uint keyCode))
		{
			ShowError("Enter one key or key combination.", _key);
			return;
		}
		if (keyModifiers == 0 && keyCode == 0x1B)
		{
			ShowError("Escape is reserved to cancel autotype.", _key);
			return;
		}
		if (string.IsNullOrEmpty(_autoType.Text))
		{
			ShowError("Enter the text to type.", _autoType);
			return;
		}
		PasswordEntry? duplicate = _entries.FirstOrDefault(existing =>
			existing.IsAutoType &&
			!string.Equals(existing.Id, _id, StringComparison.Ordinal) &&
			GlobalShortcutManager.TryParseAutoTypeKey(existing.Username, out uint existingModifiers, out uint existingKey) &&
			existingModifiers == keyModifiers &&
			existingKey == keyCode);
		if (duplicate != null)
		{
			ShowError($"The key is already assigned to '{duplicate.Name}'.", _key);
			return;
		}

		Result = new PasswordEntry
		{
			Id = _id,
			KeePassId = _keepassId,
			IsAutoType = true,
			Name = _name.Text.Trim(),
			Username = _key.Text.Trim(),
			Password = _autoType.Text,
			Folder = _folder,
			UpdatedAt = DateTime.Now
		};
		DialogResult = true;
		Close();
	}

	private void ShowError(string message, Control control)
	{
		MessageBox.Show(this, message, "Autotype entry required", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		control.Focus();
	}

	private static void StyleField(Control control)
	{
		control.Height = 34.0;
		control.Margin = new Thickness(0.0, 6.0, 0.0, 6.0);
		control.Padding = new Thickness(8.0, 6.0, 8.0, 6.0);
		control.Background = ThemeManager.Brush("FieldBrush");
		control.Foreground = ThemeManager.Brush("InkBrush");
		control.BorderBrush = ThemeManager.Brush("LineBrush");
	}

	private static void AddField(Grid grid, int row, string label, FrameworkElement control)
	{
		TextBlock labelBlock = new TextBlock
		{
			Text = label,
			Foreground = ThemeManager.Brush("MutedBrush"),
			FontSize = 11.0,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 6.0, 16.0, 6.0)
		};
		Grid.SetRow(labelBlock, row);
		grid.Children.Add(labelBlock);
		Grid.SetRow(control, row);
		Grid.SetColumn(control, 1);
		grid.Children.Add(control);
	}
}
