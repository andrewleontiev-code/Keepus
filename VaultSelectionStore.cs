using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Keepus;

internal sealed record SavedVaultSelection(string? Folder, string? EntryId, bool IsAutoType = false);

internal sealed class VaultSelectionStore
{
	private readonly string _settingsPath = Path.Combine(
		Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
		"Keepus",
		"vault-selections.json");

	public SavedVaultSelection Load(string vaultPath)
	{
		try
		{
			if (File.Exists(_settingsPath))
			{
				Dictionary<string, SavedVaultSelection>? saved = JsonSerializer.Deserialize<Dictionary<string, SavedVaultSelection>>(File.ReadAllText(_settingsPath));
				if (saved != null && saved.TryGetValue(GetKey(vaultPath), out SavedVaultSelection? selection))
				{
					return selection;
				}
			}
		}
		catch
		{
		}

		return new SavedVaultSelection(null, null);
	}

	public void Save(string vaultPath, string? folder, string? entryId, bool isAutoType = false)
	{
		try
		{
			Dictionary<string, SavedVaultSelection> saved = new Dictionary<string, SavedVaultSelection>(StringComparer.OrdinalIgnoreCase);
			if (File.Exists(_settingsPath))
			{
				Dictionary<string, SavedVaultSelection>? loaded = JsonSerializer.Deserialize<Dictionary<string, SavedVaultSelection>>(File.ReadAllText(_settingsPath));
				if (loaded != null)
				{
					foreach (KeyValuePair<string, SavedVaultSelection> item in loaded)
					{
						saved[item.Key] = item.Value;
					}
				}
			}
			saved[GetKey(vaultPath)] = new SavedVaultSelection(folder, entryId, isAutoType);
			Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
			File.WriteAllText(_settingsPath, JsonSerializer.Serialize(saved));
		}
		catch
		{
		}
	}

	private static string GetKey(string vaultPath) => Path.GetFullPath(vaultPath).ToUpperInvariant();
}
