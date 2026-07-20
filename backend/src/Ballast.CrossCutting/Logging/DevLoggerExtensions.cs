using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ballast.CrossCutting.Logging;

/// <summary>
/// Writes an orange [DEV] line directly to stdout using ANSI escape codes. Only runs in Development.
/// Use for sensitive dev-only output such as auth codes, reset links, and tokens.
/// </summary>
public static partial class DevLoggerExtensions
{
    [GeneratedRegex(@"\{[@$]?[^}:]+(?::[^}]*)?\}", RegexOptions.Compiled)]
    private static partial Regex TemplateTokenRegex();

    private const string Orange = "\e[38;5;208m";
    private const string Reset = "\e[0m";

    public static void LogDev(
        this ILogger _,
        IHostEnvironment env,
        string message,
        params object?[] args)
    {
        if (!env.IsDevelopment()) return;

        var text = FormatTemplate(message, args);
        var timestamp = DateTime.Now.ToString("HH:mm:ss");
        Console.WriteLine($"{Orange}[{timestamp} DEV] {text}{Reset}");
    }

    private static string FormatTemplate(string template, object?[] args)
    {
        if (args.Length == 0) return template;

        var index = 0;
        var positional = TemplateTokenRegex().Replace(template, _ => $"{{{index++}}}");
        try { return string.Format(positional, args); }
        catch { return template; }
    }
}
