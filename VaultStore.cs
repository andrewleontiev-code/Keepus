using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KeePassDatabase = Pidamg.KeePass.KdbxDatabase;
using KeePassCustomIcon = Pidamg.KeePass.CustomIcon;
using KeePassEntry = Pidamg.KeePass.Entry;
using KeePassGroup = Pidamg.KeePass.Group;
using KeePassSettings = Pidamg.KeePass.KdbxSettings;

namespace Keepus;

public sealed class VaultPayload
{
	public List<PasswordEntry> Entries { get; set; } = new List<PasswordEntry>();

	public List<string> Folders { get; set; } = new List<string>();
}

public sealed class VaultStore
{
	public const int Iterations = 600000;

	private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
	{
		WriteIndented = true
	};

	private readonly string _settingsPath;

	private readonly string _keyFileSettingsPath;

	private string _vaultPath;

	private KeePassDatabase? _database;

	private string? _keyFilePath;

	private byte[]? _key;

	private byte[]? _salt;

	public List<string> Folders { get; private set; } = new List<string>();

	public string? KeyFilePath => _keyFilePath;

	public bool IsKeePass => string.Equals(Path.GetExtension(_vaultPath), ".kdbx", StringComparison.OrdinalIgnoreCase);

	public string CurrentPath => _vaultPath;

	public bool Exists => File.Exists(_vaultPath);

	public VaultStore() : this(null)
	{
	}

	public VaultStore(string? storageDirectory)
	{
		string text = string.IsNullOrWhiteSpace(storageDirectory)
			? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Keepus")
			: Path.GetFullPath(storageDirectory);
		Directory.CreateDirectory(text);
		_settingsPath = Path.Combine(text, "vault-location.txt");
		string defaultKeePassPath = Path.Combine(text, "vault.kdbx");
		string legacyKeepusPath = Path.Combine(text, "vault.json");
		string savedPath = File.Exists(_settingsPath) ? File.ReadAllText(_settingsPath).Trim() : "";
		_vaultPath = !string.IsNullOrWhiteSpace(savedPath) && File.Exists(savedPath)
			? Path.GetFullPath(savedPath)
			: (File.Exists(defaultKeePassPath) || !File.Exists(legacyKeepusPath) ? defaultKeePassPath : legacyKeepusPath);
		_keyFileSettingsPath = Path.Combine(text, "vault-keyfile.txt");
		string savedKeyFilePath = File.Exists(_keyFileSettingsPath) ? File.ReadAllText(_keyFileSettingsPath).Trim() : "";
		_keyFilePath = string.IsNullOrWhiteSpace(savedKeyFilePath) ? null : Path.GetFullPath(savedKeyFilePath);
	}

	public void SetPath(string path)
	{
		_vaultPath = Path.GetFullPath(path);
		File.WriteAllText(_settingsPath, _vaultPath, Encoding.UTF8);
	}

	public void SetKeyFilePath(string? path)
	{
		_keyFilePath = string.IsNullOrWhiteSpace(path) ? null : Path.GetFullPath(path);
		File.WriteAllText(_keyFileSettingsPath, _keyFilePath ?? "", Encoding.UTF8);
	}

	public void ReorderFolders(IReadOnlyList<string> orderedFolders)
	{
		Folders = orderedFolders.ToList();
		if (_database != null)
			ReorderKeePassGroups(_database.RootGroup, "", isRoot: true, Folders);
	}

	public void Create(string password, IReadOnlyList<PasswordEntry> entries)
	{
		_database?.Dispose();
		_database = CreateKeePassDatabase(password, entries, Folders, keyFilePath: null);
		_key = null;
		_salt = null;
		_keyFilePath = null;
		_database.SaveAs(_vaultPath);
		SetPath(_vaultPath);
		SetKeyFilePath(null);
	}

	public void CreateKeePassAtPath(string path, string password, string? keyFilePath, IReadOnlyList<PasswordEntry> entries)
	{
		string fullPath = Path.GetFullPath(path);
		if (File.Exists(fullPath)) throw new IOException("A vault already exists at the selected path.");

		List<string> folders = entries
			.Select(entry => entry.Folder)
			.Where(folder => !string.IsNullOrWhiteSpace(folder))
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.ToList();
		KeePassDatabase database = CreateKeePassDatabase(password, entries, folders, keyFilePath);
		try
		{
			database.SaveAs(fullPath);
			_database?.Dispose();
			_database = database;
			_key = null;
			_salt = null;
			Folders = folders;
			SetPath(fullPath);
			SetKeyFilePath(keyFilePath);
		}
		catch
		{
			database.Dispose();
			throw;
		}
	}

	public List<PasswordEntry> OpenKeePass(string path, string password, string? keyFilePath)
	{
		KeePassDatabase database = KeePassDatabase.Open(path, password, keyFilePath);
		try
		{
			List<PasswordEntry> entries = new List<PasswordEntry>();
			List<string> folders = new List<string>();
			CollectKeePassGroup(database.RootGroup, "", isRoot: true, entries, folders);
			_database?.Dispose();
			if (_key != null) CryptographicOperations.ZeroMemory(_key);
			_database = database;
			_key = null;
			_salt = null;
			Folders = folders.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
			SetPath(path);
			SetKeyFilePath(keyFilePath);
			return entries;
		}
		catch
		{
			database.Dispose();
			throw;
		}
	}

	public void MigrateLegacyToKeePass(string password, IReadOnlyList<PasswordEntry> entries, string sourcePath)
	{
		if (_key == null || _salt == null)
			throw new InvalidOperationException("Unlock the legacy vault before migrating it.");

		string directory = Path.GetDirectoryName(Path.GetFullPath(sourcePath)) ?? throw new InvalidOperationException("The vault path is invalid.");
		string destination = Path.ChangeExtension(sourcePath, ".kdbx");
		if (File.Exists(destination))
			destination = Path.Combine(directory, $"{Path.GetFileNameWithoutExtension(sourcePath)}-migrated-{Guid.NewGuid():N}.kdbx");

		KeePassDatabase database = CreateKeePassDatabase(password, entries, Folders, null);
		try
		{
			database.SaveAs(destination);
			_database?.Dispose();
			_database = database;
			CryptographicOperations.ZeroMemory(_key);
			_key = null;
			_salt = null;
			SetPath(destination);
			SetKeyFilePath(null);
		}
		catch
		{
			database.Dispose();
			throw;
		}
	}

	public List<PasswordEntry> Unlock(string password, VaultEnvelope envelope)
	{
		ValidateEnvelope(envelope);
		byte[] salt = Convert.FromBase64String(envelope.Salt);
		byte[] array = DeriveKey(password, salt);
		byte[] nonce = Convert.FromBase64String(envelope.Iv);
		byte[] array2 = Convert.FromBase64String(envelope.Tag);
		byte[] array3 = Convert.FromBase64String(envelope.Ciphertext);
		byte[] array4 = new byte[array3.Length];
		try
		{
			using AesGcm aesGcm = new AesGcm(array, array2.Length);
			aesGcm.Decrypt(nonce, array3, array2, array4);
			List<PasswordEntry> result;
			using (JsonDocument jsonDocument = JsonDocument.Parse(array4))
			{
				if (jsonDocument.RootElement.ValueKind == JsonValueKind.Array)
				{
					result = JsonSerializer.Deserialize<List<PasswordEntry>>(array4) ?? new List<PasswordEntry>();
					Folders = new List<string>();
				}
				else
				{
					VaultPayload payload = JsonSerializer.Deserialize<VaultPayload>(array4) ?? throw new InvalidDataException("The vault data is invalid.");
					result = payload.Entries ?? new List<PasswordEntry>();
					Folders = payload.Folders ?? new List<string>();
				}
			}
			Folders = Folders
				.Concat(result.Select(entry => entry.Folder))
				.Where(folder => !string.IsNullOrWhiteSpace(folder))
				.Select(folder => folder.Trim())
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.ToList();
			_database?.Dispose();
			_database = null;
			_keyFilePath = null;
			_key = array;
			_salt = salt;
			return result;
		}
		catch
		{
			CryptographicOperations.ZeroMemory(array);
			throw;
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array4);
		}
	}

	public VaultEnvelope ReadEnvelope()
	{
		VaultEnvelope? vaultEnvelope = JsonSerializer.Deserialize<VaultEnvelope>(File.ReadAllText(_vaultPath)) ?? throw new InvalidDataException("The vault file is empty or invalid.");
		ValidateEnvelope(vaultEnvelope);
		return vaultEnvelope;
	}

	public static VaultEnvelope ReadBackup(string path)
	{
		VaultEnvelope? vaultEnvelope = JsonSerializer.Deserialize<VaultEnvelope>(File.ReadAllText(path)) ?? throw new InvalidDataException("The backup file is empty or invalid.");
		ValidateEnvelope(vaultEnvelope);
		return vaultEnvelope;
	}

	public void Save(IReadOnlyList<PasswordEntry> entries)
	{
		if (_database != null)
		{
			SyncKeePassDatabase(_database, entries);
			_database.Save();
			return;
		}
		if (_key == null || _salt == null)
		{
			throw new InvalidOperationException("Unlock the vault before saving.");
		}
		byte[] array = JsonSerializer.SerializeToUtf8Bytes(new VaultPayload
		{
			Entries = entries.ToList(),
			Folders = Folders.ToList()
		}, JsonOptions);
		byte[] bytes = RandomNumberGenerator.GetBytes(12);
		byte[] array2 = new byte[array.Length];
		byte[] array3 = new byte[16];
		try
		{
			using AesGcm aesGcm = new AesGcm(_key, array3.Length);
			aesGcm.Encrypt(bytes, array, array2, array3);
			WriteEnvelope(new VaultEnvelope
			{
				Salt = Convert.ToBase64String(_salt),
				Iv = Convert.ToBase64String(bytes),
				Tag = Convert.ToBase64String(array3),
				Ciphertext = Convert.ToBase64String(array2)
			}, _vaultPath);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array);
			CryptographicOperations.ZeroMemory(array2);
		}
	}

	public void SaveAs(string path, IReadOnlyList<PasswordEntry> entries)
	{
		if (_database != null)
		{
			SyncKeePassDatabase(_database, entries);
			_database.SaveAs(path);
			SetPath(path);
			return;
		}
		if (_key == null || _salt == null)
		{
			throw new InvalidOperationException("Unlock the vault before saving.");
		}
		byte[] array = JsonSerializer.SerializeToUtf8Bytes(new VaultPayload
		{
			Entries = entries.ToList(),
			Folders = Folders.ToList()
		}, JsonOptions);
		byte[] bytes = RandomNumberGenerator.GetBytes(12);
		byte[] array2 = new byte[array.Length];
		byte[] array3 = new byte[16];
		try
		{
			using AesGcm aesGcm = new AesGcm(_key, array3.Length);
			aesGcm.Encrypt(bytes, array, array2, array3);
			VaultEnvelope envelope = new VaultEnvelope
			{
				Salt = Convert.ToBase64String(_salt),
				Iv = Convert.ToBase64String(bytes),
				Tag = Convert.ToBase64String(array3),
				Ciphertext = Convert.ToBase64String(array2)
			};
			string fullPath = Path.GetFullPath(path);
			WriteEnvelope(envelope, fullPath);
			SetPath(fullPath);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(array);
			CryptographicOperations.ZeroMemory(array2);
		}
	}

	public void ExportKeePassAs(string path, string password, string? keyFilePath, IReadOnlyList<PasswordEntry> entries)
	{
		KeePassDatabase export = _database == null
			? CreateKeePassDatabase(password, entries, Folders, keyFilePath)
			: CloneKeePassDatabase(_database, password, keyFilePath);
		try
		{
			SyncKeePassDatabase(export, entries, Folders);
			export.SaveAs(path);
		}
		finally
		{
			export.Dispose();
		}
	}

	public void ChangePassword(string newPassword, IReadOnlyList<PasswordEntry> entries)
	{
		if (_database != null)
		{
			ChangeKeePassPassword(newPassword, entries);
			return;
		}
		if (_key == null || _salt == null)
		{
			throw new InvalidOperationException("Unlock the vault before changing its password.");
		}
		byte[] key = _key;
		byte[] salt = _salt;
		byte[] bytes = RandomNumberGenerator.GetBytes(16);
		byte[] array = (_key = DeriveKey(newPassword, bytes));
		_salt = bytes;
		try
		{
			Save(entries);
			CryptographicOperations.ZeroMemory(key);
		}
		catch
		{
			CryptographicOperations.ZeroMemory(array);
			_key = key;
			_salt = salt;
			throw;
		}
	}

	public void Lock()
	{
		_database?.Dispose();
		_database = null;
		if (_key != null)
		{
			CryptographicOperations.ZeroMemory(_key);
		}
		_key = null;
		_salt = null;
	}

	private static void CollectKeePassGroup(KeePassGroup group, string parentFolder, bool isRoot, List<PasswordEntry> entries, List<string> folders)
	{
		string folder = isRoot ? parentFolder : string.IsNullOrEmpty(parentFolder) ? group.Name : $"{parentFolder}/{group.Name}";
		if (!isRoot && !string.IsNullOrWhiteSpace(folder)) folders.Add(folder);
		foreach (KeePassEntry entry in group.Entries)
		{
			entries.Add(new PasswordEntry
			{
				Id = entry.Uuid.ToString("N"),
				KeePassId = entry.Uuid.ToString("N"),
				Name = entry.Title,
				Username = entry.UserName,
				Website = entry.Url,
				Password = entry.Password,
				Notes = entry.Notes,
				IsAutoType = AutoTypeEntryMarker.IsMarked(entry.Tags),
				Attachments = entry.Binaries.Select(binary => new PasswordAttachment
				{
					Name = binary.Name,
					Data = binary.Data.ToArray(),
					IsProtected = binary.IsProtected
				}).ToList(),
				Folder = folder,
				UpdatedAt = entry.Times.LastModificationTime,
			});
		}
		foreach (KeePassGroup child in group.Groups)
			CollectKeePassGroup(child, folder, isRoot: false, entries, folders);
	}

	private KeePassDatabase CreateKeePassDatabase(string password, IReadOnlyList<PasswordEntry> entries, IReadOnlyList<string> folders, string? keyFilePath)
	{
		KeePassDatabase database = keyFilePath == null
			? KeePassDatabase.Create(password)
			: KeePassDatabase.Create(password, keyFilePath);
		database.Metadata.Name = "Keepus";
		SyncKeePassDatabase(database, entries, folders);
		return database;
	}

	private void SyncKeePassDatabase(KeePassDatabase database, IReadOnlyList<PasswordEntry> entries) =>
		SyncKeePassDatabase(database, entries, Folders);

	private static void SyncKeePassDatabase(KeePassDatabase database, IReadOnlyList<PasswordEntry> entries, IReadOnlyList<string> folders)
	{
		List<string> desiredFolders = folders
			.Concat(entries.Select(entry => entry.Folder))
			.Where(folder => !string.IsNullOrWhiteSpace(folder))
			.Select(folder => folder.Trim())
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.ToList();
		HashSet<Guid> activeIds = new HashSet<Guid>();
		foreach (PasswordEntry passwordEntry in entries)
		{
			KeePassGroup group = GetOrCreateKeePassGroup(database.RootGroup, passwordEntry.Folder);
			KeePassEntry? existing = Guid.TryParse(passwordEntry.KeePassId, out Guid entryId)
				? database.FindAllEntries(entry => entry.Uuid == entryId).FirstOrDefault()
				: null;
			if (existing == null)
			{
				existing = new KeePassEntry
				{
					Title = passwordEntry.Name,
					UserName = passwordEntry.Username,
					Password = passwordEntry.Password,
					Tags = AutoTypeEntryMarker.Update("", passwordEntry.IsAutoType),
					Url = passwordEntry.Website,
					Notes = passwordEntry.Notes,
					Binaries = passwordEntry.Attachments.Select(attachment => new Pidamg.KeePass.EntryBinary
					{
						Name = attachment.Name,
						Data = attachment.Data.ToArray(),
						IsProtected = attachment.IsProtected
					}).ToList(),
				};
				group.AddEntry(existing);
				passwordEntry.KeePassId = existing.Uuid.ToString("N");
			}
			else
			{
				bool attachmentsChanged = existing.Binaries.Count != passwordEntry.Attachments.Count;
				if (!attachmentsChanged)
				{
					for (int attachmentIndex = 0; attachmentIndex < existing.Binaries.Count; attachmentIndex++)
					{
						Pidamg.KeePass.EntryBinary binary = existing.Binaries[attachmentIndex];
						PasswordAttachment attachment = passwordEntry.Attachments[attachmentIndex];
						if (binary.Name != attachment.Name || binary.IsProtected != attachment.IsProtected || !binary.Data.SequenceEqual(attachment.Data))
						{
							attachmentsChanged = true;
							break;
						}
					}
				}
				string tags = AutoTypeEntryMarker.Update(existing.Tags, passwordEntry.IsAutoType);
				bool fieldsChanged = existing.Title != passwordEntry.Name ||
					existing.UserName != passwordEntry.Username ||
					existing.Password != passwordEntry.Password ||
					existing.Url != passwordEntry.Website ||
					existing.Notes != passwordEntry.Notes ||
					existing.Tags != tags;
				if (fieldsChanged)
				{
					existing.Update(entry =>
					{
						entry.Title = passwordEntry.Name;
						entry.UserName = passwordEntry.Username;
						entry.Password = passwordEntry.Password;
						entry.Tags = tags;
						entry.Url = passwordEntry.Website;
						entry.Notes = passwordEntry.Notes;
					});
				}
				if (attachmentsChanged)
				{
					existing.Binaries.Clear();
					foreach (PasswordAttachment attachment in passwordEntry.Attachments)
					{
						existing.Binaries.Add(new Pidamg.KeePass.EntryBinary
						{
							Name = attachment.Name,
							Data = attachment.Data.ToArray(),
							IsProtected = attachment.IsProtected
						});
					}
				}
				if (existing.ParentGroup != group) existing.MoveTo(group);
			}
			activeIds.Add(existing.Uuid);
		}

		foreach (KeePassEntry entry in database.FindAllEntries(_ => true).ToList())
		{
			if (!activeIds.Contains(entry.Uuid)) entry.ParentGroup?.RemoveEntry(entry);
		}
		PruneKeePassGroups(database.RootGroup, "", isRoot: true, desiredFolders);
	}

	private static KeePassGroup GetOrCreateKeePassGroup(KeePassGroup root, string folderPath)
	{
		KeePassGroup current = root;
		foreach (string segment in folderPath.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
		{
			KeePassGroup? child = current.Groups.FirstOrDefault(group => string.Equals(group.Name, segment, StringComparison.OrdinalIgnoreCase));
			if (child == null)
			{
				child = new KeePassGroup { Name = segment };
				current.AddGroup(child);
			}
			current = child;
		}
		return current;
	}

	private static void PruneKeePassGroups(KeePassGroup group, string parentFolder, bool isRoot, IReadOnlyCollection<string> desiredFolders)
	{
		foreach (KeePassGroup child in group.Groups.ToList())
		{
			string path = isRoot ? child.Name : $"{parentFolder}/{child.Name}";
			PruneKeePassGroups(child, path, isRoot: false, desiredFolders);
			if (!desiredFolders.Contains(path, StringComparer.OrdinalIgnoreCase) && child.Entries.Count == 0 && child.Groups.Count == 0)
				group.RemoveGroup(child);
		}
	}

	private static void ReorderKeePassGroups(KeePassGroup parent, string parentPath, bool isRoot, IReadOnlyList<string> folderOrder)
	{
		List<KeePassGroup> original = parent.Groups.ToList();
		List<KeePassGroup> sorted = original
			.Select((group, index) => new
			{
				Group = group,
				OriginalIndex = index,
				Order = GetFolderSortOrder(isRoot ? group.Name : $"{parentPath}/{group.Name}", folderOrder),
			})
			.OrderBy(item => item.Order)
			.ThenBy(item => item.OriginalIndex)
			.Select(item => item.Group)
			.ToList();

		if (!original.SequenceEqual(sorted))
		{
			foreach (KeePassGroup group in original) parent.RemoveGroup(group);
			foreach (KeePassGroup group in sorted) parent.AddGroup(group);
		}

		foreach (KeePassGroup group in sorted)
			ReorderKeePassGroups(group, isRoot ? group.Name : $"{parentPath}/{group.Name}", isRoot: false, folderOrder);
	}

	private static int GetFolderSortOrder(string path, IReadOnlyList<string> folderOrder)
	{
		for (int index = 0; index < folderOrder.Count; index++)
		{
			if (string.Equals(folderOrder[index], path, StringComparison.OrdinalIgnoreCase)) return index;
		}

		string prefix = path + "/";
		for (int index = 0; index < folderOrder.Count; index++)
		{
			if (folderOrder[index].StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return index;
		}
		return int.MaxValue;
	}

	private void ChangeKeePassPassword(string newPassword, IReadOnlyList<PasswordEntry> entries)
	{
		if (_database == null) throw new InvalidOperationException("Unlock the vault before changing its password.");
		string temporaryPath = _vaultPath + ".rekey.tmp.kdbx";
		string backupPath = _vaultPath + ".rekey.bak";
		KeePassDatabase replacement = CloneKeePassDatabase(_database, newPassword, _keyFilePath);
		KeePassDatabase? reopened = null;
		try
		{
			SyncKeePassDatabase(replacement, entries, Folders);
			replacement.SaveAs(temporaryPath);
			File.Copy(_vaultPath, backupPath, overwrite: true);
			File.Move(temporaryPath, _vaultPath, overwrite: true);
			reopened = KeePassDatabase.Open(_vaultPath, newPassword, _keyFilePath);
			File.Delete(backupPath);
			_database.Dispose();
			_database = reopened;
			reopened = null;
			replacement.Dispose();
		}
		catch
		{
			if (File.Exists(backupPath)) File.Move(backupPath, _vaultPath, overwrite: true);
			if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
			reopened?.Dispose();
			replacement.Dispose();
			throw;
		}
	}

	private static KeePassDatabase CloneKeePassDatabase(KeePassDatabase source, string password, string? keyFilePath)
	{
		KeePassDatabase clone = keyFilePath == null
			? KeePassDatabase.Create(password)
			: KeePassDatabase.Create(password, keyFilePath);
		try
		{
			clone.Settings = new KeePassSettings
			{
				Format = source.Settings.Format,
				Cipher = source.Settings.Cipher,
				Kdf = source.Settings.Kdf,
				InnerStreamAlgorithm = source.Settings.InnerStreamAlgorithm,
				IsCompressed = source.Settings.IsCompressed,
			};
			CopyKeePassMetadata(source, clone);
			clone.RootGroup.Name = source.RootGroup.Name;
			clone.RootGroup.Notes = source.RootGroup.Notes;
			clone.RootGroup.Uuid = source.RootGroup.Uuid;
			clone.RootGroup.Times = source.RootGroup.Times.Clone();
			foreach (KeePassEntry entry in source.RootGroup.Entries)
				clone.RootGroup.AddEntry(CloneKeePassEntry(entry));
			foreach (KeePassGroup group in source.RootGroup.Groups)
				clone.RootGroup.AddGroup(CloneKeePassGroup(group));
			return clone;
		}
		catch
		{
			clone.Dispose();
			throw;
		}
	}

	private static void CopyKeePassMetadata(KeePassDatabase source, KeePassDatabase destination)
	{
		destination.Metadata.Name = source.Metadata.Name;
		destination.Metadata.Description = source.Metadata.Description;
		destination.Metadata.DefaultUserName = source.Metadata.DefaultUserName;
		destination.Metadata.RecycleBinEnabled = source.Metadata.RecycleBinEnabled;
		destination.Metadata.RecycleBinUuid = source.Metadata.RecycleBinUuid;
		destination.Metadata.HistoryMaxItems = source.Metadata.HistoryMaxItems;
		destination.Metadata.HistoryMaxSize = source.Metadata.HistoryMaxSize;
		destination.Metadata.ProtectPassword = source.Metadata.ProtectPassword;
		destination.Metadata.CustomIcons = source.Metadata.CustomIcons.Select(icon => new KeePassCustomIcon
		{
			Uuid = icon.Uuid,
			Name = icon.Name,
			Data = icon.Data.ToArray(),
			LastModificationTime = icon.LastModificationTime,
		}).ToList();
	}

	private static KeePassGroup CloneKeePassGroup(KeePassGroup source)
	{
		KeePassGroup clone = new KeePassGroup
		{
			Uuid = source.Uuid,
			Name = source.Name,
			Notes = source.Notes,
			IconId = source.IconId,
			CustomIconUuid = source.CustomIconUuid,
			IsExpanded = source.IsExpanded,
			EnableAutoType = source.EnableAutoType,
			EnableSearching = source.EnableSearching,
			Times = source.Times.Clone(),
		};
		foreach (KeePassEntry entry in source.Entries)
			clone.AddEntry(CloneKeePassEntry(entry));
		foreach (KeePassGroup child in source.Groups)
			clone.AddGroup(CloneKeePassGroup(child));
		return clone;
	}

	private static KeePassEntry CloneKeePassEntry(KeePassEntry source)
	{
		KeePassEntry clone = source.Clone();
		clone.Uuid = source.Uuid;
		clone.History = source.History.Select(history =>
		{
			KeePassEntry historyClone = history.Clone();
			historyClone.Uuid = history.Uuid;
			return historyClone;
		}).ToList();
		return clone;
	}

	private static byte[] DeriveKey(string password, byte[] salt)
	{
		return Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32);
	}

	private static void WriteEnvelope(VaultEnvelope envelope, string path)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path) ?? throw new InvalidOperationException("The vault path is invalid."));
		string text = path + ".tmp";
		File.WriteAllText(text, JsonSerializer.Serialize(envelope, JsonOptions), Encoding.UTF8);
		File.Move(text, path, overwrite: true);
	}

	private static void ValidateEnvelope(VaultEnvelope envelope)
	{
		if (envelope.Version != 1 || envelope.Kdf != "PBKDF2-SHA256" || envelope.Cipher != "AES-256-GCM" || envelope.Iterations != 600000)
		{
			throw new InvalidDataException("This is not a supported Keepus backup.");
		}
		try
		{
			if (Convert.FromBase64String(envelope.Salt).Length != 16 || Convert.FromBase64String(envelope.Iv).Length != 12 || Convert.FromBase64String(envelope.Tag).Length != 16 || Convert.FromBase64String(envelope.Ciphertext).Length == 0)
			{
				throw new InvalidDataException("The vault data is incomplete.");
			}
		}
		catch (FormatException innerException)
		{
			throw new InvalidDataException("The vault data is malformed.", innerException);
		}
	}
}
