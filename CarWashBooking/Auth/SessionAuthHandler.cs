using CarWasendhBooking.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace CarWasendhBooking.Auth;

/// <summary>
/// Validates the "session_id" cookie sent by the FE against the Sessions table.
/// Populates User.Claims so [Authorize] works normally downstream.
/// </summary>
public class SessionAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly CarWashDbContext _db;

    public SessionAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        CarWashDbContext db)
        : base(options, logger, encoder)
    {
        _db = db;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue("session_id", out var sessionId) || string.IsNullOrEmpty(sessionId))
            return AuthenticateResult.NoResult();

        var session = await _db.Sessions
            .Include(s => s.User).ThenInclude(u => u.Role)
            .FirstOrDefaultAsync(s => s.SessionId == sessionId && s.ExpiresAt > DateTime.UtcNow);

        if (session is null)
            return AuthenticateResult.Fail("Invalid or expired session.");

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, session.UserId.ToString()),
            new Claim(ClaimTypes.Name, session.User.FullName),
            new Claim(ClaimTypes.Email, session.User.Email),
            new Claim(ClaimTypes.Role, session.User.Role.Name),
        };
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }
}
