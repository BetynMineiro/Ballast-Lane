using Microsoft.Extensions.Logging;
using Ballast.Application.Interfaces.Auth;

namespace Ballast.Application.Metrics;

/// <summary>
/// Lightweight implementation of <see cref="IAuthMetrics"/>. Ballast has no metrics backend, so this
/// records auth operations as debug log lines (useful for local abuse/inspection) without extra infra.
/// </summary>
public sealed class AuthMetrics(ILogger<AuthMetrics> logger) : IAuthMetrics
{
    public void RecordAuthOperation(string operation, bool success)
    {
        if (logger.IsEnabled(LogLevel.Debug))
            logger.LogDebug("auth.operation {Operation} result={Result}", operation, success ? "success" : "failure");
    }
}
