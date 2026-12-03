using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Application.Abstractions;

public interface IOtpCodeRepository
{
    Task<OtpCode?> GetAsync(Guid userId, OtpPurpose purpose, CancellationToken ct);
    void Add(OtpCode code);
}
