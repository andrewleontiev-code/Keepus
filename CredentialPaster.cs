using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace Keepus;

internal static class CredentialPaster
{
	private const uint KeyEventUnicode = 0x0004;
	private const uint KeyEventKeyUp = 0x0002;
	private const byte VkTab = 0x09;
	private const byte VkControl = 0x11;
	private const byte VkMenu = 0x12;
	private const byte VkShift = 0x10;
	private const byte VkLWin = 0x5B;
	private const byte VkReturn = 0x0D;

	[DllImport("user32.dll", SetLastError = true)]
	private static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, UIntPtr extraInfo);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern uint SendInput(uint inputCount, [In] Input[] inputs, int inputSize);

	[StructLayout(LayoutKind.Sequential)]
	private struct Input
	{
		public uint Type;
		public InputUnion Data;
	}

	[StructLayout(LayoutKind.Explicit)]
	private struct InputUnion
	{
		[FieldOffset(0)]
		public MouseInput Mouse;

		[FieldOffset(0)]
		public KeyboardInput Keyboard;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct MouseInput
	{
		public int X;
		public int Y;
		public uint MouseData;
		public uint Flags;
		public uint Time;
		public UIntPtr ExtraInfo;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct KeyboardInput
	{
		public ushort VirtualKey;
		public ushort ScanCode;
		public uint Flags;
		public uint Time;
		public UIntPtr ExtraInfo;
	}

	public static void Paste(string username, string password, string shortcut)
	{
		ReleaseShortcutKeys(shortcut, allowStandaloneKey: false);
		Thread.Sleep(60);
		SendText(username);
		Thread.Sleep(40);
		SendTab();
		Thread.Sleep(40);
		SendText(password);
		Thread.Sleep(40);
		SendEnter();
	}

	public static void TypeText(string text, string shortcut)
	{
		ReleaseShortcutKeys(shortcut, allowStandaloneKey: true);
		Thread.Sleep(60);
		SendText(text);
	}

	private static void ReleaseShortcutKeys(string shortcut, bool allowStandaloneKey)
	{
		uint modifiers;
		uint key;
		bool parsed = allowStandaloneKey
			? GlobalShortcutManager.TryParseAutoTypeKey(shortcut, out modifiers, out key)
			: GlobalShortcutManager.TryParse(shortcut, out modifiers, out key);
		if (parsed)
		{
			if ((modifiers & 0x0002) != 0) ReleaseKey(VkControl);
			if ((modifiers & 0x0001) != 0) ReleaseKey(VkMenu);
			if ((modifiers & 0x0004) != 0) ReleaseKey(VkShift);
			if ((modifiers & 0x0008) != 0) ReleaseKey(VkLWin);
			if (key != 0) ReleaseKey((byte)key);
		}
	}

	private static void ReleaseKey(byte key)
	{
		keybd_event(key, 0, KeyEventKeyUp, UIntPtr.Zero);
	}

	private static void SendText(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		List<Input> inputs = new List<Input>(text.Length * 2);
		for (int index = 0; index < text.Length; index++)
		{
			char character = text[index];
			if (character == '\r' || character == '\n')
			{
				if (character == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
				{
					index++;
				}
				inputs.Add(CreateKeyInput(VkReturn, 0));
				inputs.Add(CreateKeyInput(VkReturn, KeyEventKeyUp));
				continue;
			}
			inputs.Add(CreateUnicodeInput(character, KeyEventUnicode));
			inputs.Add(CreateUnicodeInput(character, KeyEventUnicode | KeyEventKeyUp));
		}
		Input[] inputArray = inputs.ToArray();
		uint sent = SendInput((uint)inputArray.Length, inputArray, Marshal.SizeOf<Input>());
		if (sent != inputArray.Length)
		{
			int errorCode = Marshal.GetLastWin32Error();
			string details = errorCode == 0
				? $"Windows accepted only {sent} of {inputArray.Length} input events."
				: new Win32Exception(errorCode).Message;
			throw new InvalidOperationException("Could not type the requested text. " + details);
		}
	}

	private static Input CreateKeyInput(ushort virtualKey, uint flags)
	{
		return new Input
		{
			Type = 1,
			Data = new InputUnion
			{
				Keyboard = new KeyboardInput
				{
					VirtualKey = virtualKey,
					Flags = flags
				}
			}
		};
	}

	private static Input CreateUnicodeInput(char character, uint flags)
	{
		return new Input
		{
			Type = 1,
			Data = new InputUnion
			{
				Keyboard = new KeyboardInput
				{
					ScanCode = character,
					Flags = flags
				}
			}
		};
	}

	private static void SendEnter()
	{
		keybd_event(VkReturn, 0, 0, UIntPtr.Zero);
		keybd_event(VkReturn, 0, KeyEventKeyUp, UIntPtr.Zero);
	}

	private static void SendTab()
	{
		keybd_event(VkTab, 0, 0, UIntPtr.Zero);
		keybd_event(VkTab, 0, KeyEventKeyUp, UIntPtr.Zero);
	}
}
