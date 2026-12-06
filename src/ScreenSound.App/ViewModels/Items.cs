namespace ScreenSound.App.ViewModels;

public sealed record ModeCard(string Id, string Name, string Subtitle, bool IsActive, bool IsPending)
{
    public string Icon => Subtitle.StartsWith("Telas +") ? "tv" : "monitor";
    public string ShownSubtitle => IsPending ? "Ativando…" : Subtitle;
}

/// <param name="CanToggle">Falso para a tela principal, para telas indisponíveis e enquanto se aplica um modo.</param>
/// <param name="Icon">"tv" para telas que algum modo liga/desliga; "monitor" para as demais.</param>
public sealed record DisplayItem(
    string Id, string Name, string Status, bool IsOn, bool IsPrimary, bool CanToggle,
    bool IsUnavailable = false, string Icon = "monitor");

/// <param name="Icon">Palpite pelo nome: "tv", "headphones" ou "speaker".</param>
public sealed record AudioItem(string Id, string Name, string Subtitle, bool IsCurrent, string Icon = "speaker");
