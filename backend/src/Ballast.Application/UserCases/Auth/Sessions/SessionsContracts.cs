namespace Ballast.Application.UserCases.Auth.Sessions;

/// <summary>Body for POST report-unauthorized-from-link (signed token from email).</summary>
public record ReportUnauthorizedFromLinkRequest
{
    public string Token { get; init; } = string.Empty;
}

public enum ReportUnauthorizedFromLinkResult { Success, InvalidToken, UserNotFound }

/// <summary>Anonymous: validate the signed email link, revoke the reported session.</summary>
public interface IReportUnauthorizedSessionFromLinkUseCase
{
    Task<ReportUnauthorizedFromLinkResult> ExecuteAsync(string token, CancellationToken cancellationToken = default);
}
