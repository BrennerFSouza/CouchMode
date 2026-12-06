using ScreenSound.Core.Audio;

namespace ScreenSound.Core.Tests;

public class VirtualAudioDetectorTests
{
    [Theory]
    [InlineData("{0.0.0.00000000}.{aaa}", "Steam Streaming Speakers")]
    [InlineData("{0.0.0.00000000}.{bbb}", "Speakers (Virtual Desktop Audio)")]
    [InlineData("{0.0.0.00000000}.{ccc}", "Parsec Virtual Audio")]
    [InlineData("{0.0.0.00000000}.{ddd}", "CABLE Input (VB-Audio Virtual Cable)")]
    [InlineData("{0.0.0.00000000}.{eee}", "Voicemeeter Input (VB-Audio Voicemeeter VAIO)")]
    [InlineData("{0.0.0.00000000}.{fff}", "Remote Audio")]
    public void Detects_virtual_outputs(string id, string name)
    {
        Assert.True(VirtualAudioDetector.IsVirtual(id, name));
    }

    [Theory]
    [InlineData("{0.0.0.00000000}.{a}", "Razer Kraken TE (Game)")]
    [InlineData("{0.0.0.00000000}.{b}", "KG241Q S (NVIDIA High Definition Audio)")]
    [InlineData("{0.0.0.00000000}.{c}", "Panasonic-TV (NVIDIA High Definition Audio)")]
    [InlineData("{0.0.0.00000000}.{d}", "Alto-falantes (Realtek High Definition Audio)")]
    public void Real_outputs_are_not_virtual(string id, string name)
    {
        Assert.False(VirtualAudioDetector.IsVirtual(id, name));
    }
}
