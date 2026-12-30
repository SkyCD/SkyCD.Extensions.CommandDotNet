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
dotnet add package SkyCD.Extensions.CommandDotNet --version 0.3.0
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
command paths and collisions and `Console` for process I/O. If upgrading from 0.1.0, update imports of the
root namespace to the corresponding namespaces shown below and replace
`DynamicCommandRegistry<TCommand>` with `CommandCollection` and
`RegisteredCommand.CommandInstance` with `RegisteredCommand.Command`.

### Use DryIoc

[SkyCD.Extensions.CommandDotNet.DryIoc](https://github.com/SkyCD/SkyCD.Extensions.CommandDotNet.DryIoc)
provides `appRunner.UseDryIoc(container)` as a separate integration.

### Register command types

Use `CommandCollection` when CommandDotNet should create the command
objects. Register root types without supplying command names. The collection
uses the name from `[Command("name")]` or the class name and passes the
remaining method and nested subcommand arguments to CommandDotNet.

```csharp
using System;
using System.Linq;
using CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Registration;

var collection = new CommandCollection();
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

```csharp
using System.Linq;
using CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Registration;

var collection = new CommandCollection();
collection.Register([new GreetCommand()], _ => "example");

var command = collection.ResolveCommand(args, out var consumed);
if (command is null || collection.GetCollisions(command.CommandPath).Count > 0)
{
    return 2;
}

// Supply command.Command through the host's dependency resolver.
var remainingArgs = args.Skip(consumed).ToArray();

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
`IReadOnlyCollection<RegisteredCommand>`, so you can enumerate it
directly or use `Count`. It keeps the first registration for each path.
`GetCollisions` reports any later registrations for that path.

The host owns the lifetime and resolution of registered objects. Supply them
through CommandDotNet's `UseDependencyResolver` extension or a DI container.

### Connect I18Next.Net

[SkyCD.Extensions.CommandDotNet.I18Next](https://github.com/SkyCD/SkyCD.Extensions.CommandDotNet.I18Next)
adds `appRunner.UseI18n(...)` as a separate integration.

### Format command output

Register the formats once per runner and mark the commands that expose
`--output <format>` or `-o <format>`. Commands can write the same result
regardless of the user's chosen format.

```csharp
using System.Threading.Tasks;
using CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Output;

return new AppRunner<CatalogCommands>()
    .UseOutputFormats("text",
        new OutputFormat("text", (writer, result) =>
            writer.WriteLineAsync(string.Join(", ", (string[])result!))),
        OutputFormat.Json())
    .Run(args);

public sealed class CatalogCommands
{
    [Command("list"), OutputFormats]
    public Task List(CommandOutput output) =>
        output.WriteAsync(new[] { "My catalog" });
}
```

This example supports `list --output json` and uses `text` by default.
On a class with a `[DefaultCommand]` method, put `[OutputFormats]` on the
class. The formatters receive stdout and the command's result. Use
`IConsole.Error` for progress and diagnostics so stdout remains usable in
pipelines.

### Exit codes

`SkyCD.Extensions.CommandDotNet.Execution.ExitCodes` provides integer
constants for the following conventions:

- Common shell statuses include success (0), general error (1), invalid
  arguments (2), cannot execute (126), command not found (127), and
  cancellation via Ctrl+C (130). Other signal statuses are platform-specific.
  See [Bash exit status](https://www.gnu.org/software/bash/manual/html_node/Exit-Status.html).
- Legacy [BSD sysexits](https://man.freebsd.org/cgi/man.cgi?query=sysexits&sektion=3)
  statuses cover the full range from `UsageError` (64) to
  `SystemConfigurationError` (78). `Success` (0) also covers `EX_OK`.
- SkyCD's existing command failure (3) and configuration error (4) values
  are available for applications using the same convention.

The extension passes through any exit code a command returns.

### Write CLI output from a desktop application

```csharp
using CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Console;

return new AppRunner<GreetCommand>()
    .ApplyConsoleFixes()
    .Run(args);
```

Write to CommandDotNet's injected `IConsole.Out` and `IConsole.Error` to use
the runner's console. On Windows, each run uses existing console or
redirected handles and can attach to the parent console, with a fallback for
ConEmu. Console writes use Unicode and redirected streams use UTF-8. On
other platforms, the runner uses its normal console.

### Route a runner's output to application writers

```csharp
using SkyCD.Extensions.CommandDotNet.Console;

runner.UseConsoleWriters(stdout, stderr);
return runner.Run(args);
```

Commands write through the injected `IConsole`. Each runner uses its own
writers, leaving the process-wide console streams alone. The caller owns
the writers and can combine this with `ApplyConsoleFixes()` on Windows.

Hosts that need standard I/O before `Run()` can call
`ConsoleCompatibilityExtensions.TryAttachWindowsConsole()` and obtain writers through
`CreateOutputWriter()` and `CreateErrorWriter()` on the same class. These
methods use the same Windows console and redirection handling as
`ApplyConsoleFixes()`. On other platforms, attachment returns false and the
writer methods return the shared .NET console writers.

### Recognize slash help aliases

Add `runner.UseSlashHelpAliases()` from
`SkyCD.Extensions.CommandDotNet.Help` to recognize `/?` and `/h` as help
requests. The extension leaves arguments after `--` as literal values.

### Discover command metadata and match paths

`CommandModel.Build(typeof(CatalogCommands))` builds an isolated command model
with CommandDotNet's default settings. It returns the root's command tree
without constructing command instances, parsing arguments, or invoking a
command. Inspect its `Subcommands`, `Description`, and `CustomAttributes`
when preparing help or an automation catalog.

Add `runner.UseCaseInsensitiveCommandPaths()` from
`SkyCD.Extensions.CommandDotNet.Parsing` to match the leading command path
without regard to case. Matching stops at the first option or non-command
token, leaving arguments to the native parser.

Add `runner.UseCommandGroupHelp()` from
`SkyCD.Extensions.CommandDotNet.Help` to show help with a successful exit
when the user supplies only the path to a command group.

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
