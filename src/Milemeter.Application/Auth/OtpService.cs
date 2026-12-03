using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Milemeter.Application.Abstractions;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Application.Auth;

public abstract record OtpSendResult
{
    public sealed record Sent : OtpSendResult;
    public sealed record CoolingDown(int RetryAfterSeconds) : OtpSendResult;
    public sealed record Failed : OtpSendResult;
}

public abstract record OtpCheckResult
{
    public sealed record Valid : OtpCheckResult;
    public sealed record Invalid(int TriesLeft) : OtpCheckResult;
    public sealed record Expired : OtpCheckResult;
    public sealed record Locked : OtpCheckResult;
}

public class OtpService
{
    private readonly IOtpCodeRepository _codes;
    private readonly IUnitOfWork _uow;
    private readonly IOtpMailer _mailer;
    private readonly OtpOptions _options;
    private readonly TimeProvider _time;
    private readonly ILogger<OtpService> _logger;
    private readonly byte[] _hashKey;

    public OtpService(
        IOtpCodeRepository codes,
        IUnitOfWork uow,
        IOtpMailer mailer,
        IOptions<OtpOptions> options,
        TimeProvider time,
        ILogger<OtpService> logger)
    {
        _codes = codes;
        _uow = uow;
        _mailer = mailer;
        _options = options.Value;
        _time = time;
        _logger = logger;

        if (string.IsNullOrEmpty(_options.HashKey))
            throw new InvalidOperationException("Otp:HashKey is not configured.");

        _hashKey = Encoding.UTF8.GetBytes(_options.HashKey);
    }

    public async Task<OtpSendResult> SendAsync(User user, OtpPurpose purpose, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var row = await _codes.GetAsync(user.Id, purpose, ct);
        var cooldown = TimeSpan.FromSeconds(_options.ResendCooldownSeconds);

        if (row is not null && now < row.SentAtUtc + cooldown)
        {
            var remaining = row.SentAtUtc + cooldown - now;
            return new OtpSendResult.CoolingDown((int)Math.Ceiling(remaining.TotalSeconds));
        }

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var expires = now + TimeSpan.FromMinutes(_options.CodeLifetimeMinutes);

        try
        {
            await _mailer.SendAsync(user.Email, code, purpose, expires, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to send {Purpose} OTP email for user {UserId}.", purpose, user.Id);
            return new OtpSendResult.Failed();
        }

        if (row is null)
        {
            row = new OtpCode
            {
                UserId = user.Id,
                Purpose = purpose,
                CodeHash = Hash(code),
                SentAtUtc = now,
                ExpiresAtUtc = expires,
            };
            _codes.Add(row);
        }
        else
        {
            row.CodeHash = Hash(code);
            row.SentAtUtc = now;
            row.ExpiresAtUtc = expires;
            row.FailedAttempts = 0;
            row.ConsumedAtUtc = null;
        }

        await _uow.SaveChangesAsync(ct);
        return new OtpSendResult.Sent();
    }

    public async Task<OtpCheckResult> CheckAsync(User user, OtpPurpose purpose, string code)
    {
        var row = await _codes.GetAsync(user.Id, purpose, CancellationToken.None);
        if (row is null || row.ConsumedAtUtc is not null)
            return new OtpCheckResult.Invalid(0);

        if (row.FailedAttempts >= _options.MaxAttempts)
            return new OtpCheckResult.Locked();

        var now = _time.GetUtcNow();
        if (now >= row.ExpiresAtUtc)
            return new OtpCheckResult.Expired();

        var candidate = Hash(code ?? "");
        var matches = IsSixDigits(code) &&
                      CryptographicOperations.FixedTimeEquals(
                          Encoding.UTF8.GetBytes(candidate),
                          Encoding.UTF8.GetBytes(row.CodeHash));

        if (!matches)
        {
            row.FailedAttempts++;
            await _uow.SaveChangesAsync(CancellationToken.None);

            return row.FailedAttempts >= _options.MaxAttempts
                ? new OtpCheckResult.Locked()
                : new OtpCheckResult.Invalid(_options.MaxAttempts - row.FailedAttempts);
        }

        row.ConsumedAtUtc = now;
        await _uow.SaveChangesAsync(CancellationToken.None);
        return new OtpCheckResult.Valid();
    }

    private string Hash(string code)
    {
        var hash = HMACSHA256.HashData(_hashKey, Encoding.UTF8.GetBytes(code));
        return Convert.ToHexStringLower(hash);
    }

    private static bool IsSixDigits(string? code) =>
        code is { Length: 6 } && code.All(char.IsAsciiDigit);
}
