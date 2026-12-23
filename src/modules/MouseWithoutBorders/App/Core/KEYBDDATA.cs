// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

// <summary>
//     Package format/conversion.
// </summary>
// <history>
//     2008 created by Truong Do (ductdo).
//     2009-... modified by Truong Do (TruongDo).
//     2023- Included in PowerToys.
// </history>
namespace MouseWithoutBorders.Core;

[StructLayout(LayoutKind.Sequential)]
internal struct KEYBDDATA
{
    [SuppressMessage("StyleCop.CSharp.NamingRules", "SA1307:Accessible fields should begin with upper-case letter", Justification = "Same name as in winAPI")]
    internal int wVk;
    [SuppressMessage("StyleCop.CSharp.NamingRules", "SA1307:Accessible fields should begin with upper-case letter", Justification = "Same name as in winAPI")]
    internal int dwFlags;

    // The text a key types on the sending machine travels in bits that key codes and flags never use, so that the package
    // format stays the same: the first character in the high word of wVk, the second in the high word of dwFlags.
    internal const int MaxTextLength = 2;
    private const int DeadKeyFlag = 0x100;

    internal readonly int VirtualKey => wVk & 0xFFFF;

    internal readonly bool IsDeadKey => (dwFlags & DeadKeyFlag) != 0;

    internal readonly string Text
    {
        get
        {
            char first = (char)(wVk >>> 16);
            char second = (char)(dwFlags >>> 16);
            return first == 0 ? string.Empty : second == 0 ? first.ToString() : new string([first, second]);
        }
    }

    internal readonly KEYBDDATA WithText(string text, bool isDeadKey)
    {
        return new KEYBDDATA
        {
            wVk = VirtualKey | (text.Length > 0 ? text[0] << 16 : 0),
            dwFlags = (dwFlags & 0xFF) | (isDeadKey ? DeadKeyFlag : 0) | (text.Length > 1 ? text[1] << 16 : 0),
        };
    }
}
