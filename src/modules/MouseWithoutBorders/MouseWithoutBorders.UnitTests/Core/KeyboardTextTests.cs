// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Runtime.InteropServices;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MouseWithoutBorders.Class;
using MouseWithoutBorders.Core;

namespace MouseWithoutBorders.UnitTests.Core;

[TestClass]
[DoNotParallelize]
public sealed class KeyboardTextTests
{
    private const string UnitedStatesInternational = "00020409";
    private const string BrazilianAbnt = "00000416";

    private const int LeftShift = 0xA0;
    private const int LeftControl = 0xA2;
    private const int RightAlt = 0xA5;
    private const int LeftWindows = 0x5B;
    private const int Enter = 0x0D;
    private const int CapsLock = 0x14;

    // Physical keys, named after what they type on a US keyboard.
    private const int QuoteKey = 0x28;
    private const int SemicolonKey = 0x27;
    private const int SlashKey = 0x35;
    private const int LeftBracketKey = 0x1A;
    private const int TwoKey = 0x03;
    private const int SixKey = 0x07;
    private const int AKey = 0x1E;
    private const int CKey = 0x2E;
    private const int EKey = 0x12;
    private const int QKey = 0x10;
    private const int XKey = 0x2D;
    private const int SpaceKey = 0x39;
    private const int EnterKey = 0x1C;

    private static readonly List<IntPtr> LayoutsToUnload = [];
    private static IntPtr international;
    private static IntPtr brazilian;

    [ClassInitialize]
    public static void LoadLayouts(TestContext context)
    {
        international = LoadLayout(UnitedStatesInternational);
        brazilian = LoadLayout(BrazilianAbnt);
    }

    [ClassCleanup]
    public static void UnloadLayouts()
    {
        LayoutsToUnload.ForEach(layout => UnloadKeyboardLayout(layout));
    }

    [TestMethod]
    [DataRow(SemicolonKey, false, ";")]
    [DataRow(SemicolonKey, true, ":")]
    [DataRow(SlashKey, false, "/")]
    [DataRow(SlashKey, true, "?")]
    [DataRow(TwoKey, true, "@")]
    [DataRow(AKey, false, "a")]
    [DataRow(AKey, true, "A")]
    public void InternationalKeysTypeTheSameTextOnBrazilianLayout(int scanCode, bool shift, string expected)
    {
        Assert.AreEqual(expected, new TwoMachines(international, brazilian).Type((scanCode, shift)));
    }

    [TestMethod]
    [DataRow(SemicolonKey, false, "ç")]
    [DataRow(SemicolonKey, true, "Ç")]
    [DataRow(SlashKey, false, ";")]
    [DataRow(SlashKey, true, ":")]
    [DataRow(QKey, false, "q")]
    public void BrazilianKeysTypeTheSameTextOnInternationalLayout(int scanCode, bool shift, string expected)
    {
        Assert.AreEqual(expected, new TwoMachines(brazilian, international).Type((scanCode, shift)));
    }

    [TestMethod]
    [DataRow(QuoteKey, false, AKey, false, "á")]
    [DataRow(QuoteKey, false, AKey, true, "Á")]
    [DataRow(QuoteKey, false, CKey, false, "ç")]
    [DataRow(SixKey, true, EKey, false, "ê")]
    [DataRow(QuoteKey, false, SpaceKey, false, "'")]
    [DataRow(QuoteKey, false, XKey, false, "'x")]
    [DataRow(QuoteKey, false, EnterKey, false, "'\r")]
    public void InternationalDeadKeysCombineTheSameOnEveryLayout(int deadKey, bool deadKeyShift, int key, bool shift, string expected)
    {
        Assert.AreEqual(expected, new TwoMachines(international, brazilian).Type((deadKey, deadKeyShift), (key, shift)));
        Assert.AreEqual(expected, new TwoMachines(international, international).Type((deadKey, deadKeyShift), (key, shift)));
    }

    [TestMethod]
    [DataRow(QuoteKey, false, AKey, "ã")]
    [DataRow(QuoteKey, true, EKey, "ê")]
    [DataRow(LeftBracketKey, false, EKey, "é")]
    public void BrazilianDeadKeysCombineTheSameOnEveryLayout(int deadKey, bool deadKeyShift, int key, string expected)
    {
        Assert.AreEqual(expected, new TwoMachines(brazilian, international).Type((deadKey, deadKeyShift), (key, false)));
        Assert.AreEqual(expected, new TwoMachines(brazilian, brazilian).Type((deadKey, deadKeyShift), (key, false)));
    }

    [TestMethod]
    public void RepeatedDeadKeysTypeTheSameAsOnOneMachine()
    {
        string sameLayout = new TwoMachines(international, international).Type((QuoteKey, false), (QuoteKey, false), (AKey, false));
        string otherLayout = new TwoMachines(international, brazilian).Type((QuoteKey, false), (QuoteKey, false), (AKey, false));

        Assert.AreEqual("''a", sameLayout);
        Assert.AreEqual("''a", otherLayout);
    }

    [TestMethod]
    public void MatchingLayoutsReplayEveryKey()
    {
        var machines = new TwoMachines(international, international);
        _ = machines.Type((QuoteKey, false), (AKey, false), (SemicolonKey, true), (TwoKey, true), (SlashKey, false));

        Assert.AreEqual(0, machines.TextCount);
    }

    [TestMethod]
    public void AltGrTypesTheSameTextOnEveryLayout()
    {
        // AltGr+Q types ä on US International and / on the Brazilian layout.
        var toBrazilian = new TwoMachines(international, brazilian);
        toBrazilian.Press(LeftControl, RightAlt);
        Assert.AreEqual("ä", toBrazilian.Type((QKey, false)));

        var toInternational = new TwoMachines(brazilian, international);
        toInternational.Press(LeftControl, RightAlt);
        Assert.AreEqual("/", toInternational.Type((QKey, false)));
    }

    [TestMethod]
    [DataRow(LeftControl)]
    [DataRow(LeftWindows)]
    public void ShortcutsCarryNoText(int modifier)
    {
        var reader = new KeyboardText.Reader();
        reader.TrackModifier(modifier, isUp: false);
        Assert.AreEqual(string.Empty, reader.Read(ToVirtualKey(SemicolonKey, international), SemicolonKey, international, out _));

        reader.TrackModifier(modifier, isUp: true);
        Assert.AreEqual(";", reader.Read(ToVirtualKey(SemicolonKey, international), SemicolonKey, international, out _));
    }

    [TestMethod]
    [DataRow(CapsLock)]
    [DataRow(Enter)]
    [DataRow(LeftShift)]
    public void KeysWithoutTextAreReplayed(int virtualKey)
    {
        string text = new KeyboardText.Reader().Read(virtualKey, 0, international, out bool isDeadKey);

        Assert.AreEqual(string.Empty, text);
        Assert.IsFalse(isDeadKey);
        Assert.AreEqual(string.Empty, new KeyboardText.Writer().Convert(new KEYBDDATA { wVk = virtualKey }, new byte[256], false, brazilian, out bool replayKey));
        Assert.IsTrue(replayKey);
    }

    [TestMethod]
    public void CapsLockOfTheControlledMachineAppliesToTypedLetters()
    {
        KEYBDDATA key = new KEYBDDATA { wVk = ToVirtualKey(SemicolonKey, brazilian) }.WithText("ç", isDeadKey: false);

        Assert.AreEqual("Ç", new KeyboardText.Writer().Convert(key, new byte[256], capsLock: true, international, out bool replayKey));
        Assert.IsFalse(replayKey);
    }

    [TestMethod]
    public void KeyReleasesAreAlwaysReplayed()
    {
        KEYBDDATA key = new KEYBDDATA { wVk = 0xBA, dwFlags = (int)WM.LLKHF.UP }.WithText("ç", isDeadKey: false);

        Assert.AreEqual(string.Empty, new KeyboardText.Writer().Convert(key, new byte[256], false, international, out bool replayKey));
        Assert.IsTrue(replayKey);
    }

    [TestMethod]
    [DataRow("", false)]
    [DataRow("ç", false)]
    [DataRow("´", true)]
    [DataRow("'x", false)]
    [DataRow("\u20AC\uFFFD", false)]
    public void TextSurvivesThePackageWithoutChangingKeyOrFlags(string text, bool isDeadKey)
    {
        var sent = new DATA { Type = PackageType.Keyboard, Kd = new KEYBDDATA { wVk = 0xBA, dwFlags = 0x91 }.WithText(text, isDeadKey) };
        KEYBDDATA received = new DATA(sent.Bytes).Kd;

        Assert.AreEqual(text, received.Text);
        Assert.AreEqual(isDeadKey, received.IsDeadKey);
        Assert.AreEqual(0xBA, received.VirtualKey);
        Assert.AreEqual(0x91, received.dwFlags & 0xFF);
        Assert.AreEqual(0xBA, (short)received.wVk, "Versions without text support read the key code this way.");
    }

    [TestMethod]
    public void KeysFromVersionsWithoutTextAreReplayed()
    {
        Assert.AreEqual(string.Empty, new KeyboardText.Writer().Convert(new KEYBDDATA { wVk = 0xBA }, new byte[256], false, international, out bool replayKey));
        Assert.IsTrue(replayKey);
    }

    private static int ToVirtualKey(int scanCode, IntPtr layout) => (int)MapVirtualKeyEx((uint)scanCode, 1, layout);

    private static IntPtr LoadLayout(string name)
    {
        IntPtr[] loaded = new IntPtr[64];
        int count = GetKeyboardLayoutList(loaded.Length, loaded);
        IntPtr layout = LoadKeyboardLayout(name, 0x80);
        Assert.AreNotEqual(IntPtr.Zero, layout, $"Keyboard layout {name} is not available.");

        if (!loaded.Take(count).Contains(layout))
        {
            LayoutsToUnload.Add(layout);
        }

        return layout;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadKeyboardLayout(string pwszKLID, uint flags);

    [DllImport("user32.dll")]
    private static extern bool UnloadKeyboardLayout(IntPtr hkl);

    [DllImport("user32.dll")]
    private static extern int GetKeyboardLayoutList(int nBuff, IntPtr[] lpList);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKeyEx(uint uCode, uint uMapType, IntPtr dwhkl);

    /// <summary>
    /// Sends keys from one layout to another and collects what the controlled machine would type.
    /// </summary>
    private sealed class TwoMachines(IntPtr from, IntPtr to)
    {
        private readonly KeyboardText.Reader reader = new();
        private readonly KeyboardText.Writer writer = new();
        private readonly byte[] keyState = new byte[256];
        private (int VirtualKey, int ScanCode, byte[] KeyState)? pendingDeadKey;

        internal int TextCount { get; private set; }

        internal void Press(params int[] modifiers)
        {
            foreach (int modifier in modifiers)
            {
                SetModifier(modifier, isDown: true);
            }
        }

        internal string Type(params (int ScanCode, bool Shift)[] keys)
        {
            var typed = new StringBuilder();

            foreach ((int scanCode, bool shift) in keys)
            {
                SetModifier(LeftShift, shift);

                int virtualKey = ToVirtualKey(scanCode, from);
                string text = reader.Read(virtualKey, scanCode, from, out bool isDeadKey);
                KEYBDDATA key = new KEYBDDATA { wVk = virtualKey }.WithText(text, isDeadKey);

                string converted = writer.Convert(key, keyState, capsLock: false, to, out bool replayKey);
                TextCount += converted.Length;
                typed.Append(converted);

                if (replayKey)
                {
                    typed.Append(Replay(virtualKey, scanCode));
                }
            }

            return typed.ToString();
        }

        // Both machines share the keyboard state of one thread here, so this machine's pending accent is kept separately.
        private string Replay(int virtualKey, int scanCode)
        {
            char[] buffer = new char[8];

            if (pendingDeadKey is var (deadKey, deadKeyScanCode, deadKeyState))
            {
                _ = NativeMethods.ToUnicodeEx((uint)deadKey, (uint)deadKeyScanCode, deadKeyState, buffer, buffer.Length, 0, to);
            }

            int length = NativeMethods.ToUnicodeEx((uint)virtualKey, (uint)scanCode, keyState, buffer, buffer.Length, 0, to);
            pendingDeadKey = null;

            if (length < 0)
            {
                pendingDeadKey = (virtualKey, scanCode, (byte[])keyState.Clone());
                _ = NativeMethods.ToUnicodeEx(0x20, SpaceKey, new byte[256], new char[8], 8, 0, to);
            }

            return new string(buffer, 0, Math.Max(length, 0));
        }

        private void SetModifier(int modifier, bool isDown)
        {
            reader.TrackModifier(modifier, !isDown);
            keyState[modifier] = isDown ? (byte)0x80 : (byte)0;
            keyState[0x10] = keyState[LeftShift];
            keyState[0x11] = keyState[LeftControl];
            keyState[0x12] = keyState[RightAlt];
        }
    }
}
