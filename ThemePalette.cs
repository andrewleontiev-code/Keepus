using System.Windows;
using System.Windows.Media;

namespace Keepus;

internal sealed class ThemePalette
{
	public SolidColorBrush Panel { get; }
	public SolidColorBrush Field { get; }
	public SolidColorBrush Text { get; }
	public SolidColorBrush MutedText { get; }
	public SolidColorBrush Border { get; }
	public SolidColorBrush Green { get; }
	public SolidColorBrush NavHover { get; }
	public SolidColorBrush NavSelected { get; }

	public ThemePalette()
	{
		bool dark = ThemeSettings.Current == AppTheme.Black;
		Panel = Brush(dark ? "#252928" : "#FBFCF9");
		Field = Brush(dark ? "#303633" : "#FCFDFA");
		Text = Brush(dark ? "#F4F6F5" : "#1D2925");
		MutedText = Brush(dark ? "#B0B7B3" : "#748078");
		Border = Brush(dark ? "#424846" : "#DFE5DC");
		Green = Brush(dark ? "#ADD8C5" : "#245C48");
		NavHover = Brush(dark ? "#293630" : "#FAFBF8");
		NavSelected = Brush(dark ? "#2C3632" : "#F2F6F0");
	}

	private static SolidColorBrush Brush(string color)
	{
		return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
	}
}
