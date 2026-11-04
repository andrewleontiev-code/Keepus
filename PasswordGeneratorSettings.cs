using System;
using System.IO;

namespace Keepus;

internal static class PasswordGeneratorSettings
{
	private static readonly string SettingsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Keepus");
	private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "password-generator-length.txt");

	public static int DefaultLength
	{
		get
		{
			try
			{
				Directory.CreateDirectory(SettingsDirectory);
				if (!File.Exists(SettingsPath))
				{
					return 12;
				}

				string raw = File.ReadAllText(SettingsPath).Trim();
				if (int.TryParse(raw, out int value))
				{
					return Math.Clamp(value, 4, 40);
				}
			}
			catch
			{
			}

			return 12;
		}
		set
		{
			try
			{
				Directory.CreateDirectory(SettingsDirectory);
				File.WriteAllText(SettingsPath, Math.Clamp(value, 4, 40).ToString(), System.Text.Encoding.UTF8);
			}
			catch
			{
			}
		}
	}
}
