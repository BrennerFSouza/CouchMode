namespace ScreenSound.Core.Modes;

/// <summary>state.json: modo ativo e áudio lembrado. Ausente ou corrompido = estado vazio.</summary>
public class ModeStateStore(string path)
{
    public ModeState Load() => JsonFile.Read<ModeState>(path) ?? new ModeState();
    public void Save(ModeState state) => JsonFile.Write(path, state);
}
