namespace ScreenSound.Core.Displays;

/// <param name="Id">Identificador estável (caminho do dispositivo do monitor).</param>
public sealed record DisplayInfo(string Id, string Name, bool IsActive, bool IsPrimary, bool IsVirtual);
