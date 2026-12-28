using System.CommandLine;
using System.Reflection;
using Vapor.Core;

var root = new RootCommand("Installs what Vaporsoft offers, and anything else you choose to list.");
root.SetAction(_ =>
{
    var version = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
    Console.WriteLine($"vapor {version}");
    Console.WriteLine("This is the empty shell. It can't install anything yet.");
});

var parsed = root.Parse(args);
var exit = await parsed.InvokeAsync();

// The library ends with 1 when a command is typed wrong. vapor has a code of its own for that.
return parsed.Errors.Count > 0 ? (int)ExitCode.WrongUse : exit;
