using System;
using System.IO;

namespace Keepus;

internal static class LockTimeoutSettings
{
	private static readonly string SettingsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Keepus");
	private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "lock-timeout-minutes.txt");

	public static int Minutes
	{
		get
		{
			try
			{
				if (int.TryParse(File.ReadAllText(SettingsPath).Trim(), out int value))
				{
					return Math.Clamp(value, 1, 1440);
				}
			}
			catch
			{
			}

			return 5;
		}
		set
		{
			try
			{
				Directory.CreateDirectory(SettingsDirectory);
				File.WriteAllText(SettingsPath, Math.Clamp(value, 1, 1440).ToString(), System.Text.Encoding.UTF8);
			}
			catch
			{
			}
		}
	}
}
