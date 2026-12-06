namespace CouchMode.App.Services;

/// <summary>As duas entradas do registro do usuário que controlam o início com o Windows.</summary>
public interface IStartupRegistry
{
    /// <summary>Comando em HKCU\...\Run; null remove.</summary>
    string? Command { get; set; }

    /// <summary>Decisão do Gerenciador de Tarefas (StartupApproved\Run); null remove.</summary>
    byte[]? Approval { get; set; }
}

/// <summary>Iniciar com o Windows, por usuário e sem administrador (ADR 0009).</summary>
public class StartupService(IStartupRegistry registry, string exePath, Func<string, bool> fileExists)
{
    /// <summary>Registrado e não desativado no Gerenciador de Tarefas (que grava um primeiro byte ímpar).</summary>
    public bool IsEnabled => registry.Command is not null
        && (registry.Approval is not [var first, ..] || (first & 1) == 0);

    public void SetEnabled(bool enabled)
    {
        registry.Command = enabled ? Quoted : null;
        registry.Approval = null;
    }

    /// <summary>O .exe portátil pode mudar de pasta: se o registrado sumiu, aponta para este.</summary>
    public void RepairPath()
    {
        if (registry.Command is { } command && !fileExists(command.Trim('"'))) registry.Command = Quoted;
    }

    private string Quoted => $"\"{exePath}\"";
}
