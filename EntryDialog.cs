using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Keepus;

public sealed class EntryDialog : Window
{
	private readonly TextBox _name = new TextBox();

	private readonly TextBox _username = new TextBox();

	private readonly TextBox _website = new TextBox();

	private readonly PasswordBox _password = new PasswordBox();

	private readonly TextBox _notes = new TextBox();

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
		Background = Brushes.White;
		FontFamily = new FontFamily("Segoe UI");
		_name.Text = entry?.Name ?? "";
		_username.Text = entry?.Username ?? "";
		_website.Text = entry?.Website ?? "";
		_password.Password = GeneratedPassword ?? entry?.Password ?? "";
		_notes.Text = entry?.Notes ?? "";
		_notes.AcceptsReturn = true;
		_notes.TextWrapping = TextWrapping.Wrap;
		_notes.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		_notes.Height = 75.0;
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(30.0)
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
			MinWidth = 85.0,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		};
		button.Click += (object _, RoutedEventArgs _) =>
		{
			DialogResult = false;
			Close();
		};
		Button button2 = new Button
		{
			Content = ((entry == null) ? "Save password  ↗" : "Save changes  ↗"),
			MinWidth = 130.0,
			Background = Brush("#245C48"),
			Foreground = Brushes.White,
			BorderBrush = Brush("#245C48"),
			FontWeight = FontWeights.SemiBold
		};
		button2.Click += Save_Click;
		stackPanel.Children.Add(button);
		stackPanel.Children.Add(button2);
		DockPanel.SetDock(stackPanel, Dock.Bottom);
		dockPanel.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel();
		AddField(stackPanel2, "Name", _name);
		AddField(stackPanel2, "Username or email", _username);
		AddField(stackPanel2, "Website", _website);
		AddField(stackPanel2, "Password", _password);
		AddField(stackPanel2, "Notes  ·  OPTIONAL", _notes);
		dockPanel.Children.Add(new ScrollViewer
		{
			Content = stackPanel2,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		});
		Content = dockPanel;
		Loaded += (object _, RoutedEventArgs _) =>
		{
			_name.Focus();
		};
	}

	private void Save_Click(object sender, RoutedEventArgs e)
	{
		if (string.IsNullOrWhiteSpace(_name.Text))
		{
			MessageBox.Show(this, "Enter a name for this login.", "Name required", MessageBoxButton.OK, MessageBoxImage.Asterisk);
			_name.Focus();
			return;
		}
		if (string.IsNullOrEmpty(_password.Password))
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
			Password = _password.Password,
			Notes = _notes.Text.Trim(),
			Folder = _folder,
			UpdatedAt = DateTime.Now
		};
		DialogResult = true;
		Close();
	}

	private static void AddField(Panel panel, string label, Control control)
	{
		panel.Children.Add(Label(label));
		if (control is TextBox textBox)
		{
			textBox.Padding = new Thickness(10.0, 8.0, 10.0, 8.0);
			textBox.BorderBrush = Brush("#DFE5DC");
			textBox.BorderThickness = new Thickness(1.0);
			textBox.Background = Brush("#FCFDFA");
			textBox.FontSize = 12.0;
		}
		if (control is PasswordBox passwordBox)
		{
			passwordBox.Padding = new Thickness(10.0, 8.0, 10.0, 8.0);
			passwordBox.BorderBrush = Brush("#DFE5DC");
			passwordBox.BorderThickness = new Thickness(1.0);
			passwordBox.Background = Brush("#FCFDFA");
			passwordBox.FontSize = 12.0;
		}
		panel.Children.Add(control);
	}

	private static TextBlock Label(string text, bool eyebrow = false)
	{
		return new TextBlock
		{
			Text = text,
			Foreground = Brush(eyebrow ? "#86948A" : "#334139"),
			FontSize = (eyebrow ? 10 : 11),
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 12.0, 0.0, 6.0)
		};
	}

	private static SolidColorBrush Brush(string color)
	{
		return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
	}
}
