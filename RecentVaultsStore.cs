using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Keepus;

internal sealed class RecentVaultItem
{
	public string Path { get; }

	public string Name => System.IO.Path.GetFileName(Path);

	public RecentVaultItem(string path)
	{
		Path = path;
	}
}

internal sealed class RecentVaultsStore
{
	private const int MaximumRecentVaults = 5;
	private readonly string _settingsPath = System.IO.Path.Combine(
		Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
		"Keepus",
		"recent-vaults.json");

	public IReadOnlyList<string> Load()
	{
		try
		{
			if (!File.Exists(_settingsPath))
			{
				return Array.Empty<string>();
			}

			string[]? paths = JsonSerializer.Deserialize<string[]>(File.ReadAllText(_settingsPath));
			return (paths ?? Array.Empty<string>())
				.Where(IsExistingKeePassFile)
				.Select(System.IO.Path.GetFullPath)
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.Take(MaximumRecentVaults)
				.ToArray();
		}
		catch
		{
			return Array.Empty<string>();
		}
	}

	public void Add(string path)
	{
		if (!IsExistingKeePassFile(path))
		{
			return;
		}

		string fullPath = System.IO.Path.GetFullPath(path);
		try
		{
			List<string> paths = new List<string> { fullPath };
			paths.AddRange(Load().Where(existingPath => !string.Equals(existingPath, fullPath, StringComparison.OrdinalIgnoreCase)));
			Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_settingsPath)!);
			File.WriteAllText(_settingsPath, JsonSerializer.Serialize(paths.Take(MaximumRecentVaults)));
		}
		catch
		{
		}
	}

	private static bool IsExistingKeePassFile(string? path)
	{
		return !string.IsNullOrWhiteSpace(path) &&
			string.Equals(System.IO.Path.GetExtension(path), ".kdbx", StringComparison.OrdinalIgnoreCase) &&
			File.Exists(path);
	}
}
