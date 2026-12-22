// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.VisualStudio.TestTools.UnitTesting;
using MouseWithoutBorders.Class;

using static MouseWithoutBorders.Class.NativeMethods;

namespace MouseWithoutBorders.UnitTests.Class;

[TestClass]
public sealed class InputSimulationTests
{
    [TestMethod]
    [DataRow((int)MOUSEEVENTF.LEFTDOWN, (int)MOUSEEVENTF.RIGHTDOWN)]
    [DataRow((int)MOUSEEVENTF.LEFTUP, (int)MOUSEEVENTF.RIGHTUP)]
    [DataRow((int)MOUSEEVENTF.RIGHTDOWN, (int)MOUSEEVENTF.LEFTDOWN)]
    [DataRow((int)MOUSEEVENTF.RIGHTUP, (int)MOUSEEVENTF.LEFTUP)]
    [DataRow((int)(MOUSEEVENTF.MOVE | MOUSEEVENTF.LEFTDOWN), (int)(MOUSEEVENTF.MOVE | MOUSEEVENTF.RIGHTDOWN))]
    public void LeftAndRightAreExchangedWhenButtonsAreSwapped(int flags, int expected)
    {
        Assert.AreEqual(expected, InputSimulation.ToPhysicalMouseButtons(flags, buttonsSwapped: true));
    }

    [TestMethod]
    [DataRow((int)(MOUSEEVENTF.MOVE | MOUSEEVENTF.ABSOLUTE))]
    [DataRow((int)MOUSEEVENTF.MIDDLEDOWN)]
    [DataRow((int)MOUSEEVENTF.MIDDLEUP)]
    [DataRow((int)MOUSEEVENTF.XDOWN)]
    [DataRow((int)MOUSEEVENTF.XUP)]
    [DataRow((int)MOUSEEVENTF.WHEEL)]
    [DataRow((int)MOUSEEVENTF.HWHEEL)]
    public void OtherMouseInputIsUnchangedWhenButtonsAreSwapped(int flags)
    {
        Assert.AreEqual(flags, InputSimulation.ToPhysicalMouseButtons(flags, buttonsSwapped: true));
    }

    [TestMethod]
    [DataRow((int)MOUSEEVENTF.LEFTDOWN)]
    [DataRow((int)MOUSEEVENTF.LEFTUP)]
    [DataRow((int)MOUSEEVENTF.RIGHTDOWN)]
    [DataRow((int)MOUSEEVENTF.RIGHTUP)]
    public void ButtonsAreUnchangedWhenButtonsAreNotSwapped(int flags)
    {
        Assert.AreEqual(flags, InputSimulation.ToPhysicalMouseButtons(flags, buttonsSwapped: false));
    }
}
