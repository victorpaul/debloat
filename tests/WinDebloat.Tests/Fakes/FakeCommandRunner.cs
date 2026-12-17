using WinDebloat.Core.SystemAccess;

namespace WinDebloat.Tests.Fakes;

public sealed class FakeCommandRunner : ICommandRunner
{
    private readonly List<(Func<string, bool> Matches, CommandResult Result)> responses = [];

    public List<string> Calls { get; } = [];

    /// <summary>Responds to any call whose "fileName arg1 arg2 ..." text contains the given fragment. Later rules win.</summary>
    public void RespondTo(string commandLineFragment, CommandResult result) =>
        responses.Insert(0, (line => line.Contains(commandLineFragment, StringComparison.OrdinalIgnoreCase), result));

    public CommandResult Run(string fileName, IReadOnlyList<string> arguments)
    {
        var commandLine = $"{fileName} {string.Join(' ', arguments)}";
        Calls.Add(commandLine);
        foreach (var (matches, result) in responses)
        {
            if (matches(commandLine)) return result;
        }
        return new CommandResult(0, "", "");
    }
}
