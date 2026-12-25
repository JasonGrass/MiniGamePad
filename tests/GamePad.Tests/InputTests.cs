using GamePad.Controller;
using Xunit;
using Pad = GamePad.Controller.SimplePadButtonType;

namespace GamePad.Tests;

public sealed class InputTests
{
    [Theory]
    [InlineData(0, 0, 4, Pad.Down, -1)]
    [InlineData(-1, 9, 4, Pad.Right, 0)]
    [InlineData(0, 9, 4, Pad.Left, 0)]
    [InlineData(8, 9, 4, Pad.Right, 8)]
    [InlineData(3, 9, 4, Pad.Right, 4)]
    [InlineData(6, 9, 4, Pad.Down, 8)]
    [InlineData(8, 9, 4, Pad.Down, 8)]
    [InlineData(8, 9, 4, Pad.Up, 4)]
    [InlineData(0, 11, 7, Pad.Up, 0)]
    [InlineData(1, 11, 7, Pad.Down, 8)]
    public void GridMovesByVisibleColumns(int current, int count, int columns, Pad button, int expected) =>
        Assert.Equal(expected, LibraryNavigation.Move(current, count, columns, button));

    [Theory]
    [InlineData(1, 0, 0, Pad.Up)]
    [InlineData(2, 0, 0, Pad.Down)]
    [InlineData(4, 0, 0, Pad.Left)]
    [InlineData(8, 0, 0, Pad.Right)]
    [InlineData(0, -32768, 0, Pad.Left)]
    [InlineData(0, 20000, 21000, Pad.Up)]
    [InlineData(0, 12000, 300, Pad.None)]
    [InlineData(0x1008, 0, 0, Pad.A)]
    [InlineData(0x2000, 32767, 0, Pad.B)]
    [InlineData(0x4000, 0, 0, Pad.X)]
    [InlineData(0x8000, 0, 0, Pad.Y)]
    [InlineData(0x10, 0, 0, Pad.Start)]
    [InlineData(0x400, 0, 0, Pad.Home)]
    public void NativeStatesProduceCommands(int buttons, int x, int y, Pad expected) =>
        Assert.Equal(expected, new PadInput().Read((ushort)buttons, x, y, 0));

    [Fact]
    public void RightBumperAndTriggerFireOnceUntilReleased()
    {
        var pad = new PadInput();
        Assert.Equal(Pad.RB, pad.Read(0x200, 0, 0, 0));
        Assert.Equal(Pad.None, pad.Read(0x200, 0, 0, 500));
        Assert.Equal(Pad.None, pad.Read(0, 0, 0, 600, 20));
        Assert.Equal(Pad.RT, pad.Read(0, 0, 0, 650, 180));
        Assert.Equal(Pad.None, pad.Read(0, 0, 0, 1100, 255));
        Assert.Equal(Pad.None, pad.Read(0, 0, 0, 1200, 75));
        Assert.Equal(Pad.None, pad.Read(0, 0, 0, 1250, 150));
        Assert.Equal(Pad.None, pad.Read(0, 0, 0, 1300, 10));
        Assert.Equal(Pad.RT, pad.Read(0, 0, 0, 1400, 255));
        Assert.Equal(Pad.B, pad.Read(0x2000, 0, 0, 1500, 255));
    }

    [Fact]
    public void FavoriteRequiresAReleaseBeforeTogglingAgain()
    {
        var pad = new PadInput();
        Assert.Equal(Pad.X, pad.Read(0x4000, 0, 0, 0));
        Assert.Equal(Pad.None, pad.Read(0x4000, 0, 0, 900));
        Assert.Equal(Pad.None, pad.Read(0, 0, 0, 950));
        Assert.Equal(Pad.X, pad.Read(0x4000, 0, 0, 1000));
    }

    [Fact]
    public void DirectionsRepeatAndConfirmOnlyFiresOncePerPress()
    {
        var pad = new PadInput();
        Assert.Equal(Pad.Down, pad.Read(2, 0, 0, 0));
        Assert.Equal(Pad.None, pad.Read(2, 0, 0, 350));
        Assert.Equal(Pad.Down, pad.Read(2, 0, 0, 400));
        Assert.Equal(Pad.Down, pad.Read(2, 0, 0, 550));
        Assert.Equal(Pad.A, pad.Read(0x1000, 0, 0, 570));
        Assert.Equal(Pad.None, pad.Read(0x1000, 0, 0, 1200));
        Assert.Equal(Pad.None, pad.Read(0, 0, 0, 1400));
        Assert.Equal(Pad.A, pad.Read(0x1000, 0, 0, 1420));
    }
}
