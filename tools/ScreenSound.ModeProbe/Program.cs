using ScreenSound.Core.Audio;
using ScreenSound.Core.Audio.Com;
using ScreenSound.Core.Displays;
using ScreenSound.Core.Displays.Ccd;
using ScreenSound.Core.Modes;

// Ferramenta de teste manual da camada de modos.
//   list                                  -> só leitura (telas, áudio, o que seria o Modo TV)
//   run [--tv <trecho>] [--comm]          -> MUDA telas e áudio reais: anota o estado original, aplica o Modo TV,
//                                            espera, aplica o Modo normal e devolve tudo ao original.
// O trecho padrão é "Panasonic" (nome da tela e da saída de áudio da TV). Estado da sonda: %TEMP%\screensound-probe.
var displays = new DisplayService(new CcdDisplayApi());
var audio = new AudioService(new CoreAudioApi());
var tvKey = args.SkipWhile(a => a != "--tv").Skip(1).FirstOrDefault() ?? "Panasonic";
var comm = args.Contains("--comm");

var tvDisplay = displays.List(includeVirtual: true).Where(d => d.Name.Contains(tvKey, StringComparison.OrdinalIgnoreCase)).ToList();
var tvAudio = audio.List(includeVirtual: true, includeInactive: true)
    .Where(d => d.Name.Contains(tvKey, StringComparison.OrdinalIgnoreCase)).ToList();

string Label(string? id) => id is null ? "(nenhuma)" : audio.Find(id) is { } d ? d.Name : id;
void Show()
{
    foreach (var d in displays.List(includeVirtual: true))
        Console.WriteLine($"  tela  {(d.IsActive ? "ATIVA  " : "inativa")} {(d.IsPrimary ? "[principal]" : "           ")} {d.Name}");
    var def = audio.GetDefaults();
    Console.WriteLine($"  áudio mídia = {Label(def.MediaId)} | comunicação = {Label(def.CommunicationsId)}");
    foreach (var d in tvAudio.Select(x => audio.Find(x.Id)!))
        Console.WriteLine($"  saída da TV: {d.Name} ({d.State})");
}

Console.WriteLine("Estado atual:");
Show();
if (tvDisplay.Count != 1 || tvAudio.Count < 1)
{ Console.WriteLine($"Preciso de 1 tela e ao menos 1 saída com '{tvKey}' (tela: {tvDisplay.Count}, saída: {tvAudio.Count})."); return; }
if (args.Length == 0 || args[0] == "list") return;

var original = audio.GetDefaults();
var origTvActive = tvDisplay[0].IsActive;
Console.WriteLine("\nISTO VAI MEXER NAS SUAS TELAS E NO SEU SOM AGORA (Modo TV, depois Modo normal, depois volta ao original).");
Console.Write("Digite SIM para continuar: ");
if (Console.ReadLine() != "SIM") { Console.WriteLine("Cancelado."); return; }

var statePath = Path.Combine(Path.GetTempPath(), "screensound-probe", "state.json");
var svc = new ModeService(displays, audio, new ModeStateStore(statePath), new SystemDelay(),
    new ModeOptions(comm, TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(500)));
var progress = new Progress<ModeStep>(s => Console.WriteLine($"    . {s.Description}"));

var tv = new Mode("tv", "Modo TV", [new DisplayRule(tvDisplay[0].Id, tvDisplay[0].Name, DisplayAction.On)], null,
    new AudioTarget(AudioTargetKind.Device, tvAudio[0].Id, tvAudio[0].Name));
var normal = new Mode("normal", "Modo normal", [new DisplayRule(tvDisplay[0].Id, tvDisplay[0].Name, DisplayAction.Off)], null,
    new AudioTarget(AudioTargetKind.Previous, FallbackDeviceId: original.MediaId));

async Task Run(Mode m)
{
    Console.WriteLine($"\n>> {m.Name}");
    var r = await svc.ApplyAsync(m, progress: progress);
    Console.WriteLine($"   resultado: {r.Status} / {r.Reason} - {r.Message}");
    Show();
}

try
{
    await Run(tv);
    Console.Write("\nConfira telas e som. Enter para aplicar o Modo normal... "); Console.ReadLine();
    await Run(normal);
}
finally
{
    // volta ao original, aconteça o que acontecer
    Console.WriteLine("\n>> voltando ao estado original");
    if (origTvActive) displays.Activate(tvDisplay[0].Id); else displays.Deactivate(tvDisplay[0].Id);
    audio.Restore(original);
    Show();
}
