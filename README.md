# SkyCD.Extensions.CommandDotNet

Register command objects created at runtime and run them with CommandDotNet on .NET 10.

1. Pass command instances to `DynamicCommandRegistry<TCommand>.Register` with an owner identifier for each instance. Use `object` if the commands share no base type. Give each command an explicit `[Command("name")]` and register both parent and child instances to index paths connected by `[Subcommand]` properties.
2. Call `ResolveCommand` to match the longest registered prefix. Check `GetCollisions` for the matched path before dispatch. Use the returned token count to pass the remaining arguments, with their original boundaries, to CommandDotNet.
3. Create an `AppRunner` for the matched instance type and configure it with `.UseDependencyResolver(new CommandInstanceResolver(instance))`. The resolver supplies the existing object and its subcommand objects to CommandDotNet.

For a Windows GUI executable with CLI entry points, call `ProcessConsole.TryAttachWindowsConsole()` before opening the output and error writers. `CreateOutputWriter()` and `CreateErrorWriter()` use the Windows console or the respective redirected stream. On other platforms they return the process's existing `Console.Out` and `Console.Error` writers.
