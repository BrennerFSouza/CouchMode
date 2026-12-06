using ScreenSound.App.Services;
using ScreenSound.Core.Modes;

namespace ScreenSound.App.Tests;

public class NotificationMessagesTests
{
    private static readonly Mode Tv = new("tv", "Modo TV", [new DisplayRule("tv", "Panasonic-TV", DisplayAction.On)], null,
        new AudioTarget(AudioTargetKind.Device, null, "Panasonic-TV"));
    private static readonly Mode Normal = new("normal", "Modo normal", [new DisplayRule("tv", "Panasonic-TV", DisplayAction.Off)], null,
        new AudioTarget(AudioTargetKind.Previous));

    private static ModeResult R(ModeStatus s, ModeReason r = ModeReason.None, string msg = "") => new(s, r, msg, []);

    [Fact]
    public void Tv_applied_says_the_tv_is_on_and_sound_comes_out_of_it()
    {
        var n = NotificationMessages.For(Tv, R(ModeStatus.Applied), "Panasonic-TV")!;
        Assert.Equal("Modo TV ativado", n.Title);
        Assert.Equal("Panasonic-TV ligada. O som agora sai por ela.", n.Text);
        Assert.False(n.IsError);
    }

    [Fact]
    public void Normal_applied_says_the_tv_is_off_and_names_the_restored_output()
    {
        var n = NotificationMessages.For(Normal, R(ModeStatus.Applied), "Razer Kraken (Game)")!;
        Assert.Equal("Modo normal ativado", n.Title);
        Assert.Equal("Panasonic-TV desligada. O som voltou para Razer Kraken (Game).", n.Text);
    }

    [Fact]
    public void Display_not_found_is_an_error_notice_with_the_hdmi_hint()
    {
        var n = NotificationMessages.For(Tv, R(ModeStatus.Error, ModeReason.DisplayNotFound), null)!;
        Assert.True(n.IsError);
        Assert.Equal("Panasonic-TV não detectada", n.Title);
        Assert.Equal("Não encontrei a Panasonic-TV. Confira o cabo HDMI e tente de novo.", n.Text);
    }

    [Fact]
    public void Audio_timeout_keeps_the_screen_on_and_other_errors_carry_the_message()
    {
        var t = NotificationMessages.For(Tv, R(ModeStatus.WaitingTimedOut, ModeReason.AudioDeviceNotAppeared), null)!;
        Assert.True(t.IsError);
        Assert.Contains("A tela continua ligada", t.Text);

        var e = NotificationMessages.For(Tv, R(ModeStatus.Error, ModeReason.DisplayFailed, "falhou"), null)!;
        Assert.Equal("Não foi possível aplicar o modo", e.Title);
        Assert.Equal("falhou", e.Text);
    }

    [Fact]
    public void Cancelled_has_no_notice()
    {
        Assert.Null(NotificationMessages.For(Tv, R(ModeStatus.Cancelled), null));
    }
}
