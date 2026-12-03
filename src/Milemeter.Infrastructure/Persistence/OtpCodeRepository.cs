using Microsoft.EntityFrameworkCore;
using Milemeter.Application.Abstractions;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Infrastructure.Persistence;

public class OtpCodeRepository(AppDbContext db) : IOtpCodeRepository
{
    public Task<OtpCode?> GetAsync(Guid userId, OtpPurpose purpose, CancellationToken ct) =>
        db.OtpCodes.FirstOrDefaultAsync(o => o.UserId == userId && o.Purpose == purpose, ct);

    public void Add(OtpCode code) => db.OtpCodes.Add(code);
}
