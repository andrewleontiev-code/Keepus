using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using KeePassDatabase = Pidamg.KeePass.KdbxDatabase;
using KeePassEntry = Pidamg.KeePass.Entry;
using KeePassGroup = Pidamg.KeePass.Group;

namespace Keepus;

public partial class MainWindow : Window, IComponentConnector
{
	[DllImport("user32.dll")]
	private static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

	private readonly VaultStore _store = new VaultStore();

	private readonly ObservableCollection<PasswordEntry> _entries = new ObservableCollection<PasswordEntry>();

	private readonly ObservableCollection<string> _folders = new ObservableCollection<string>();

	private readonly ObservableCollection<RecentVaultItem> _recentVaults = new ObservableCollection<RecentVaultItem>();

	private readonly RecentVaultsStore _recentVaultsStore = new RecentVaultsStore();

	private readonly VaultSelectionStore _vaultSelectionStore = new VaultSelectionStore();

	private bool _updatingVaultSelector;

	private bool _restoringVaultSelection;

	private bool _creatingVault;

	private bool _legacyVault;

	private string _unlockPath = "";

	private string? _selectedFolder;

	private bool _showAutoTypeEntries;

	private PasswordEntry? _selectedEntry;

	private string _searchText = "";

	private Point _entryDragStartPoint;

	private Point _folderDragStartPoint;

	private string? _draggedFolder;

	private ListBoxItem? _folderDropTarget;

	private string? _sessionPassword;

	private bool _passwordRevealed;

	private DateTime _lastActivity = DateTime.UtcNow;

	private readonly DispatcherTimer _lockTimer = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(15L)
	};

	private DispatcherTimer? _toastTimer;

	private GlobalShortcutManager? _shortcutManager;

	private GlobalShortcutManager? _autoTypeShortcutManager;

	private AutoTypeKeyListener? _autoTypeKeyListener;

	public MainWindow()
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Expected Obj, but got Unknown
		InitializeComponent();
		Loaded += (object _, RoutedEventArgs _) =>
		{
			_shortcutManager = new GlobalShortcutManager(this, 0x4B55, () => UseSelectedCredentials(UseCredentialsSettings.Shortcut));
			if (!_shortcutManager.Register(UseCredentialsSettings.Shortcut))
			{
				ShowToast("Could not register shortcut");
			}
			_autoTypeShortcutManager = new GlobalShortcutManager(this, 0x4B56, BeginAutoType);
			if (!_autoTypeShortcutManager.Register(AutoTypeSettings.Shortcut))
			{
				ShowToast("Could not register autotype shortcut");
			}
			_autoTypeKeyListener = new AutoTypeKeyListener(this, AutoTypeKeyPressed, AutoTypeCancelled);
		};
		ThemeManager.Apply(ThemeSettings.Current);
		VaultLocationSelector.Style = ThemeSettings.Current == AppTheme.Black
			? (Style)Application.Current.FindResource("VaultSelectorComboBox")
			: (Style)Application.Current.TryFindResource(typeof(ComboBox));
		EntryList.ItemsSource = _entries;
		FolderList.ItemsSource = _folders;
		VaultLocationSelector.ItemsSource = _recentVaults;
		VaultLocationSelector.Style = ThemeSettings.Current == AppTheme.Black
			? (Style)Application.Current.FindResource("VaultSelectorComboBox")
			: null;
		VaultLocationSelector.Style = ThemeSettings.Current == AppTheme.Black
			? (Style)Application.Current.FindResource("VaultSelectorComboBox")
			: (Style)Application.Current.TryFindResource("{x:Type ComboBox}");
		_lockTimer.Tick += (object? _, EventArgs _) =>
		{
			if (VaultScreen.Visibility == Visibility.Visible && DateTime.UtcNow - _lastActivity >= TimeSpan.FromMinutes(LockTimeoutSettings.Minutes))
			{
				LockVault();
			}
		};
		_lockTimer.Start();
		PreviewKeyDown += (object _, KeyEventArgs eventArgs) =>
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Invalid comparison between Unknown and I4
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			_lastActivity = DateTime.UtcNow;
			if (VaultScreen.Visibility == Visibility.Visible && eventArgs.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
			{
				SearchBox.Focus();
				SearchBox.SelectAll();
				eventArgs.Handled = true;
				return;
			}
			if ((int)eventArgs.Key == 145 && (int)Keyboard.Modifiers == 0 && VaultScreen.Visibility == Visibility.Visible)
			{
				SearchBox.Focus();
				SearchBox.SelectAll();
				eventArgs.Handled = true;
			}
		};
		SearchBox.MouseEnter += (object _, MouseEventArgs _) =>
		{
			SearchBox.BorderBrush = ThemeManager.Brush("HoverBrush");
		};
		SearchBox.MouseLeave += (object _, MouseEventArgs _) =>
		{
			SearchBox.BorderBrush = ThemeManager.Brush("LineBrush");
		};
		SearchBox.GotKeyboardFocus += (object _, KeyboardFocusChangedEventArgs _) =>
		{
			SearchBox.BorderBrush = ThemeManager.Brush("GreenBrush");
		};
		SearchBox.LostKeyboardFocus += (object _, KeyboardFocusChangedEventArgs _) =>
		{
			SearchBox.BorderBrush = ThemeManager.Brush("LineBrush");
		};
		PreviewMouseDown += (object _, MouseButtonEventArgs _) =>
		{
			_lastActivity = DateTime.UtcNow;
		};
	}

	private void Window_Loaded(object sender, RoutedEventArgs e)
	{
		VaultScreen.Visibility = Visibility.Visible;
		ShowUnlockPanel();
	}

	private void ShowUnlockPanel(string? targetPath = null)
	{
		_unlockPath = Path.GetFullPath(targetPath ?? _store.CurrentPath);
		bool targetExists = File.Exists(_unlockPath);
		_creatingVault = !targetExists;
		_legacyVault = targetExists && !string.Equals(Path.GetExtension(_unlockPath), ".kdbx", StringComparison.OrdinalIgnoreCase);
		UnlockHeading.Text = _creatingVault ? "Create vault" : "Unlock vault";
		UnlockVaultPath.Text = _unlockPath;
		UnlockVaultPath.ToolTip = _unlockPath;
		UnlockConfirmationPanel.Visibility = _creatingVault ? Visibility.Visible : Visibility.Collapsed;
		UnlockKeyFilePanel.Visibility = _legacyVault ? Visibility.Collapsed : Visibility.Visible;
		UnlockSubmitButton.Content = _creatingVault ? "Create vault" : "Unlock vault";
		UnlockPassword.Clear();
		UnlockConfirmation.Clear();
		UnlockKeyFilePath.Text = string.Equals(_unlockPath, _store.CurrentPath, StringComparison.OrdinalIgnoreCase)
			? _store.KeyFilePath ?? ""
			: "";
		UnlockError.Visibility = Visibility.Collapsed;
		UnlockBackButton.Visibility = _sessionPassword == null ? Visibility.Collapsed : Visibility.Visible;
		MainPanel.Visibility = Visibility.Collapsed;
		UnlockPanel.Visibility = Visibility.Visible;
		MainToolbar.Visibility = Visibility.Collapsed;
		Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
		{
			if (UnlockPanel.IsVisible)
			{
				Keyboard.Focus(UnlockPassword);
			}
		}));
	}

	private void UnlockBrowseKeyFile_Click(object sender, RoutedEventArgs e)
	{
		OpenFileDialog dialog = new OpenFileDialog
		{
			Title = "Select KeePass key file",
			CheckFileExists = true,
			Filter = "All files (*.*)|*.*|KeePass key files (*.key;*.keyx;*.xml)|*.key;*.keyx;*.xml"
		};
		if (dialog.ShowDialog(this) == true)
		{
			UnlockKeyFilePath.Text = dialog.FileName;
		}
	}

	private void UnlockBrowseVault_Click(object sender, RoutedEventArgs e)
	{
		OpenFileDialog dialog = new OpenFileDialog
		{
			Title = "Select KeePass vault",
			CheckFileExists = true,
			Filter = "KeePass database (*.kdbx)|*.kdbx"
		};
		string? directory = Path.GetDirectoryName(_unlockPath);
		if (!string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory))
		{
			dialog.InitialDirectory = directory;
		}
		if (dialog.ShowDialog(this) == true)
		{
			ShowUnlockPanel(dialog.FileName);
		}
	}

	private void UnlockSubmit_Click(object sender, RoutedEventArgs e)
	{
		string password = UnlockPassword.Password;
		if (string.IsNullOrEmpty(password))
		{
			ShowUnlockError("Enter your master password.");
			UnlockPassword.Focus();
			return;
		}
		if (_creatingVault && password.Length < 4)
		{
			ShowUnlockError("Use at least 4 characters. A longer password is safer.");
			UnlockPassword.Focus();
			return;
		}
		if (_creatingVault && password != UnlockConfirmation.Password)
		{
			ShowUnlockError("The passwords do not match.");
			UnlockConfirmation.Focus();
			return;
		}

		try
		{
			string? keyFilePath = string.IsNullOrWhiteSpace(UnlockKeyFilePath.Text)
				? (string.Equals(_unlockPath, _store.CurrentPath, StringComparison.OrdinalIgnoreCase) ? _store.KeyFilePath : null)
				: UnlockKeyFilePath.Text;
			if (_creatingVault)
			{
				_store.CreateKeePassAtPath(_unlockPath, password, keyFilePath, Array.Empty<PasswordEntry>());
				_sessionPassword = password;
				OpenVault(Array.Empty<PasswordEntry>());
				ShowToast("Vault created");
				return;
			}
			if (_legacyVault)
			{
				List<PasswordEntry> entries = _store.Unlock(password, VaultStore.ReadBackup(_unlockPath));
				_sessionPassword = password;
				_store.MigrateLegacyToKeePass(password, entries, _unlockPath);
				OpenVault(entries);
				ShowToast("Vault migrated to KeePass");
				return;
			}

			List<PasswordEntry> openedEntries = _store.OpenKeePass(_unlockPath, password, keyFilePath);
			_sessionPassword = password;
			OpenVault(openedEntries);
			ShowToast("Vault unlocked");
		}
		catch (CryptographicException)
		{
			ShowUnlockError("That master password or key file did not unlock this vault.");
			UnlockPassword.SelectAll();
			UnlockPassword.Focus();
		}
		catch (Exception exception)
		{
			ShowUnlockError(exception.Message);
		}
	}

	private void ShowUnlockError(string message)
	{
		UnlockError.Text = message;
		UnlockError.Visibility = Visibility.Visible;
	}

	private void UnlockBack_Click(object sender, RoutedEventArgs e)
	{
		if (_sessionPassword == null)
		{
			return;
		}
		UnlockPanel.Visibility = Visibility.Collapsed;
		MainPanel.Visibility = Visibility.Visible;
		MainToolbar.Visibility = Visibility.Visible;
		MainToolbar.IsEnabled = true;
		RefreshRecentVaults();
	}

	private void Window_Closing(object? sender, CancelEventArgs e)
	{
		_lockTimer.Stop();
		_autoTypeKeyListener?.Dispose();
		_shortcutManager?.Dispose();
		_autoTypeShortcutManager?.Dispose();
		_sessionPassword = null;
		_store.Lock();
		_entries.Clear();
	}

	private void Window_Activated(object? sender, EventArgs e)
	{
		StopAutoTypeWait(showToast: true);
	}

	private void OpenVault(IEnumerable<PasswordEntry> entries)
	{
		StopAutoTypeWait(showToast: false);
		SavedVaultSelection savedSelection = _vaultSelectionStore.Load(_store.CurrentPath);
		_restoringVaultSelection = true;
		if (_store.IsKeePass)
		{
			_recentVaultsStore.Add(_store.CurrentPath);
			RefreshRecentVaults();
		}
		_entries.Clear();
		EntryList.SelectedItem = null;
		_selectedEntry = null;
		foreach (PasswordEntry entry in entries)
		{
			_entries.Add(entry);
		}
		MainPanel.Visibility = Visibility.Visible;
		UnlockPanel.Visibility = Visibility.Collapsed;
		MainToolbar.Visibility = Visibility.Visible;
		MainToolbar.IsEnabled = true;
		_folders.Clear();
		foreach (string folder in _store.Folders)
		{
			_folders.Add(folder);
		}
		_selectedFolder = savedSelection.Folder != null && _folders.Contains(savedSelection.Folder, StringComparer.OrdinalIgnoreCase)
			? savedSelection.Folder
			: null;
		_showAutoTypeEntries = savedSelection.IsAutoType;
		if (_showAutoTypeEntries)
		{
			_selectedFolder = null;
		}
		FolderList.SelectedItem = _selectedFolder;
		VaultScreen.Visibility = Visibility.Visible;
		_searchText = "";
		SearchBox.Clear();
		UpdateVaultLocation();
		UpdateList();
		EntryList.SelectedItem = savedSelection.EntryId == null
			? null
			: EntryList.Items.Cast<PasswordEntry>().FirstOrDefault(entry => entry.Id == savedSelection.EntryId);
		if (EntryList.SelectedItem == null && EntryList.Items.Count > 0)
		{
			EntryList.SelectedIndex = 0;
		}
		else if (EntryList.Items.Count == 0)
		{
			SetSelectedEntry(null);
		}
		_restoringVaultSelection = false;
		SaveCurrentVaultSelection();
		_lastActivity = DateTime.UtcNow;
		UpdateNavigationButtons();
	}

	private void LockVault()
	{
		StopAutoTypeWait(showToast: false);
		_sessionPassword = null;
		_store.Lock();
		_entries.Clear();
		_folders.Clear();
		_selectedEntry = null;
		_selectedFolder = null;
		_showAutoTypeEntries = false;
		UpdateNavigationButtons();
		DetailPanel.Visibility = Visibility.Collapsed;
		DetailEmpty.Visibility = Visibility.Visible;
		VaultScreen.Visibility = Visibility.Visible;
		ShowUnlockPanel();
	}

	private void AllButton_Click(object sender, RoutedEventArgs e)
	{
		_selectedFolder = null;
		_showAutoTypeEntries = false;
		FolderList.SelectedItem = null;
		SearchBox.Clear();
		UpdateNavigationButtons();
		UpdateList();
		SaveCurrentVaultSelection();
	}

	private void AutoTypeButton_Click(object sender, RoutedEventArgs e)
	{
		_selectedFolder = null;
		_showAutoTypeEntries = true;
		FolderList.SelectedItem = null;
		SearchBox.Clear();
		UpdateNavigationButtons();
		UpdateList();
		SaveCurrentVaultSelection();
	}

	private void AllButton_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
	{
		ContextMenu menu = CreateFolderContextMenu(null);
		menu.PlacementTarget = AllButton;
		menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
		menu.IsOpen = true;
		e.Handled = true;
	}

	private void FolderList_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		_selectedFolder = FolderList.SelectedItem as string;
		if (_selectedFolder != null)
		{
			_showAutoTypeEntries = false;
			SearchBox.Clear();
			UpdateNavigationButtons();
			UpdateList();
		}
		SaveCurrentVaultSelection();
	}

	private void Sidebar_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
	{
		DependencyObject? source = e.OriginalSource as DependencyObject;
		while (source != null && source is not ListBoxItem)
		{
			source = VisualTreeHelper.GetParent(source);
		}
		if (source is ListBoxItem item)
		{
			item.IsSelected = true;
			item.Focus();
			item.ContextMenu = CreateFolderContextMenu(item);
			item.ContextMenu.PlacementTarget = item;
			item.ContextMenu.IsOpen = true;
		}
		else
		{
			ContextMenu menu = CreateFolderContextMenu(null);
			menu.PlacementTarget = sender as UIElement;
			menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
			menu.IsOpen = true;
		}
		e.Handled = true;
	}

	private ContextMenu CreateFolderContextMenu(ListBoxItem? folderItem)
	{
		ContextMenu menu = new ContextMenu();
		MenuItem addFolder = new MenuItem { Header = "Add folder" };
		addFolder.Click += AddFolder_Click;
		menu.Items.Add(addFolder);
		if (folderItem != null)
		{
			menu.Items.Add(new Separator());
			MenuItem editFolder = new MenuItem { Header = "Edit folder" };
			editFolder.Click += EditFolder_Click;
			menu.Items.Add(editFolder);
			MenuItem removeFolder = new MenuItem { Header = "Remove folder" };
			removeFolder.Click += RemoveFolder_Click;
			menu.Items.Add(removeFolder);
		}
		return menu;
	}

	private string? ContextFolder(object sender)
	{
		if (sender is MenuItem menuItem && menuItem.Parent is ContextMenu contextMenu && contextMenu.PlacementTarget is ListBoxItem item)
		{
			return item.Content as string;
		}
		return FolderList.SelectedItem as string;
	}

	private void AddFolder_Click(object sender, RoutedEventArgs e)
	{
		FolderDialog dialog = new FolderDialog("Add folder") { Owner = this };
		if (dialog.ShowDialog() != true) return;
		string name = dialog.FolderName.Trim();
		if (_folders.Any(folder => string.Equals(folder, name, StringComparison.OrdinalIgnoreCase)))
		{
			MessageBox.Show(this, "A folder with that name already exists.", "Folder exists", MessageBoxButton.OK, MessageBoxImage.Information);
			return;
		}
		_folders.Add(name);
		_store.Folders.Add(name);
		SaveEntries();
		FolderList.SelectedItem = name;
	}

	private void EditFolder_Click(object sender, RoutedEventArgs e)
	{
		string? oldName = ContextFolder(sender);
		if (oldName == null) return;
		FolderDialog dialog = new FolderDialog("Edit folder", oldName) { Owner = this };
		if (dialog.ShowDialog() != true) return;
		string newName = dialog.FolderName.Trim();
		if (_folders.Any(folder => !string.Equals(folder, oldName, StringComparison.OrdinalIgnoreCase) && string.Equals(folder, newName, StringComparison.OrdinalIgnoreCase)))
		{
			MessageBox.Show(this, "A folder with that name already exists.", "Folder exists", MessageBoxButton.OK, MessageBoxImage.Information);
			return;
		}
		int index = _folders.IndexOf(oldName);
		if (index < 0) return;
		_folders[index] = newName;
		int storedIndex = _store.Folders.FindIndex(folder => string.Equals(folder, oldName, StringComparison.OrdinalIgnoreCase));
		if (storedIndex >= 0) _store.Folders[storedIndex] = newName;
		foreach (PasswordEntry entry in _entries.Where(entry => string.Equals(entry.Folder, oldName, StringComparison.OrdinalIgnoreCase)))
			entry.Folder = newName;
		_selectedFolder = newName;
		SaveEntries();
		UpdateList();
		FolderList.SelectedItem = newName;
	}

	private void RemoveFolder_Click(object sender, RoutedEventArgs e)
	{
		string? folder = ContextFolder(sender);
		if (folder == null) return;
		if (MessageBox.Show(this, $"Remove folder '{folder}'? Its passwords will remain in All.", "Remove folder", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
		_folders.Remove(folder);
		_store.Folders.RemoveAll(name => string.Equals(name, folder, StringComparison.OrdinalIgnoreCase));
		foreach (PasswordEntry entry in _entries.Where(entry => string.Equals(entry.Folder, folder, StringComparison.OrdinalIgnoreCase)))
			entry.Folder = "";
		if (string.Equals(_selectedFolder, folder, StringComparison.OrdinalIgnoreCase))
		{
			_selectedFolder = null;
			FolderList.SelectedItem = null;
			UpdateNavigationButtons();
		}
		SaveEntries();
		UpdateList();
	}

	private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		_searchText = SearchBox.Text.Trim();
		if (!string.IsNullOrWhiteSpace(_searchText))
		{
			_selectedFolder = null;
			FolderList.SelectedItem = null;
		}
		UpdateNavigationButtons();
		UpdateList();
		SaveCurrentVaultSelection();
	}

	private void UpdateList()
	{
		string? selectedId = _selectedEntry?.Id;
		List<PasswordEntry> list = _entries.Where((PasswordEntry entry) =>
			(_showAutoTypeEntries
				? entry.IsAutoType
				: (_selectedFolder == null || string.Equals(entry.Folder, _selectedFolder, StringComparison.OrdinalIgnoreCase))) &&
			(string.IsNullOrWhiteSpace(_searchText) || entry.Name.Contains(_searchText, StringComparison.OrdinalIgnoreCase) || entry.Username.Contains(_searchText, StringComparison.OrdinalIgnoreCase) || entry.Website.Contains(_searchText, StringComparison.OrdinalIgnoreCase)))
			.OrderBy((PasswordEntry entry) => entry.Name, StringComparer.CurrentCultureIgnoreCase)
			.ToList();
		EntryList.ItemsSource = list;
		ListTotal.Text = list.Count.ToString("00");
		if (selectedId != null)
		{
			EntryList.SelectedItem = list.FirstOrDefault(entry => entry.Id == selectedId);
		}
	}

	private void UpdateNavigationButtons()
	{
		bool showAll = !_showAutoTypeEntries && _selectedFolder == null;
		AllButton.Background = ThemeManager.Brush(showAll ? "SelectedBrush" : "SidebarBrush");
		AutoTypeButton.Background = ThemeManager.Brush(_showAutoTypeEntries ? "SelectedBrush" : "SidebarBrush");
		AllButton.Foreground = ThemeManager.Brush("InkBrush");
		AutoTypeButton.Foreground = ThemeManager.Brush("InkBrush");
		AddEntryButton.ToolTip = _showAutoTypeEntries ? "Add autotype entry" : "Add password";
		System.Windows.Automation.AutomationProperties.SetName(AddEntryButton, AddEntryButton.ToolTip.ToString());
	}

	private void EntryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		SetSelectedEntry(EntryList.SelectedItem as PasswordEntry);
		SaveCurrentVaultSelection();
	}

	private void EntryList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		ListBoxItem? item = FindEntryListItem(e.OriginalSource as DependencyObject);
		if (item?.DataContext is PasswordEntry entry)
		{
			EntryList.SelectedItem = entry;
			EditEntry_Click(sender, e);
			e.Handled = true;
		}
	}

	private void SaveCurrentVaultSelection()
	{
		if (_restoringVaultSelection || _sessionPassword == null)
		{
			return;
		}
		_vaultSelectionStore.Save(_store.CurrentPath, _selectedFolder, _selectedEntry?.Id, _showAutoTypeEntries);
	}

	private void EntryList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		_entryDragStartPoint = e.GetPosition(EntryList);
	}

	private void EntryList_PreviewMouseMove(object sender, MouseEventArgs e)
	{
		if (e.LeftButton != MouseButtonState.Pressed || EntryList.SelectedItem is not PasswordEntry entry) return;
		Point currentPosition = e.GetPosition(EntryList);
		if (Math.Abs(currentPosition.X - _entryDragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
			Math.Abs(currentPosition.Y - _entryDragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
			return;

		DataObject data = new DataObject(typeof(PasswordEntry), entry);
		DragDrop.DoDragDrop(EntryList, data, DragDropEffects.Move);
	}

	private void FolderList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		_folderDragStartPoint = e.GetPosition(FolderList);
		_draggedFolder = FindFolderItem(e.OriginalSource as DependencyObject)?.Content as string;
	}

	private void FolderList_PreviewMouseMove(object sender, MouseEventArgs e)
	{
		if (e.LeftButton != MouseButtonState.Pressed || string.IsNullOrWhiteSpace(_draggedFolder)) return;
		Point currentPosition = e.GetPosition(FolderList);
		if (Math.Abs(currentPosition.X - _folderDragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
			Math.Abs(currentPosition.Y - _folderDragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
			return;

		DataObject data = new DataObject("KeepusFolder", _draggedFolder);
		DragDrop.DoDragDrop(FolderList, data, DragDropEffects.Move);
		_draggedFolder = null;
	}

	private void FolderList_DragOver(object sender, DragEventArgs e)
	{
		ListBoxItem? target = FindFolderItem(e.OriginalSource as DependencyObject);
		string? targetFolder = target?.Content as string;
		if (e.Data.GetData(typeof(PasswordEntry)) is PasswordEntry entry && !entry.IsAutoType && !string.IsNullOrWhiteSpace(targetFolder))
		{
			ClearFolderDropIndicator();
			e.Effects = DragDropEffects.Move;
		}
		else if (e.Data.GetData("KeepusFolder") is string sourceFolder && !string.IsNullOrWhiteSpace(targetFolder) &&
			string.Equals(FolderParentPath(sourceFolder), FolderParentPath(targetFolder), StringComparison.OrdinalIgnoreCase))
		{
			bool insertAfter = target != null && e.GetPosition(target).Y >= target.ActualHeight / 2;
			SetFolderDropIndicator(target, insertAfter);
			e.Effects = DragDropEffects.Move;
		}
		else
		{
			ClearFolderDropIndicator();
			e.Effects = DragDropEffects.None;
		}
		e.Handled = true;
	}

	private void FolderList_DragLeave(object sender, DragEventArgs e)
	{
		ClearFolderDropIndicator();
	}

	private void FolderList_Drop(object sender, DragEventArgs e)
	{
		string? targetFolder = FindFolderItem(e.OriginalSource as DependencyObject)?.Content as string;
		if (e.Data.GetData("KeepusFolder") is string sourceFolder && targetFolder != null &&
			string.Equals(FolderParentPath(sourceFolder), FolderParentPath(targetFolder), StringComparison.OrdinalIgnoreCase))
		{
			ReorderFolder(sourceFolder, targetFolder, e);
			ClearFolderDropIndicator();
			e.Handled = true;
			return;
		}
		ClearFolderDropIndicator();

		if (e.Data.GetData(typeof(PasswordEntry)) is not PasswordEntry draggedEntry || draggedEntry.IsAutoType ||
		targetFolder == null)
			return;

		if (string.Equals(draggedEntry.Folder, targetFolder, StringComparison.OrdinalIgnoreCase)) return;
		draggedEntry.Folder = targetFolder;
		_selectedFolder = targetFolder;
		FolderList.SelectedItem = targetFolder;
		SearchBox.Clear();
		SaveEntries();
		UpdateList();
		EntryList.SelectedItem = EntryList.Items.Cast<PasswordEntry>().FirstOrDefault(entry => entry.Id == draggedEntry.Id);
		ShowToast($"Moved to {targetFolder}");
		e.Handled = true;
	}

	private void ReorderFolder(string sourceFolder, string targetFolder, DragEventArgs e)
	{
		int sourceIndex = _folders.IndexOf(sourceFolder);
		int targetIndex = _folders.IndexOf(targetFolder);
		ListBoxItem? targetItem = FindFolderItem(e.OriginalSource as DependencyObject);
		if (sourceIndex < 0 || targetIndex < 0 || targetItem == null || sourceIndex == targetIndex) return;

		bool insertAfter = e.GetPosition(targetItem).Y >= targetItem.ActualHeight / 2;
		int destinationIndex = targetIndex + (insertAfter ? 1 : 0);
		if (sourceIndex < destinationIndex) destinationIndex--;
		destinationIndex = Math.Clamp(destinationIndex, 0, _folders.Count - 1);
		if (sourceIndex == destinationIndex) return;

		_folders.Move(sourceIndex, destinationIndex);
		_store.ReorderFolders(_folders.ToList());
		_selectedFolder = sourceFolder;
		FolderList.SelectedItem = sourceFolder;
		SaveEntries();
		UpdateList();
		ShowToast("Folder order updated");
		e.Handled = true;
	}

	private void SetFolderDropIndicator(ListBoxItem? target, bool insertAfter)
	{
		if (_folderDropTarget != target) ClearFolderDropIndicator();
		_folderDropTarget = target;
		if (target != null) target.Tag = insertAfter ? "After" : "Before";
	}

	private void ClearFolderDropIndicator()
	{
		if (_folderDropTarget != null) _folderDropTarget.Tag = null;
		_folderDropTarget = null;
	}

	private static string FolderParentPath(string folder)
	{
		int separator = folder.LastIndexOf('/');
		return separator < 0 ? "" : folder[..separator];
	}

	private static ListBoxItem? FindFolderItem(DependencyObject? source)
	{
		while (source != null && source is not ListBoxItem)
			source = VisualTreeHelper.GetParent(source);
		return source as ListBoxItem;
	}

	private static ListBoxItem? FindEntryListItem(DependencyObject? source)
	{
		while (source != null && source is not ListBoxItem)
			source = VisualTreeHelper.GetParent(source);
		return source as ListBoxItem;
	}

	private void SetSelectedEntry(PasswordEntry? entry)
	{
		_selectedEntry = entry;
		_passwordRevealed = false;
		if (entry == null)
		{
			DetailPanel.Visibility = Visibility.Collapsed;
			DetailEmpty.Visibility = Visibility.Visible;
			return;
		}
		DetailEmpty.Visibility = Visibility.Collapsed;
		DetailPanel.Visibility = Visibility.Visible;
		bool isAutoType = entry.IsAutoType;
		DetailName.Text = entry.Name;
		DetailUsernameLabel.Text = isAutoType ? "KEY" : "USERNAME";
		DetailPasswordLabel.Text = isAutoType ? "AUTOTYPE" : "PASSWORD";
		DetailUsername.Text = (string.IsNullOrWhiteSpace(entry.Username) ? "Not added" : entry.Username);
		DetailPassword.Text = "••••••••••••";
		RevealButton.Content = "\uE890";
		DetailWebsite.Text = (string.IsNullOrWhiteSpace(entry.Website) ? "Not added" : entry.Website);
		DetailWebsite.Cursor = IsHttpUrl(entry.Website) ? Cursors.Hand : Cursors.Arrow;
		WebsitePanel.Visibility = isAutoType ? Visibility.Collapsed : Visibility.Visible;
		DetailUpdated.Visibility = isAutoType ? Visibility.Collapsed : Visibility.Visible;
		RevealButton.ToolTip = isAutoType ? "Show autotype text" : "Show password";
		System.Windows.Automation.AutomationProperties.SetName(RevealButton, RevealButton.ToolTip.ToString());
		CopyUsernameButton.ToolTip = isAutoType ? "Copy key" : "Copy username";
		CopyPasswordButton.ToolTip = isAutoType ? "Copy autotype text" : "Copy password";
		DetailNotes.Text = entry.Notes;
		NotesPanel.Visibility = (!isAutoType && !string.IsNullOrWhiteSpace(entry.Notes) ? Visibility.Visible : Visibility.Collapsed);
		DetailAttachments.ItemsSource = entry.Attachments.Select(attachment => attachment.Name).ToList();
		DetailAttachments.SelectedIndex = entry.Attachments.Count > 0 ? 0 : -1;
		AttachmentsPanel.Visibility = !isAutoType && entry.Attachments.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
		DetailUpdated.Text = "UPDATED " + entry.UpdatedAt.ToString("MMM d, yyyy", CultureInfo.InvariantCulture).ToUpperInvariant();
	}

	private void AddEntry_Click(object sender, RoutedEventArgs e)
	{
		if (_showAutoTypeEntries)
		{
			ShowAutoTypeEntryDialog();
			return;
		}
		EntryDialog dialog = new EntryDialog(folder: _selectedFolder)
		{
			Owner = this
		};
		if (dialog.ShowDialog() == true && dialog.Result != null)
		{
			_entries.Add(dialog.Result);
			SaveEntries();
			UpdateList();
			EntryList.SelectedItem = _entries.FirstOrDefault((PasswordEntry entry) => entry.Id == dialog.Result.Id);
			ShowToast("Password saved");
		}
	}

	private void EditEntry_Click(object sender, RoutedEventArgs e)
	{
		if (_selectedEntry == null)
		{
			return;
		}
		if (_selectedEntry.IsAutoType)
		{
			ShowAutoTypeEntryDialog(_selectedEntry);
			return;
		}
		EntryDialog dialog = new EntryDialog(_selectedEntry)
		{
			Owner = this
		};
		if (dialog.ShowDialog() == true && dialog.Result != null)
		{
			int index = _entries.IndexOf(_selectedEntry);
			_entries[index] = dialog.Result;
			_selectedEntry = dialog.Result;
			SaveEntries();
			UpdateList();
			EntryList.SelectedItem = _entries.FirstOrDefault((PasswordEntry entry) => entry.Id == dialog.Result.Id);
			ShowToast("Password updated");
		}
	}

	private void ShowAutoTypeEntryDialog(PasswordEntry? entry = null)
	{
		AutoTypeEntryDialog dialog = new AutoTypeEntryDialog(_entries.ToList(), entry)
		{
			Owner = this
		};
		if (dialog.ShowDialog() != true || dialog.Result == null)
		{
			return;
		}
		if (entry == null)
		{
			_entries.Add(dialog.Result);
		}
		else
		{
			int index = _entries.IndexOf(entry);
			_entries[index] = dialog.Result;
			_selectedEntry = dialog.Result;
		}
		bool saved = SaveEntries();
		UpdateList();
		EntryList.SelectedItem = _entries.FirstOrDefault(item => item.Id == dialog.Result.Id);
		if (saved)
		{
			ShowToast(entry == null ? "Autotype entry saved" : "Autotype entry updated");
		}
	}

	private void DeleteEntry_Click(object sender, RoutedEventArgs e)
	{
		string entryType = _selectedEntry?.IsAutoType == true ? "autotype" : "password";
		if (_selectedEntry != null && MessageBox.Show(this, $"Delete the {entryType} for {_selectedEntry.Name}? This cannot be undone.", "Delete entry", MessageBoxButton.YesNo, MessageBoxImage.Exclamation) == MessageBoxResult.Yes)
		{
			_entries.Remove(_selectedEntry);
			_selectedEntry = null;
			bool saved = SaveEntries();
			UpdateList();
			if (EntryList.Items.Count > 0)
			{
				EntryList.SelectedIndex = 0;
			}
			else
			{
				SetSelectedEntry(null);
			}
			if (saved)
			{
				ShowToast(entryType == "autotype" ? "Autotype entry deleted" : "Password deleted");
			}
		}
	}

	private bool SaveEntries()
	{
		try
		{
			_store.Save(_entries.ToList());
			return true;
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, "The vault could not be saved. " + ex.Message, "Save failed", MessageBoxButton.OK, MessageBoxImage.Hand);
			return false;
		}
	}

	private void RevealButton_Click(object sender, RoutedEventArgs e)
	{
		if (_selectedEntry != null)
		{
			_passwordRevealed = !_passwordRevealed;
			DetailPassword.Text = (_passwordRevealed ? _selectedEntry.Password : "••••••••••••");
			RevealButton.Content = (_passwordRevealed ? "\uE7B3" : "\uE890");
			string valueName = _selectedEntry.IsAutoType ? "autotype text" : "password";
			RevealButton.ToolTip = _passwordRevealed ? $"Hide {valueName}" : $"Show {valueName}";
			System.Windows.Automation.AutomationProperties.SetName(RevealButton, RevealButton.ToolTip.ToString());
		}
	}

	private void SaveAttachment_Click(object sender, RoutedEventArgs e)
	{
		if (_selectedEntry == null || DetailAttachments.SelectedItem is not string attachmentName)
		{
			return;
		}
		PasswordAttachment? attachment = _selectedEntry.Attachments.FirstOrDefault(item => string.Equals(item.Name, attachmentName, StringComparison.OrdinalIgnoreCase));
		if (attachment == null)
		{
			return;
		}
		SaveFileDialog dialog = new SaveFileDialog
		{
			Title = "Save attachment",
			FileName = attachment.Name,
			OverwritePrompt = true
		};
		if (dialog.ShowDialog(this) == true)
		{
			try
			{
				File.WriteAllBytes(dialog.FileName, attachment.Data);
				ShowToast("Attachment saved");
			}
			catch (Exception exception)
			{
				MessageBox.Show(this, exception.Message, "Could not save attachment", MessageBoxButton.OK, MessageBoxImage.Warning);
			}
		}
	}

	private void UseSelectedCredentials(string shortcut)
	{
		if (IsKeepusForeground())
		{
			return;
		}
		if (_selectedEntry == null)
		{
			ShowToast("Select a password first");
			return;
		}
		if (_selectedEntry.IsAutoType)
		{
			ShowToast("Use the autotype shortcut to select an autotype entry");
			return;
		}
		if (string.IsNullOrEmpty(_selectedEntry.Username) && string.IsNullOrEmpty(_selectedEntry.Password))
		{
			ShowToast("No username or password to use");
			return;
		}
		try
		{
			CredentialPaster.Paste(_selectedEntry.Username, _selectedEntry.Password, shortcut);
			ShowToast("Username and password entered");
		}
		catch
		{
			ShowToast("Could not enter credentials");
		}
	}

	private void BeginAutoType()
	{
		if (IsKeepusForeground())
		{
			return;
		}
		_shortcutManager?.Unregister();
		_autoTypeShortcutManager?.Unregister();
		string error = "";
		if (_autoTypeKeyListener == null || !_autoTypeKeyListener.TryStart(_entries, out error))
		{
			ShowToast(error.Length == 0 ? "Could not wait for an autotype key" : error);
			RefreshGlobalShortcut();
			return;
		}
		ShowToast("Press an autotype key (Escape to cancel)");
	}

	private void AutoTypeKeyPressed(PasswordEntry entry)
	{
		try
		{
			if (IsKeepusForeground())
			{
				ShowToast("Switch to the target app before using autotype");
				return;
			}
			CredentialPaster.TypeText(entry.Password, entry.Username);
			ShowToast("Autotype completed");
		}
		catch (Exception exception)
		{
			ShowToast("Could not type autotype text: " + exception.Message);
		}
		finally
		{
			RefreshGlobalShortcut();
		}
	}

	private void AutoTypeCancelled()
	{
		RefreshGlobalShortcut();
		ShowToast("Autotype cancelled");
	}

	private void StopAutoTypeWait(bool showToast)
	{
		if (_autoTypeKeyListener?.IsListening != true)
		{
			return;
		}
		_autoTypeKeyListener?.Stop();
		RefreshGlobalShortcut();
		if (showToast)
		{
			ShowToast("Autotype cancelled");
		}
	}

	private static bool IsKeepusForeground()
	{
		IntPtr foreground = GetForegroundWindow();
		GetWindowThreadProcessId(foreground, out uint processId);
		return processId == (uint)Environment.ProcessId;
	}

	private void DetailWebsite_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		if (IsHttpUrl(DetailWebsite.Text))
		{
			try
			{
				Process.Start(new ProcessStartInfo(DetailWebsite.Text) { UseShellExecute = true });
				e.Handled = true;
			}
			catch (Exception exception)
			{
				ShowToast("Could not open website: " + exception.Message);
			}
		}
	}

	private static bool IsHttpUrl(string? value)
	{
		return Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) &&
			(uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
	}

	private void CopyUsername_Click(object sender, RoutedEventArgs e)
	{
		if (!string.IsNullOrEmpty(_selectedEntry?.Username))
		{
			CopyToClipboard(_selectedEntry.Username, _selectedEntry.IsAutoType ? "Key" : "Username");
		}
	}

	private void CopyPassword_Click(object sender, RoutedEventArgs e)
	{
		if (!string.IsNullOrEmpty(_selectedEntry?.Password))
		{
			CopyToClipboard(_selectedEntry.Password, _selectedEntry.IsAutoType ? "Autotype text" : "Password");
		}
	}

	private void CopyWebsite_Click(object sender, RoutedEventArgs e)
	{
		if (!string.IsNullOrEmpty(_selectedEntry?.Website))
		{
			CopyToClipboard(_selectedEntry.Website, "Website");
		}
	}

	private void CopyToClipboard(string value, string label)
	{
		try
		{
			Clipboard.SetText(value);
			ShowToast(label + " copied to clipboard");
		}
		catch
		{
			ShowToast("Clipboard access is unavailable");
		}
	}

	private void Generator_Click(object sender, RoutedEventArgs e)
	{
		if (_showAutoTypeEntries || _selectedEntry?.IsAutoType == true)
		{
			ShowToast("Password generator is not available for autotype entries");
			return;
		}
		PasswordGeneratorWindow passwordGeneratorWindow = new PasswordGeneratorWindow(_selectedEntry)
		{
			Owner = this
		};
		if (passwordGeneratorWindow.ShowDialog() != true)
		{
			return;
		}
		if (_selectedEntry != null)
		{
			_selectedEntry.Password = passwordGeneratorWindow.GeneratedPassword;
			_selectedEntry.UpdatedAt = DateTime.Now;
			SaveEntries();
			UpdateList();
			EntryList.SelectedItem = _selectedEntry;
			DetailPassword.Text = _selectedEntry.Password;
			ShowToast("Password updated");
			return;
		}
		EntryDialog entryDialog = new EntryDialog(folder: _selectedFolder)
		{
			Owner = this,
			GeneratedPassword = passwordGeneratorWindow.GeneratedPassword
		};
		if (entryDialog.ShowDialog() == true && entryDialog.Result != null)
		{
			_entries.Add(entryDialog.Result);
			SaveEntries();
			UpdateList();
			EntryList.SelectedItem = _entries.FirstOrDefault((PasswordEntry entry) => entry.Id == entryDialog.Result.Id);
			ShowToast("Password saved");
		}
	}

	private void OpenVault_Click(object sender, RoutedEventArgs e)
	{
		OpenFileDialog openFileDialog = new OpenFileDialog
		{
			Title = "Open password database",
			Filter = "Password databases (*.kdbx;*.json)|*.kdbx;*.json|KeePass databases (*.kdbx)|*.kdbx|Legacy Keepus vaults (*.json)|*.json",
			CheckFileExists = true
		};
		if (openFileDialog.ShowDialog(this) != true)
		{
			return;
		}
		OpenVaultPath(openFileDialog.FileName);
	}

	private void VaultLocation_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (_updatingVaultSelector || VaultLocationSelector.SelectedItem is not RecentVaultItem selectedVault)
		{
			return;
		}
		if (MainPanel.Visibility == Visibility.Visible &&
			string.Equals(selectedVault.Path, _store.CurrentPath, StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		OpenVaultPath(selectedVault.Path);
	}

	private void OpenVaultPath(string path)
	{
		if (string.Equals(Path.GetExtension(path), ".kdbx", StringComparison.OrdinalIgnoreCase) &&
			TryOpenKeePassWithSessionPassword(path, out List<PasswordEntry> openedEntries))
		{
			OpenVault(openedEntries);
			ShowToast("Vault opened");
		}
		else
		{
			ShowUnlockPanel(path);
		}
	}

	private bool TryOpenKeePassWithSessionPassword(string path, out List<PasswordEntry> entries)
	{
		entries = new List<PasswordEntry>();
		if (_sessionPassword == null) return false;

		string? savedKeyFile = _store.KeyFilePath;
		string?[] keyFileCandidates = savedKeyFile == null ? new string?[] { null } : new string?[] { savedKeyFile, null };
		foreach (string? keyFile in keyFileCandidates)
		{
			try
			{
				entries = _store.OpenKeePass(path, _sessionPassword, keyFile);
				return true;
			}
			catch (Exception)
			{
			}
		}
		return false;
	}

	private void ImportKeePass_Click(object sender, RoutedEventArgs e)
	{
		OpenFileDialog fileDialog = new OpenFileDialog
		{
			Title = "Import KeePass database",
			Filter = "KeePass database (*.kdbx)|*.kdbx",
			CheckFileExists = true
		};
		if (fileDialog.ShowDialog(this) != true) return;

			KeePassCredentialsWindow credentials = new KeePassCredentialsWindow(isExport: false, windowTitle: "Unlock KeePass vault", initialVaultPath: fileDialog.FileName)
		{
			Owner = this
		};
		if (credentials.ShowDialog() != true) return;

		try
		{
			string databasePath = credentials.DatabasePath ?? fileDialog.FileName;
			using KeePassDatabase database = KeePassDatabase.Open(databasePath, credentials.Password, credentials.KeyFilePath);
			List<PasswordEntry> importedEntries = new List<PasswordEntry>();
			HashSet<string> importedFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			CollectKeePassGroup(database.RootGroup, "", isRoot: true, importedEntries, importedFolders);
			foreach (PasswordEntry entry in importedEntries)
			{
				entry.Id = Guid.NewGuid().ToString("N");
				entry.KeePassId = "";
			}
			if (importedEntries.Count == 0 && importedFolders.Count == 0)
			{
				MessageBox.Show(this, "The KeePass database contains no entries or folders to import.", "Nothing to import", MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}
			if (MessageBox.Show(this, $"Import {importedEntries.Count} entries from KeePass? Existing entries will not be overwritten.", "Import KeePass database", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
				return;

			foreach (string folder in importedFolders)
			{
				string? existingFolder = _folders.FirstOrDefault(existing => string.Equals(existing, folder, StringComparison.OrdinalIgnoreCase));
				if (existingFolder == null)
				{
					_folders.Add(folder);
					_store.Folders.Add(folder);
				}
				else
				{
					foreach (PasswordEntry entry in importedEntries.Where(entry => string.Equals(entry.Folder, folder, StringComparison.OrdinalIgnoreCase)))
						entry.Folder = existingFolder;
				}
			}
			foreach (PasswordEntry entry in importedEntries) _entries.Add(entry);
			_selectedFolder = null;
			FolderList.SelectedItem = null;
			SearchBox.Clear();
			SaveEntries();
			UpdateList();
			ShowToast($"Imported {importedEntries.Count} KeePass entries");
		}
		catch (Exception exception)
		{
			MessageBox.Show(this, exception.Message, "KeePass import failed", MessageBoxButton.OK, MessageBoxImage.Error);
		}
	}

	private static void CollectKeePassGroup(KeePassGroup group, string parentFolder, bool isRoot, List<PasswordEntry> entries, HashSet<string> folders)
	{
		string currentFolder = isRoot
			? parentFolder
			: string.IsNullOrEmpty(parentFolder) ? group.Name : $"{parentFolder}/{group.Name}";
		if (!isRoot && !string.IsNullOrWhiteSpace(currentFolder)) folders.Add(currentFolder);

		foreach (KeePassEntry entry in group.Entries)
		{
			entries.Add(new PasswordEntry
			{
				Name = entry.Title,
				Username = entry.UserName,
				Website = entry.Url,
				Password = entry.Password,
				Notes = entry.Notes,
				IsAutoType = AutoTypeEntryMarker.IsMarked(entry.Tags),
				Folder = currentFolder,
				UpdatedAt = entry.Times.LastModificationTime
			});
		}

		foreach (KeePassGroup child in group.Groups)
			CollectKeePassGroup(child, currentFolder, isRoot: false, entries, folders);
	}

	private void ExportKeePass_Click(object sender, RoutedEventArgs e)
	{
		SaveFileDialog fileDialog = new SaveFileDialog
		{
			Title = "Export KeePass database",
			Filter = "KeePass database (*.kdbx)|*.kdbx",
			FileName = "keepus-export.kdbx",
			DefaultExt = ".kdbx",
			AddExtension = true,
			OverwritePrompt = true
		};
		if (fileDialog.ShowDialog(this) != true) return;

		KeePassCredentialsWindow credentials = new KeePassCredentialsWindow(isExport: true)
		{
			Owner = this
		};
		if (credentials.ShowDialog() != true) return;

		try
		{
			_store.ExportKeePassAs(fileDialog.FileName, credentials.Password, credentials.KeyFilePath, _entries.ToList());
			ShowToast("KeePass database exported");
		}
		catch (Exception exception)
		{
			MessageBox.Show(this, exception.Message, "KeePass export failed", MessageBoxButton.OK, MessageBoxImage.Error);
		}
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

	private void SaveAs_Click(object sender, RoutedEventArgs e)
	{
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			Title = "Save KeePass database as",
			Filter = "KeePass database (*.kdbx)|*.kdbx",
			FileName = Path.GetFileName(_store.CurrentPath),
			InitialDirectory = Path.GetDirectoryName(_store.CurrentPath),
			DefaultExt = ".kdbx",
			AddExtension = true,
			OverwritePrompt = true
		};
		if (saveFileDialog.ShowDialog(this) != true)
		{
			return;
		}
		try
		{
			_store.SaveAs(saveFileDialog.FileName, _entries.ToList());
			UpdateVaultLocation();
			ShowToast("Vault saved to new file");
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, ex.Message, "Save As failed", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}

	public void RefreshGlobalShortcut()
	{
		if (_shortcutManager != null && !_shortcutManager.Register(UseCredentialsSettings.Shortcut))
		{
			ShowToast("Could not register shortcut");
		}
		if (_autoTypeShortcutManager != null && !_autoTypeShortcutManager.Register(AutoTypeSettings.Shortcut))
		{
			ShowToast("Could not register autotype shortcut");
		}
	}

	private void Settings_Click(object sender, RoutedEventArgs e)
	{
		_autoTypeKeyListener?.Stop();
		_shortcutManager?.Unregister();
		_autoTypeShortcutManager?.Unregister();
		SettingsWindow settingsWindow = new SettingsWindow
		{
			Owner = this
		};
		bool settingsSaved = settingsWindow.ShowDialog() == true;
		RefreshGlobalShortcut();
		if (!settingsSaved)
		{
			return;
		}
		if (string.IsNullOrEmpty(settingsWindow.NewVaultPassword))
		{
			return;
		}
		try
		{
			_store.ChangePassword(settingsWindow.NewVaultPassword, _entries.ToList());
			_sessionPassword = settingsWindow.NewVaultPassword;
			ShowToast("Master password changed");
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, "The master password could not be changed. " + ex.Message, "Change password failed", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}

	private void UpdateVaultLocation()
	{
		RefreshRecentVaults();
	}

	private void RefreshRecentVaults()
	{
		_updatingVaultSelector = true;
		_recentVaults.Clear();
		foreach (string path in _recentVaultsStore.Load())
		{
			_recentVaults.Add(new RecentVaultItem(path));
		}
		VaultLocationSelector.SelectedItem = _recentVaults.FirstOrDefault(vault =>
			string.Equals(vault.Path, _store.CurrentPath, StringComparison.OrdinalIgnoreCase));
		VaultLocationSelector.ToolTip = _store.CurrentPath;
		_updatingVaultSelector = false;
	}

	private void LockButton_Click(object sender, RoutedEventArgs e)
	{
		LockVault();
	}

	private void ShowToast(string message)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Expected Obj, but got Unknown
		ToastText.Text = message;
		Toast.Visibility = Visibility.Visible;
		DispatcherTimer? toastTimer = _toastTimer;
		if (toastTimer != null)
		{
			toastTimer.Stop();
		}
		_toastTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(2.4)
		};
		_toastTimer.Tick += (object? _, EventArgs _) =>
		{
			Toast.Visibility = Visibility.Collapsed;
			DispatcherTimer? toastTimer2 = _toastTimer;
			if (toastTimer2 != null)
			{
				toastTimer2.Stop();
			}
		};
		_toastTimer.Start();
	}

	private static ControlTemplate SettingsVaultSelectorTemplate_UNUSED()
	{
		FrameworkElementFactory toggle = new FrameworkElementFactory(typeof(System.Windows.Controls.Primitives.ToggleButton));
		toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.BackgroundProperty, ThemeManager.Brush("FieldBrush"));
		toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.ForegroundProperty, ThemeManager.Brush("InkBrush"));
		toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.BorderBrushProperty, ThemeManager.Brush("LineBrush"));
		toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.BorderThicknessProperty, new Thickness(1.0));
		toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.FocusableProperty, false);
		ControlTemplate toggleTemplate = new ControlTemplate(typeof(System.Windows.Controls.Primitives.ToggleButton));
		FrameworkElementFactory toggleBorder = new FrameworkElementFactory(typeof(Border));
		toggleBorder.SetValue(Border.NameProperty, "VaultToggleBorder");
		toggleBorder.SetValue(Border.BackgroundProperty, ThemeManager.Brush("FieldBrush"));
		toggleBorder.SetValue(Border.BorderBrushProperty, ThemeManager.Brush("LineBrush"));
		toggleBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1.0));
		toggleTemplate.VisualTree = toggleBorder;
		toggleTemplate.Triggers.Add(new Trigger
		{
			Property = System.Windows.Controls.Primitives.ToggleButton.IsMouseOverProperty,
			Value = true,
			Setters = { new Setter(Border.BackgroundProperty, ThemeManager.Brush("HoverBrush"), "VaultToggleBorder") }
		});
		toggleTemplate.Triggers.Add(new Trigger
		{
			Property = System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,
			Value = true,
			Setters = { new Setter(Border.BackgroundProperty, ThemeManager.Brush("SelectedBrush"), "VaultToggleBorder") }
		});
		toggle.SetValue(System.Windows.Controls.Primitives.ToggleButton.TemplateProperty, toggleTemplate);
		toggle.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, new System.Windows.Data.Binding("IsDropDownOpen")
		{
			RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(ComboBox), 1),
			Mode = System.Windows.Data.BindingMode.TwoWay
		});

		FrameworkElementFactory text = new FrameworkElementFactory(typeof(TextBlock));
		text.SetValue(TextBlock.MarginProperty, new Thickness(8.0, 6.0, 28.0, 6.0));
		text.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
		text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
		text.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("SelectionBoxItem.Name")
		{
			RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(ComboBox), 1)
		});
		text.SetBinding(System.Windows.Documents.TextElement.ForegroundProperty, new System.Windows.Data.Binding("Foreground")
		{
			RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(ComboBox), 1)
		});

		FrameworkElementFactory arrow = new FrameworkElementFactory(typeof(TextBlock));
		arrow.SetValue(TextBlock.TextProperty, "\uE70D");
		arrow.SetValue(TextBlock.FontFamilyProperty, new FontFamily("Segoe MDL2 Assets"));
		arrow.SetValue(TextBlock.FontSizeProperty, 10.0);
		arrow.SetValue(TextBlock.ForegroundProperty, ThemeManager.Brush("MutedBrush"));
		arrow.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Right);
		arrow.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
		arrow.SetValue(TextBlock.MarginProperty, new Thickness(0.0, 0.0, 9.0, 0.0));
		arrow.SetValue(TextBlock.IsHitTestVisibleProperty, false);

		FrameworkElementFactory popupBorder = new FrameworkElementFactory(typeof(Border));
		popupBorder.SetValue(Border.BackgroundProperty, ThemeManager.Brush("FieldBrush"));
		popupBorder.SetValue(Border.BorderBrushProperty, ThemeManager.Brush("LineBrush"));
		popupBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1.0));
		FrameworkElementFactory items = new FrameworkElementFactory(typeof(StackPanel));
		items.SetValue(StackPanel.IsItemsHostProperty, true);
		items.SetValue(StackPanel.BackgroundProperty, ThemeManager.Brush("FieldBrush"));
		items.SetResourceReference(FrameworkElement.StyleProperty, typeof(ComboBoxItem));
		popupBorder.AppendChild(items);

		FrameworkElementFactory popup = new FrameworkElementFactory(typeof(System.Windows.Controls.Primitives.Popup));
		popup.SetValue(System.Windows.Controls.Primitives.Popup.PlacementProperty, System.Windows.Controls.Primitives.PlacementMode.Bottom);
		popup.SetValue(System.Windows.Controls.Primitives.Popup.AllowsTransparencyProperty, true);
		popup.SetBinding(System.Windows.Controls.Primitives.Popup.IsOpenProperty, new System.Windows.Data.Binding("IsDropDownOpen")
		{
			RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(ComboBox), 1)
		});
		popup.AppendChild(popupBorder);

		FrameworkElementFactory grid = new FrameworkElementFactory(typeof(Grid));
		grid.AppendChild(toggle);
		grid.AppendChild(text);
		grid.AppendChild(arrow);
		grid.AppendChild(popup);
		return new ControlTemplate(typeof(ComboBox)) { VisualTree = grid };
	}

	private static string Initial(string name)
	{
		if (!string.IsNullOrWhiteSpace(name))
		{
			return name.Trim().Substring(0, 1).ToUpperInvariant();
		}
		return "?";
	}
}
