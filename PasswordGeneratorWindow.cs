using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Keepus;

public sealed class PasswordGeneratorWindow : Window
{
	private readonly Button _usePasswordButton;

	private readonly TextBox _output = new TextBox
	{
		IsReadOnly = true,
		FontFamily = new FontFamily("Consolas"),
		FontSize = 14.0,
		TextWrapping = TextWrapping.Wrap,
		MinHeight = 48.0
	};

	private readonly Slider _length = new Slider
	{
		Minimum = 4.0,
		Maximum = 40.0,
		Value = PasswordGeneratorSettings.DefaultLength,
		TickFrequency = 1.0,
		IsSnapToTickEnabled = true
	};

	private readonly TextBlock _lengthLabel = new TextBlock
	{
		Text = PasswordGeneratorSettings.DefaultLength.ToString()
	};

	private readonly CheckBox _uppercase = new CheckBox
	{
		Content = "Uppercase",
		IsChecked = true,
		Margin = new Thickness(0.0, 0.0, 14.0, 0.0)
	};

	private readonly CheckBox _numbers = new CheckBox
	{
		Content = "Numbers",
		IsChecked = true,
		Margin = new Thickness(0.0, 0.0, 14.0, 0.0)
	};

	private readonly CheckBox _symbols = new CheckBox
	{
		Content = "Symbols",
		IsChecked = true
	};

	public string GeneratedPassword { get; private set; } = "";

	public PasswordGeneratorWindow(PasswordEntry? selectedEntry = null)
	{
		Title = "Password generator";
		Width = 465.0;
		Height = 390.0;
		MinWidth = 410.0;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		ResizeMode = ResizeMode.NoResize;
		Background = ThemeManager.Brush("PanelBrush");
		FontFamily = new FontFamily("Segoe UI");
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(28.0)
		};
		stackPanel.Children.Add(_output);
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(0.0, 18.0, 0.0, 0.0)
		};
		dockPanel.Children.Add(new TextBlock
		{
			Text = "Length",
			Foreground = Brush("#58665C"),
			FontSize = 11.0,
			FontWeight = FontWeights.SemiBold
		});
		DockPanel.SetDock(_lengthLabel, Dock.Right);
		dockPanel.Children.Add(_lengthLabel);
		stackPanel.Children.Add(dockPanel);
		stackPanel.Children.Add(_length);
		_length.ValueChanged += (object _, RoutedPropertyChangedEventArgs<double> _) =>
		{
			int value = (int)_length.Value;
			_lengthLabel.Text = value.ToString();
			PasswordGeneratorSettings.DefaultLength = value;
			Generate();
		};
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 13.0, 0.0, 0.0)
		};
		stackPanel2.Children.Add(_uppercase);
		stackPanel2.Children.Add(_numbers);
		stackPanel2.Children.Add(_symbols);
		stackPanel.Children.Add(stackPanel2);
		CheckBox[] array = new CheckBox[3] { _uppercase, _numbers, _symbols };
		for (int num = 0; num < array.Length; num++)
		{
			array[num].Checked += (object _, RoutedEventArgs _) =>
			{
				Generate();
			};
		}
		array = new CheckBox[3] { _uppercase, _numbers, _symbols };
		for (int num = 0; num < array.Length; num++)
		{
			array[num].Unchecked += (object _, RoutedEventArgs _) =>
			{
				Generate();
			};
		}
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 26.0, 0.0, 0.0)
		};
		Button button = new Button
		{
			Content = "↻  Generate",
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		};
		button.Click += (object _, RoutedEventArgs _) =>
		{
			Generate();
		};
		Button button2 = new Button
		{
			Content = "Copy",
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		};
		button2.Click += (object _, RoutedEventArgs _) =>
		{
			if (!string.IsNullOrEmpty(_output.Text))
			{
				Clipboard.SetText(_output.Text);
			}
		};
		_usePasswordButton = new Button
		{
			Content = "Use this password  ↗",
			Background = ThemeManager.Brush("DialogPrimaryBrush"),
			Foreground = ThemeManager.Brush("DialogPrimaryTextBrush"),
			BorderBrush = ThemeManager.Brush("DialogPrimaryBorderBrush"),
			FontWeight = FontWeights.SemiBold,
			Visibility = (selectedEntry == null) ? Visibility.Collapsed : Visibility.Visible
		};
		_usePasswordButton.Click += (object _, RoutedEventArgs _) =>
		{
			GeneratedPassword = _output.Text;
			DialogResult = true;
			Close();
		};
		stackPanel3.Children.Add(button);
		stackPanel3.Children.Add(button2);
		stackPanel3.Children.Add(_usePasswordButton);
		stackPanel.Children.Add(stackPanel3);
		Content = stackPanel;
		Generate();
	}

	private void Generate()
	{
		List<string> list = new List<string> { "abcdefghijkmnopqrstuvwxyz" };
		if (_uppercase.IsChecked == true)
		{
			list.Add("ABCDEFGHJKLMNPQRSTUVWXYZ");
		}
		if (_numbers.IsChecked == true)
		{
			list.Add("23456789");
		}
		if (_symbols.IsChecked == true)
		{
			list.Add("!@#$%&*+-=?_");
		}
		string text = string.Concat(list);
		List<char> list2 = list.Select((string set) => set[RandomNumberGenerator.GetInt32(set.Length)]).ToList();
		while (list2.Count < (int)_length.Value)
		{
			list2.Add(text[RandomNumberGenerator.GetInt32(text.Length)]);
		}
		for (int num = list2.Count - 1; num > 0; num--)
		{
			int @int = RandomNumberGenerator.GetInt32(num + 1);
			List<char> list3 = list2;
			int index = num;
			int index2 = @int;
			char value = list2[@int];
			char value2 = list2[num];
			list3[index] = value;
			list2[index2] = value2;
		}
		_output.Text = new string(list2.ToArray());
	}

	private static SolidColorBrush Brush(string color)
	{
		return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
	}
}
