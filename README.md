# Keepus

Keepus is a local Windows password vault built with C# and WPF on .NET 10.

## Run

Open `Keepus.csproj` in Visual Studio, or run `dotnet run` from this folder on a Windows machine with the .NET 10 SDK installed.

## Build a Windows executable

After editing the source files, run this from PowerShell in the project folder:

```powershell
.\Build-Keepus.ps1
```

The script publishes a Release, framework-dependent, single-file Windows x64 executable to `artifacts\keepus-win-x64\Keepus.exe`. It requires the .NET 10 SDK. If PowerShell blocks the script due to the current execution policy, run it for this invocation with:

```powershell
powershell -ExecutionPolicy Bypass -File .\Build-Keepus.ps1
```

## Storage and security

New vaults use KeePass KDBX 4.1 and are stored by default at `%LOCALAPPDATA%\Keepus\vault.kdbx`. Open supports KDBX 3.x/4.x, a database password, and an optional key file. The selected vault and key-file path are remembered on this device. Keepus locks after five minutes without keyboard or mouse activity.

Older Keepus AES-GCM JSON vaults are still readable. After the correct master password is entered, Keepus writes a sibling `.kdbx` file and switches to it; it does not overwrite or delete the original JSON file. Keep a backup before migration. There is no password reset or cloud sync. This application has not undergone an independent security audit; do not treat it as a replacement for an audited password manager for high-value accounts.

There is no password reset or cloud sync. Export an encrypted backup from the unlocked vault and keep it somewhere safe. The backup still requires the master password. This application has not undergone an independent security audit; do not treat it as a replacement for an audited password manager for high-value accounts.

## KeePass compatibility

Use **Import KeePass database** to merge a `.kdbx` database into the open Keepus vault, or **Export KeePass database** to create another KeePass file. Both actions accept a database password and an optional key file. Imports do not replace existing entries. KeePass groups map to slash-separated Keepus folder paths.

The import action maps title, username, password, URL, notes, and groups; custom fields and attachments are not represented in Keepus entries. Directly opening a KDBX keeps it as the active database so edits preserve its KeePass data. KDBX support uses `Pidamg.KeePass.Kdbx` 0.1.1, a preview release; interoperability with every KeePass extension or database configuration is not guaranteed.

Autotype entries are available in the **Autotype** pseudo-folder under **All**. Their name, key combination, and text are stored in the KeePass title, username, and password fields, with a `Keepus:Autotype` tag to identify the entry type. Press the configured **Use autotype** shortcut, then press the entry's key combination; press Escape to cancel.