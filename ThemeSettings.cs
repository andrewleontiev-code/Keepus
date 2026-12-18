using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace Keepus;

internal enum AppTheme
{
	Default,
	Black
}

internal static class ThemeSettings
{
	private static readonly string SettingsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Keepus");
	private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "theme.txt");

	public static AppTheme Current
	{
		get
		{
			try
			{
				string name = File.ReadAllText(SettingsPath).Trim();
				return name == "Dark" || name == "Black" || name == "GraphiteMintAlmostBlack" ? AppTheme.Black : AppTheme.Default;
			}
			catch
			{
				return AppTheme.Default;
			}
		}
		set
		{
			try
			{
				Directory.CreateDirectory(SettingsDirectory);
				File.WriteAllText(SettingsPath, value == AppTheme.Black ? "Dark" : "Default", System.Text.Encoding.UTF8);
			}
			catch
			{
			}
		}
	}
}

internal static class ThemeManager
{
	public static void Apply(AppTheme theme)
	{
		ResourceDictionary resources = Application.Current.Resources;
		SetResource(resources, "InkColor", theme == AppTheme.Black ? "#F4F6F5" : "#1D2925");
		SetResource(resources, "GreenColor", theme == AppTheme.Black ? "#ADD8C5" : "#245C48");
		SetResource(resources, "GreenDeepColor", theme == AppTheme.Black ? "#92BDAA" : "#173C30");
		SetResource(resources, "MutedColor", theme == AppTheme.Black ? "#B0B7B3" : "#748078");
		SetResource(resources, "LineColor", theme == AppTheme.Black ? "#424846" : "#E4E8DF");
		SetBrush(resources, "InkBrush", theme == AppTheme.Black ? "#F4F6F5" : "#1D2925");
		SetBrush(resources, "GreenBrush", theme == AppTheme.Black ? "#ADD8C5" : "#245C48");
		SetBrush(resources, "LogoTextBrush", theme == AppTheme.Black ? "#1A2520" : "#FFFFFF");
		SetBrush(resources, "GreenDeepBrush", theme == AppTheme.Black ? "#92BDAA" : "#173C30");
		SetBrush(resources, "MutedBrush", theme == AppTheme.Black ? "#B0B7B3" : "#748078");
		SetBrush(resources, "LineBrush", theme == AppTheme.Black ? "#424846" : "#E4E8DF");
		SetBrush(resources, "PaperBrush", theme == AppTheme.Black ? "#252928" : "#F4F5EF");
		SetBrush(resources, "PanelBrush", theme == AppTheme.Black ? "#252928" : "#FBFCF9");
		SetBrush(resources, "SidebarBrush", theme == AppTheme.Black ? "#1E2221" : "#FBFCF9");
		SetBrush(resources, "ListBrush", theme == AppTheme.Black ? "#222525" : "#FFFFFF");
		SetBrush(resources, "SelectedBrush", theme == AppTheme.Black ? "#2C3632" : "#F2F6F0");
		SetBrush(resources, "HoverBrush", theme == AppTheme.Black ? "#293630" : "#FAFBF8");
		SetBrush(resources, "FieldBrush", theme == AppTheme.Black ? "#303633" : "#FCFDFA");
		SetBrush(resources, "ButtonBrush", theme == AppTheme.Black ? "#303633" : "#FFFFFF");
		SetBrush(resources, "DetailTextBrush", theme == AppTheme.Black ? "#F4F6F5" : "#344239");
		SetBrush(resources, "DialogCancelBrush", theme == AppTheme.Black ? "#303633" : "#FFFFFF");
		SetBrush(resources, "DialogCancelBorderBrush", theme == AppTheme.Black ? "#424846" : "#DCE3DB");
		SetBrush(resources, "DialogCancelTextBrush", theme == AppTheme.Black ? "#F4F6F5" : "#415047");
		SetBrush(resources, "DialogPrimaryBrush", theme == AppTheme.Black ? "#78A8A0" : "#245C48");
		SetBrush(resources, "DialogPrimaryBorderBrush", theme == AppTheme.Black ? "#78A8A0" : "#245C48");
		SetBrush(resources, "DialogPrimaryTextBrush", theme == AppTheme.Black ? "#17211F" : "#FFFFFF");
		SetBrush(resources, "DialogPrimaryHoverBrush", theme == AppTheme.Black ? "#65958F" : "#1D4F3D");
	}

	private static void SetResource(ResourceDictionary resources, string key, string color)
	{
		resources[key] = (Color)ColorConverter.ConvertFromString(color);
	}

	private static void SetBrush(ResourceDictionary resources, string key, string color)
	{
		resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
	}

	public static SolidColorBrush Brush(string key)
	{
		return Application.Current.TryFindResource(key) as SolidColorBrush ?? new SolidColorBrush(Colors.Transparent);
	}
}
