namespace ScreenSound.Core.Modes;

/// <summary>config.json: modos e opções. Ausente ou corrompido = sem modos e opções padrão.</summary>
public class ModeSettingsStore(string path)
{
    public ModeSettings Load() => JsonFile.Read<ModeSettings>(path) ?? new ModeSettings([], new ModeOptions());
    public void Save(ModeSettings settings) => JsonFile.Write(path, settings);
}
