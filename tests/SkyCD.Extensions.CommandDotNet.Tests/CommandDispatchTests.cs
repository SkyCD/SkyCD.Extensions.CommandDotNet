using System.Collections.Generic;
using System.Linq;
using global::CommandDotNet;
using SkyCD.Extensions.CommandDotNet.Execution;
using SkyCD.Extensions.CommandDotNet.Registration;
using Xunit;

namespace SkyCD.Extensions.CommandDotNet.Tests;

public sealed class CommandDispatchTests
{
    [Fact]
    public void Dispatch_ParsesRemainingArgumentsOnRegisteredInstance()
    {
        var root = new RootCommand();
        var collection = new CommandCollection<object>();
        collection.Register([root, root.Greet], _ => "example");
        string[] args = ["tools", "greet", "Ada Lovelace"];

        var command = collection.ResolveCommand(args, out var consumed);
        Assert.NotNull(command);
        Assert.Equal(2, consumed);
        Assert.Empty(collection.GetCollisions(command.CommandPath));

        var runner = new AppRunner(command.CommandInstance.GetType())
            .UseCommandInstance(command.CommandInstance);

        Assert.Equal(0, runner.Run(args.Skip(consumed).ToArray()));
        Assert.Equal("Ada Lovelace", root.Greet.Name);
    }

    [Fact]
    public void Collection_EnumeratesOneRegistrationPerPath()
    {
        var root = new RootCommand();
        var collection = new CommandCollection<object>();
        collection.Register([root, root.Greet, new RootCommand()], _ => "example");

        IReadOnlyCollection<RegisteredCommand<object>> commands = collection;

        Assert.Equal(2, commands.Count);
        Assert.Equal(["tools", "tools greet"], commands.Select(command => command.CommandPath).OrderBy(path => path));
        Assert.Single(collection.GetCollisions("tools"));
    }

    [Theory]
    [InlineData("people")]
    [InlineData("DefaultNamedCommand")]
    public void Dispatch_HonorsSubcommandAttributeNamesAndLeavesMethodCommandsToCommandDotNet(
        string subcommand)
    {
        var root = new AttributeCommands();
        var collection = new CommandCollection<object>();
        collection.Register([root, root.People, root.DefaultName], _ => "example");
        string[] args = ["AttributeCommands", subcommand, "say-hello", "Ada Lovelace"];

        var command = collection.ResolveCommand(args, out var consumed);
        Assert.NotNull(command);
        Assert.Equal(2, consumed);

        var runner = new AppRunner(command.CommandInstance.GetType())
            .UseCommandInstance(command.CommandInstance);

        Assert.Equal(0, runner.Run(args.Skip(consumed).ToArray()));
        Assert.Equal("Ada Lovelace", Assert.IsType<DefaultNamedCommand>(command.CommandInstance).Name);
    }

    [Command]
    public sealed class AttributeCommands
    {
        [Subcommand(RenameAs = "people")]
        public DefaultNamedCommand People { get; } = new();

        [Subcommand]
        public DefaultNamedCommand DefaultName { get; } = new();
    }

    [Command]
    public sealed class DefaultNamedCommand
    {
        public string? Name { get; private set; }

        [Command("say-hello")]
        public void SayHello(string name) => Name = name;
    }

    [Command("tools")]
    public sealed class RootCommand
    {
        [Subcommand]
        public GreetCommand Greet { get; } = new();
    }

    [Command("greet")]
    public sealed class GreetCommand
    {
        public string? Name { get; private set; }

        [DefaultCommand]
        public void Run(string name) => Name = name;
    }
}
