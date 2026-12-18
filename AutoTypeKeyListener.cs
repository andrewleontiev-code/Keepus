using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Keepus;

internal sealed class AutoTypeKeyListener : IDisposable
{
	private const int WmHotkey = 0x0312;
	private const int CancelId = 0x4B60;
	private const int FirstEntryId = 0x4B61;
	private const uint VkEscape = 0x1B;
	private readonly IntPtr _windowHandle;
	private readonly HwndSource _source;
	private readonly Action<PasswordEntry> _onEntryKey;
	private readonly Action _onCancel;
	private readonly Dictionary<int, PasswordEntry> _entriesById = new Dictionary<int, PasswordEntry>();
	private readonly List<int> _registeredIds = new List<int>();
	private bool _cancelRegistered;

	public bool IsListening => _cancelRegistered;

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

	public AutoTypeKeyListener(Window window, Action<PasswordEntry> onEntryKey, Action onCancel)
	{
		_windowHandle = new WindowInteropHelper(window).EnsureHandle();
		_source = HwndSource.FromHwnd(_windowHandle)!;
		_source.AddHook(WndProc);
		_onEntryKey = onEntryKey;
		_onCancel = onCancel;
	}

	public bool TryStart(IEnumerable<PasswordEntry> entries, out string error)
	{
		Stop();
		error = "";
		List<PasswordEntry> autoTypeEntries = entries.Where(entry => entry.IsAutoType).ToList();
		if (autoTypeEntries.Count == 0)
		{
			error = "No autotype entries are available.";
			return false;
		}

		Dictionary<(uint Modifiers, uint Key), PasswordEntry> entriesByKey = new Dictionary<(uint, uint), PasswordEntry>();
		foreach (PasswordEntry entry in autoTypeEntries)
		{
			if (string.IsNullOrEmpty(entry.Password))
			{
				error = $"The autotype text for '{entry.Name}' is empty.";
				return false;
			}
			if (!GlobalShortcutManager.TryParseAutoTypeKey(entry.Username, out uint modifiers, out uint key))
			{
				error = $"The key for '{entry.Name}' is invalid.";
				return false;
			}
			if (modifiers == 0 && key == VkEscape)
			{
				error = "Escape is reserved to cancel autotype.";
				return false;
			}
			if (!entriesByKey.TryAdd((modifiers, key), entry))
			{
				error = $"More than one autotype entry uses the key '{entry.Username}'.";
				return false;
			}
		}

		if (!RegisterHotKey(_windowHandle, CancelId, 0, VkEscape))
		{
			error = "Could not register Escape to cancel autotype.";
			return false;
		}
		_cancelRegistered = true;

		int id = FirstEntryId;
		foreach (KeyValuePair<(uint Modifiers, uint Key), PasswordEntry> item in entriesByKey)
		{
			if (!RegisterHotKey(_windowHandle, id, item.Key.Modifiers, item.Key.Key))
			{
				error = $"Could not listen for the key '{item.Value.Username}'.";
				Stop();
				return false;
			}
			_registeredIds.Add(id);
			_entriesById.Add(id, item.Value);
			id++;
		}
		return true;
	}

	public void Stop()
	{
		foreach (int id in _registeredIds)
		{
			UnregisterHotKey(_windowHandle, id);
		}
		_registeredIds.Clear();
		_entriesById.Clear();
		if (_cancelRegistered)
		{
			UnregisterHotKey(_windowHandle, CancelId);
			_cancelRegistered = false;
		}
	}

	private IntPtr WndProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
	{
		if (message != WmHotkey)
		{
			return IntPtr.Zero;
		}
		int id = wParam.ToInt32();
		if (id == CancelId && _cancelRegistered)
		{
			handled = true;
			Stop();
			_onCancel();
			return IntPtr.Zero;
		}
		if (_entriesById.TryGetValue(id, out PasswordEntry? entry))
		{
			handled = true;
			Stop();
			_onEntryKey(entry);
		}
		return IntPtr.Zero;
	}

	public void Dispose()
	{
		Stop();
		_source.RemoveHook(WndProc);
	}
}
