using ScreenSound.Core.Audio;
using ScreenSound.Core.Audio.Com;

// Ferramenta de teste manual do núcleo de áudio.
//   list                         -> só leitura
//   set <id|trecho> [--comm]     -> MUDA a saída padrão real; pede confirmação; mostra os padrões anteriores
//   restore <idMídia> [idComunicação] -> MUDA a saída padrão real; pede confirmação
var service = new AudioService(new CoreAudioApi());

string Label(string? id) => id is null ? "(nenhuma)"
    : service.Find(id) is { } d ? $"{d.Name}  {d.Id}" : id;

if (args.Length == 0 || args[0] == "list")
{
    foreach (var d in service.List(includeVirtual: true, includeInactive: true))
        Console.WriteLine($"{d.State,-10} {(d.IsDefault ? "[mídia]" : "       ")} {(d.IsDefaultCommunications ? "[comunic.]" : "          ")} {(d.IsVirtual ? "[virtual]" : "         ")} {d.Name}  {d.Id}");
    return;
}

if (args.Length < 2) { Console.WriteLine("uso: list | set <id|trecho> [--comm] | restore <idMídia> [idComunicação]"); return; }

AudioDeviceInfo? Pick(string key)
{
    var m = service.List(includeVirtual: true, includeInactive: true)
        .Where(d => d.Id == key || (d.State == AudioDeviceState.Active && d.Name.Contains(key, StringComparison.OrdinalIgnoreCase))).ToList();
    if (m.Count != 1) { Console.WriteLine($"{m.Count} saídas casam com '{key}'."); return null; }
    return m[0];
}

var before = service.GetDefaults();
Console.WriteLine($"Padrão atual: mídia = {Label(before.MediaId)} | comunicação = {Label(before.CommunicationsId)}");
Console.Write("Isto vai alterar a saída de áudio real. Digite SIM para continuar: ");
if (Console.ReadLine() != "SIM") { Console.WriteLine("Cancelado."); return; }

switch (args[0])
{
    case "set":
        if (Pick(args[1]) is not { } target) return;
        var previous = service.SetDefault(target.Id, includeCommunications: args.Contains("--comm"));
        Console.WriteLine($"Anterior (guarde para restaurar): mídia={previous.MediaId} comunicação={previous.CommunicationsId}");
        break;
    case "restore":
        var r = service.Restore(new AudioDefaults(args[1], args.Length > 2 ? args[2] : null));
        Console.WriteLine($"Restaurado: {r}");
        break;
    default: Console.WriteLine("comando desconhecido"); return;
}
var after = service.GetDefaults();
Console.WriteLine($"Padrão agora: mídia = {Label(after.MediaId)} | comunicação = {Label(after.CommunicationsId)}");
