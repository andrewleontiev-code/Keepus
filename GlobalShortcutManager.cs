using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace Keepus;

internal sealed class GlobalShortcutManager : IDisposable
{
	private const int WmHotkey = 0x0312;
	private const int ModAlt = 0x0001;
	private const int ModControl = 0x0002;
	private const int ModShift = 0x0004;
	private const int ModWin = 0x0008;
	private readonly IntPtr _windowHandle;
	private readonly HwndSource _source;
	private readonly Action _callback;
	private readonly int _id;
	private bool _registered;

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

	public GlobalShortcutManager(Window window, int id, Action callback)
	{
		_windowHandle = new WindowInteropHelper(window).EnsureHandle();
		_source = HwndSource.FromHwnd(_windowHandle)!;
		_source.AddHook(WndProc);
		_id = id;
		_callback = callback;
	}

	public bool Register(string shortcut)
	{
		Unregister();
		if (!TryParse(shortcut, out uint modifiers, out uint key))
		{
			return false;
		}
		_registered = RegisterHotKey(_windowHandle, _id, modifiers, key);
		return _registered;
	}

	public void Unregister()
	{
		if (_registered)
		{
			UnregisterHotKey(_windowHandle, _id);
			_registered = false;
		}
	}

	public static bool TryParse(string shortcut, out uint modifiers, out uint key)
	{
		modifiers = 0;
		key = 0;
		if (string.IsNullOrWhiteSpace(shortcut))
		{
			return false;
		}
		string[] parts = shortcut.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		foreach (string part in parts)
		{
			string token = part.ToUpperInvariant();
			switch (token)
			{
				case "CTRL":
				case "CONTROL": modifiers |= ModControl; break;
				case "ALT": modifiers |= ModAlt; break;
				case "SHIFT": modifiers |= ModShift; break;
				case "WIN":
				case "WINDOWS": modifiers |= ModWin; break;
				default:
					if (token.Length == 1 && char.IsLetterOrDigit(token[0]))
					{
						key = char.ToUpperInvariant(token[0]);
					}
					else if (token.StartsWith("F") && int.TryParse(token[1..], out int fNumber) && fNumber >= 1 && fNumber <= 24)
					{
						key = 0x70U + (uint)(fNumber - 1);
					}
					break;
			}
		}
		return modifiers != 0 && key != 0;
	}

	public static bool TryParseAutoTypeKey(string shortcut, out uint modifiers, out uint key)
	{
		return TryParseAutoTypeKeyCore(shortcut, out modifiers, out key);
	}

	private static bool TryParseAutoTypeKeyCore(string shortcut, out uint modifiers, out uint key)
	{
		modifiers = 0;
		key = 0;
		if (string.IsNullOrWhiteSpace(shortcut))
		{
			return false;
		}
		string[] parts = shortcut.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		bool keyFound = false;
		foreach (string part in parts)
		{
			string token = part.ToUpperInvariant();
			switch (token)
			{
				case "CTRL":
				case "CONTROL": modifiers |= ModControl; break;
				case "ALT": modifiers |= ModAlt; break;
				case "SHIFT": modifiers |= ModShift; break;
				case "WIN":
				case "WINDOWS": modifiers |= ModWin; break;
				default:
					if (keyFound)
					{
						return false;
					}
					if (token.Length == 1 && char.IsLetterOrDigit(token[0]))
					{
						key = char.ToUpperInvariant(token[0]);
					}
					else if (token.StartsWith("F") && int.TryParse(token[1..], out int fNumber) && fNumber >= 1 && fNumber <= 24)
					{
						key = 0x70U + (uint)(fNumber - 1);
					}
					else if (Enum.TryParse(part, ignoreCase: true, out Key parsedKey) &&
						Enum.IsDefined(typeof(Key), parsedKey) && !IsModifierKey(parsedKey) &&
						parsedKey != Key.None && parsedKey != Key.System)
					{
						int virtualKey = KeyInterop.VirtualKeyFromKey(parsedKey);
						if (virtualKey <= 0 || virtualKey > byte.MaxValue)
						{
							return false;
						}
						key = (uint)virtualKey;
					}
					else
					{
						return false;
					}
					keyFound = true;
					break;
			}
		}
		return keyFound && key != 0;
	}

	private static bool IsModifierKey(Key key)
	{
		return key == Key.LeftCtrl || key == Key.RightCtrl ||
			key == Key.LeftAlt || key == Key.RightAlt ||
			key == Key.LeftShift || key == Key.RightShift ||
			key == Key.LWin || key == Key.RWin;
	}

	private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
	{
		if (msg == WmHotkey && wParam.ToInt32() == _id)
		{
			handled = true;
			_callback();
		}
		return IntPtr.Zero;
	}

	public void Dispose()
	{
		Unregister();
		_source.RemoveHook(WndProc);
	}
}
