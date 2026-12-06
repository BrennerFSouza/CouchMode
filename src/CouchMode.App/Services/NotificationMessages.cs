using CouchMode.Core.Modes;

namespace CouchMode.App.Services;

public sealed record Notice(string Title, string Text, bool IsError);

/// <summary>Textos das notificações ao aplicar um modo (quadro 5b do design).</summary>
public static class NotificationMessages
{
    /// <param name="currentOutputName">Nome da saída de áudio padrão depois de aplicar (para "voltou para …").</param>
    public static Notice? For(Mode mode, ModeResult result, string? currentOutputName, bool notifySuccess = true)
    {
        var tv = string.Join(", ", mode.Displays.Where(r => r.Action == DisplayAction.On).Select(r => r.DisplayName));
        var audioName = mode.Audio.DeviceName ?? mode.Audio.DeviceId;

        switch (result.Status)
        {
            case ModeStatus.Cancelled:
                return null;
            case ModeStatus.Applied or ModeStatus.AlreadyApplied:
                if (!notifySuccess) return null;
                var title = result.Status == ModeStatus.Applied ? $"{mode.Name} ativado" : $"{mode.Name} já estava ativado";
                return new Notice(title, SuccessText(mode, currentOutputName), false);
            case ModeStatus.WaitingTimedOut:
                return new Notice($"{audioName} não apareceu",
                    "A tela continua ligada, mas a saída de áudio não apareceu a tempo. Abra o painel para tentar de novo.", true);
        }
        if (result.Reason == ModeReason.DisplayNotFound && tv.Length > 0)
            return new Notice($"{tv} não detectada", $"Não encontrei a {tv}. Confira o cabo HDMI e tente de novo.", true);
        return new Notice("Não foi possível aplicar o modo", result.Message, true);
    }

    private static string SuccessText(Mode mode, string? currentOutputName)
    {
        var parts = new List<string>();
        var on = mode.Displays.Where(r => r.Action == DisplayAction.On).Select(r => r.DisplayName).ToList();
        var off = mode.Displays.Where(r => r.Action == DisplayAction.Off).Select(r => r.DisplayName).ToList();
        if (on.Count > 0) parts.Add($"{string.Join(", ", on)} ligada.");
        if (off.Count > 0) parts.Add($"{string.Join(", ", off)} desligada.");
        switch (mode.Audio.Kind)
        {
            case AudioTargetKind.Device:
                var name = mode.Audio.DeviceName ?? mode.Audio.DeviceId;
                parts.Add(on.Count == 1 && on[0] == name ? "O som agora sai por ela." : $"O som agora sai por {name}.");
                break;
            case AudioTargetKind.Previous when currentOutputName is not null:
                parts.Add($"O som voltou para {currentOutputName}.");
                break;
        }
        return string.Join(" ", parts);
    }
}
