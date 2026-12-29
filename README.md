[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Extensions.CommandDotNet?style=flat-square&label=license&color=blue)](LICENSE)
[![Package](https://img.shields.io/badge/GitHub%20Packages-NuGet-blue?style=flat-square&logo=nuget)](https://github.com/orgs/SkyCD/packages/nuget/package/SkyCD.Extensions.CommandDotNet)
[![Build](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Extensions.CommandDotNet/package.yml?style=flat-square&branch=main&logo=github&label=build)](https://github.com/SkyCD/SkyCD.Extensions.CommandDotNet/actions/workflows/package.yml?branch=main)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet)](https://learn.microsoft.com/en-us/dotnet/core/versions/)

# SkyCD.Extensions.CommandDotNet

A .NET 10 library for applications that discover or construct CommandDotNet
commands at runtime. It indexes supplied command instances by path, resolves
those instances for CommandDotNet, and provides writers for the current
process's console and redirected output.

## Why this library?

- A host can combine commands from multiple providers and report path
  collisions with both owners' identifiers before dispatch.
- CommandDotNet handles argument parsing and invokes the supplied instances,
  preserving their state.
- A Windows desktop executable can write CLI output to its caller's terminal
  or redirected streams. The library depends on CommandDotNet and works
  independently of the SkyCD app and plugin SDK.

## Installation

### From GitHub Packages

With the [SkyCD NuGet feed configured for authentication](https://docs.github.com/en/packages/working-with-a-github-packages-collection/working-with-the-nuget-collection),
run the following from the consuming project directory.

```sh
dotnet add package SkyCD.Extensions.CommandDotNet --version 0.2.0
```

If your project uses package source mapping, map
`SkyCD.Extensions.CommandDotNet` to the SkyCD feed.

### From source

```sh
git clone https://github.com/SkyCD/SkyCD.Extensions.CommandDotNet.git
cd SkyCD.Extensions.CommandDotNet
dotnet restore SkyCD.Extensions.CommandDotNet.slnx --locked-mode
dotnet pack src/SkyCD.Extensions.CommandDotNet -c Release --no-restore -o artifacts
```

Add the `artifacts` directory as a local NuGet source in the consuming project.

## Usage

The public namespaces follow the source folders. Use `Registration` for
command paths and collisions, `Execution` for instance resolution, and
`Console` for process I/O. If upgrading from 0.1.0, update imports of the
root namespace to the corresponding namespaces shown below and replace
`DynamicCommandRegistry<TCommand>` with `CommandRegistrationCollection<TCommand>` and
`RegisteredCommand.CommandInstance` with `RegisteredCommand.Command`.

### Use DryIoc

If your project references [DryIoc.dll](https://www.nuget.org/packages/DryIoc.dll),
pass its container or scope to `UseDryIoc`. You can register command classes
from CommandDotNet's own discovery API.

```csharp
using CommandDotNet;
using DryIoc;
using SkyCD.Extensions.CommandDotNet.DependencyInjection;

using var container = new Container();
// Register your application services here.
var runner = new AppRunner<GreetCommand>();
foreach (var (type, _) in runner.GetCommandClassTypes())
{
    container.Register(type, ifAlreadyRegistered: IfAlreadyRegistered.Keep);
}

return runner.UseDryIoc(container).Run(args);
```

The caller owns the container or scope. Unregistered commands and argument
models use CommandDotNet's normal activation. The extension package does
not bring in DryIoc.dll automatically.

### Resolve attribute-based commands at execution time

For a single CommandDotNet runner, use `UseCommandFactory` with a factory or
service provider. The runner discovers command classes from its own model,
including attributed subcommands. The factory can return `null` to use
CommandDotNet's default activation.

```csharp
using CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Execution;

var runner = new AppRunner<GreetCommand>()
    .UseCommandFactory(type => services.GetService(type));
return runner.Run(args);
```

Use a command collection when you need to choose among several root commands
at runtime.

### Inspect the runner's commands

```csharp
using SkyCD.Extensions.CommandDotNet.Discovery;

var commands = appRunner.Commands;
var exitCode = appRunner.Run(args);
foreach (var command in commands)
{
    System.Console.WriteLine(command.Name);
}
```

`Commands` returns the same read-only collection for each runner. Access it
before running to observe the first command model. CommandDotNet supplies
the command names, attributes, and nested `Subcommands` as it builds the
model. Reading the property does not execute or construct a command.

### Register command types

Use `CommandRegistrationCollection<Type>` when CommandDotNet should create the command
objects. Register root types without supplying command names. The collection
uses the name from `[Command("name")]` or the class name and passes the
remaining method and nested subcommand arguments to CommandDotNet.

```csharp
using System;
using System.Linq;
using CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Registration;

var collection = new CommandRegistrationCollection<Type>();
collection.Register([typeof(GreetCommand)], _ => "example");
var command = collection.ResolveCommand(args, out var consumed);
if (command is null || collection.GetCollisions(command.CommandPath).Count > 0)
{
    return 2;
}

return new AppRunner(command.CommandType).Run(args.Skip(consumed).ToArray());
```

### Register existing command instances

Mark a root type with `[Command("name")]` or use `[Command]` to use its class
name. Include both parent and child instances to index paths connected by
`[Subcommand]` properties. The collection honors `RenameAs` on those
properties. Method commands, including methods marked with `[Command("name")]`,
are dispatched by CommandDotNet after the collection matches the class path.
Use `object` if your commands share no base type.

```csharp
using System.Linq;
using CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Execution;
using SkyCD.Extensions.CommandDotNet.Registration;

var collection = new CommandRegistrationCollection<object>();
collection.Register([new GreetCommand()], _ => "example");

var command = collection.ResolveCommand(args, out var consumed);
if (command is null || collection.GetCollisions(command.CommandPath).Count > 0)
{
    return 2;
}

return new AppRunner(command.CommandType)
    .UseRegisteredCommand(command)
    .Run(args.Skip(consumed).ToArray());

[Command("greet")]
public sealed class GreetCommand
{
    [DefaultCommand]
    public void Run(string name) => System.Console.WriteLine($"Hello, {name}");
}
```

For `greet "Ada Lovelace"`, the collection consumes only `greet` and passes
`Ada Lovelace` as one argument to CommandDotNet. Path lookup is
case-insensitive and prefers the longest match. The collection implements
`IReadOnlyCollection<RegisteredCommand<TCommand>>`, so you can enumerate it
directly or use `Count`. It keeps the first registration for each path.
`GetCollisions` reports any later registrations for that path.

`UseRegisteredCommand` supplies the registered object and its subcommands
to the runner. Type registrations use the runner's normal activation.

### Write CLI output from a desktop application

```csharp
using SkyCD.Extensions.CommandDotNet.Console;

ProcessConsole.TryAttachWindowsConsole();
var stdout = ProcessConsole.CreateOutputWriter();
var stderr = ProcessConsole.CreateErrorWriter();

stdout.WriteLine("Completed.");
stderr.WriteLine("One item was skipped.");
```

On Windows, the helper uses an existing console or redirected handles and
can attach to the parent console, with a fallback for ConEmu. Console writes
use Unicode and redirected streams use UTF-8. On other platforms, the
writers are the current `Console.Out` and `Console.Error`.

## Testing & Quality

```sh
dotnet restore SkyCD.Extensions.CommandDotNet.slnx --locked-mode
dotnet format SkyCD.Extensions.CommandDotNet.slnx --verify-no-changes --no-restore
dotnet test SkyCD.Extensions.CommandDotNet.slnx -c Release --no-restore
```

[CI](.github/workflows/package.yml) runs on Linux, Windows, and macOS and
checks dependency licenses on Linux. A version tag on the main branch
publishes the matching package to GitHub Packages.

## Contributing

Open library issues in [this repository](https://github.com/SkyCD/SkyCD.Extensions.CommandDotNet/issues).
Report application-specific behavior in [SkyCD](https://github.com/SkyCD/SkyCD/issues).
Include the package version, operating system, and steps to reproduce.

The source and package are licensed under [BSD-2-Clause](LICENSE). Resolved
dependency versions are listed in the [package lock file](src/SkyCD.Extensions.CommandDotNet/packages.lock.json).
