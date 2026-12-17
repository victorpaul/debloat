namespace WinDebloat.Core.SystemAccess;

public static class PowerShell
{
    public const string FileName = "powershell.exe";

    public static IReadOnlyList<string> Arguments(string script) =>
        ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-Command", "$ErrorActionPreference = 'Stop'; " + script];

    public static string Quote(string text) => "'" + text.Replace("'", "''") + "'";
}
