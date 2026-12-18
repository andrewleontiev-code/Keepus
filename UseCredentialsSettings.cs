using System;
using System.IO;

namespace Keepus;

internal sealed class UseCredentialsSettings
{
	public const string DefaultShortcut = "Ctrl+Alt+A";
	private static readonly string SettingsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Keepus");
	private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "use-credentials-shortcut.txt");

	public static string Shortcut
	{
		get
		{
			try
			{
				string value = File.ReadAllText(SettingsPath).Trim();
				return string.IsNullOrWhiteSpace(value) ? DefaultShortcut : value;
			}
			catch
			{
				return DefaultShortcut;
			}
		}
		set
		{
			try
			{
				Directory.CreateDirectory(SettingsDirectory);
				File.WriteAllText(SettingsPath, string.IsNullOrWhiteSpace(value) ? DefaultShortcut : value.Trim(), System.Text.Encoding.UTF8);
			}
			catch
			{
			}
		}
	}
}
