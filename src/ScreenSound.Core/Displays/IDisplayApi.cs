namespace ScreenSound.Core.Displays;

/// <summary>Fronteira fina com o Windows. A lógica fica em <see cref="DisplayService"/>.</summary>
public interface IDisplayApi
{
    /// <summary>Todas as telas conectadas, inclusive as desativadas na área de trabalho.</summary>
    IReadOnlyList<DisplayInfo> QueryAll();

    /// <summary>Ativa (estende) a tela, com a posição que o Windows lembrar.</summary>
    void Activate(string id);

    void Deactivate(string id);

    void SetPrimary(string id);
}
