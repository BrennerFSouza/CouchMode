using ScreenSound.Core.Displays;

namespace ScreenSound.Core.Tests;

public class VirtualDisplayDetectorTests
{
    [Theory]
    [InlineData(@"\\?\DISPLAY#PSCCDD0#5&1234&0&UID256#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}", "Parsec Virtual Display")]
    [InlineData(@"\\?\DISPLAY#VDD0000#5&1234&0&UID257#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}", "Virtual Desktop Monitor")]
    [InlineData(@"\\?\DISPLAY#ANY#1&2&3#{guid}", "Virtual Desktop Monitor")]
    public void Detects_virtual_displays(string devicePath, string name)
    {
        Assert.True(VirtualDisplayDetector.IsVirtual(devicePath, name));
    }

    [Theory]
    [InlineData(@"\\?\DISPLAY#SAM0A2B#5&1&0&UID1#{guid}", "S22C300")]
    [InlineData(@"\\?\DISPLAY#MEI0001#5&1&0&UID2#{guid}", "Panasonic-TV")]
    [InlineData(@"\\?\DISPLAY#AOC2402#5&1&0&UID3#{guid}", "KG241Q S")]
    public void Real_displays_are_not_virtual(string devicePath, string name)
    {
        Assert.False(VirtualDisplayDetector.IsVirtual(devicePath, name));
    }
}
