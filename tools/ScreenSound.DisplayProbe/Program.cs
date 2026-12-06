using ScreenSound.Core.Displays;
using ScreenSound.Core.Displays.Ccd;

// Ferramenta de teste manual do núcleo de telas.
//   list                        -> só leitura
//   activate|deactivate|primary <id> -> MUDAM as telas reais; pedem confirmação
var service = new DisplayService(new CcdDisplayApi());

if (args.Length == 0 || args[0] == "list")
{
    foreach (var d in service.List(includeVirtual: true))
        Console.WriteLine($"{(d.IsActive ? "ATIVA  " : "inativa")} {(d.IsPrimary ? "[principal]" : "           ")} {(d.IsVirtual ? "[virtual]" : "         ")} {d.Name}  {d.Id}");
    return;
}

if (args.Length < 2)
{
    Console.WriteLine("uso: list | activate <id> | deactivate <id> | primary <id>");
    return;
}

// Aceita o id completo ou um trecho do nome (ex.: "Panasonic").
var match = service.List(includeVirtual: true)
    .Where(d => d.Id == args[1] || d.Name.Contains(args[1], StringComparison.OrdinalIgnoreCase)).ToList();
if (match.Count != 1) { Console.WriteLine($"{match.Count} telas casam com '{args[1]}'."); return; }
args[1] = match[0].Id;

Console.Write($"Isto vai alterar as telas reais ({args[0]} {args[1]}). Digite SIM para continuar: ");
if (Console.ReadLine() != "SIM") { Console.WriteLine("Cancelado."); return; }

switch (args[0])
{
    case "activate": service.Activate(args[1]); break;
    case "deactivate": service.Deactivate(args[1]); break;
    case "primary": service.SetPrimary(args[1]); break;
    default: Console.WriteLine("comando desconhecido"); return;
}
Console.WriteLine("Feito.");
