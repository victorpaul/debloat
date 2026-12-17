namespace WinDebloat.Core.SystemAccess;

public sealed record CommandResult(int ExitCode, string Output, string Error)
{
    public bool Succeeded => ExitCode == 0;

    public string CombinedText => string.Join(Environment.NewLine, new[] { Error.Trim(), Output.Trim() }.Where(text => text.Length > 0));
}

public interface ICommandRunner
{
    CommandResult Run(string fileName, IReadOnlyList<string> arguments);
}
