// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Globalization;

using MouseWithoutBorders.Class;

// <summary>
//     Keeps typed characters the same when the two machines use different keyboard layouts.
// </summary>
namespace MouseWithoutBorders.Core;

/// <summary>
/// The controlling machine sends the text a key types next to its virtual key code. The controlled machine only types that
/// text when its own layout would produce something else, so shortcuts and matching layouts still use the virtual key code.
/// </summary>
internal static class KeyboardText
{
    // Asks ToUnicodeEx not to change the keyboard state, which would break dead keys typed on this machine.
    private const uint KeepKeyboardState = 1 << 2;

    private const int KeyStateSize = 256;
    private const byte KeyDown = 0x80;
    private const uint SpaceKey = 0x20;

    /// <summary>
    /// Works out what each key types on the controlling machine.
    /// </summary>
    internal sealed class Reader
    {
        // Low-level hooks see keys before Windows updates the key state, and never for keys sent to another machine.
        private readonly byte[] modifiers = new byte[KeyStateSize];

        private int deadKey;
        private int deadKeyScanCode;
        private byte[] deadKeyModifiers;

        internal void TrackModifier(int vkCode, bool isUp)
        {
            if (!IsModifier(vkCode))
            {
                return;
            }

            modifiers[vkCode] = isUp ? (byte)0 : KeyDown;
            UpdateGenericModifiers(modifiers);
        }

        internal void Reset()
        {
            Array.Clear(modifiers);
            ResetDeadKey();
        }

        internal void ResetDeadKey()
        {
            deadKeyModifiers = null;
        }

        /// <summary>
        /// Returns the text typed by a key press, or an empty string if it types none (for example a shortcut).
        /// For a dead key this is its own accent. The key pressed after it returns the combined text.
        /// </summary>
        internal string Read(int vkCode, int scanCode, IntPtr layout, out bool isDeadKey)
        {
            isDeadKey = false;

            if (IsModifier(vkCode) || !TypesText(modifiers))
            {
                return string.Empty;
            }

            char[] buffer = new char[8];

            if (deadKeyModifiers != null)
            {
                // Replay the dead key so that this layout does the combining. The second call uses up the pending accent.
                _ = NativeMethods.ToUnicodeEx((uint)deadKey, (uint)deadKeyScanCode, deadKeyModifiers, buffer, buffer.Length, 0, layout);
                int combined = NativeMethods.ToUnicodeEx((uint)vkCode, (uint)scanCode, modifiers, buffer, buffer.Length, 0, layout);

                if (combined != 0)
                {
                    deadKeyModifiers = null;
                }

                if (combined <= 0)
                {
                    ClearPendingAccent(layout);
                }

                if (combined >= 0)
                {
                    return ToText(buffer, combined);
                }
            }

            int length = NativeMethods.ToUnicodeEx((uint)vkCode, (uint)scanCode, modifiers, buffer, buffer.Length, KeepKeyboardState, layout);

            if (length < 0)
            {
                isDeadKey = true;
                deadKey = vkCode;
                deadKeyScanCode = scanCode;
                deadKeyModifiers = (byte[])modifiers.Clone();
                return ToText(buffer, 1);
            }

            return ToText(buffer, length);
        }

        private static void ClearPendingAccent(IntPtr layout)
        {
            char[] buffer = new char[8];
            _ = NativeMethods.ToUnicodeEx(SpaceKey, 0, new byte[KeyStateSize], buffer, buffer.Length, 0, layout);
        }

        private static string ToText(char[] buffer, int length)
        {
            // Enter, Tab, Backspace and Escape work the same on every layout. After a dead key they still release its accent.
            if (length <= 0 || char.IsControl(buffer[0]))
            {
                return string.Empty;
            }

            return new string(buffer, 0, Math.Min(length, KEYBDDATA.MaxTextLength));
        }
    }

    /// <summary>
    /// Decides on the controlled machine whether a key can be replayed as is or has to be typed as text.
    /// </summary>
    internal sealed class Writer
    {
        private bool deadKeyReplayed;

        internal void Reset()
        {
            deadKeyReplayed = false;
        }

        /// <summary>
        /// Returns the text to type for a key, if any, and whether the key itself has to be replayed as well.
        /// </summary>
        internal string Convert(KEYBDDATA key, byte[] keyState, bool capsLock, IntPtr layout, out bool replayKey)
        {
            replayKey = true;
            string text = key.Text;

            // Key releases are always replayed, so that no key can get stuck.
            if (text.Length == 0 || (key.dwFlags & (int)WM.LLKHF.UP) != 0)
            {
                return string.Empty;
            }

            if (deadKeyReplayed)
            {
                // Windows combines the accent on this machine. Asking what this key types would discard that accent.
                deadKeyReplayed = false;
                return string.Empty;
            }

            char[] buffer = new char[8];
            uint scanCode = NativeMethods.MapVirtualKey((uint)key.VirtualKey, 0);
            int length = NativeMethods.ToUnicodeEx((uint)key.VirtualKey, scanCode, keyState, buffer, buffer.Length, KeepKeyboardState, layout);

            if (key.IsDeadKey)
            {
                // Without a matching dead key here there is nothing to type yet. The next key carries the combined text.
                deadKeyReplayed = length < 0 && buffer[0] == text[0];
                replayKey = deadKeyReplayed;
                return string.Empty;
            }

            if (length > 0 && text == new string(buffer, 0, length))
            {
                return string.Empty;
            }

            if (char.IsControl(text[^1]))
            {
                text = text[..^1];
            }
            else
            {
                replayKey = false;
            }

            return capsLock ? SwapCase(text) : text;
        }

        private static string SwapCase(string text)
        {
            return string.Create(text.Length, text, (result, source) =>
            {
                for (int i = 0; i < source.Length; i++)
                {
                    result[i] = char.IsUpper(source[i])
                        ? char.ToLower(source[i], CultureInfo.InvariantCulture)
                        : char.ToUpper(source[i], CultureInfo.InvariantCulture);
                }
            });
        }
    }

    /// <summary>
    /// Gets the keyboard layout of the window that receives the keyboard input.
    /// </summary>
    internal static IntPtr GetActiveLayout()
    {
        uint threadId = NativeMethods.GetWindowThreadProcessId(NativeMethods.GetForegroundWindow(), out _);
        return NativeMethods.GetKeyboardLayout(threadId);
    }

    /// <summary>
    /// Gets which modifier keys are down on this machine, in the format used by ToUnicodeEx.
    /// </summary>
    internal static byte[] GetModifierState()
    {
        byte[] keyState = new byte[KeyStateSize];

        foreach (VK key in new[] { VK.LSHIFT, VK.RSHIFT, VK.LCONTROL, VK.RCONTROL, VK.LMENU, VK.RMENU })
        {
            if ((NativeMethods.GetAsyncKeyState((IntPtr)key) & 0x8000) != 0)
            {
                keyState[(int)key] = KeyDown;
            }
        }

        UpdateGenericModifiers(keyState);
        return keyState;
    }

    internal static bool IsDown(byte[] keyState, VK key)
    {
        return (keyState[(int)key] & KeyDown) != 0;
    }

    private static void UpdateGenericModifiers(byte[] keyState)
    {
        keyState[(int)VK.SHIFT] = (byte)(keyState[(int)VK.LSHIFT] | keyState[(int)VK.RSHIFT]);
        keyState[(int)VK.CONTROL] = (byte)(keyState[(int)VK.LCONTROL] | keyState[(int)VK.RCONTROL]);
        keyState[(int)VK.MENU] = (byte)(keyState[(int)VK.LMENU] | keyState[(int)VK.RMENU]);
    }

    private static bool IsModifier(int vkCode)
    {
        return (VK)vkCode is VK.LSHIFT or VK.RSHIFT or VK.LCONTROL or VK.RCONTROL or VK.LMENU or VK.RMENU or VK.LWIN or VK.RWIN;
    }

    // Ctrl, Alt and Win start shortcuts, except for AltGr, which Windows reports as Ctrl + right Alt.
    private static bool TypesText(byte[] keyState)
    {
        if (IsDown(keyState, VK.LWIN) || IsDown(keyState, VK.RWIN))
        {
            return false;
        }

        bool ctrl = IsDown(keyState, VK.CONTROL);
        return ctrl ? IsDown(keyState, VK.RMENU) : !IsDown(keyState, VK.MENU);
    }
}
