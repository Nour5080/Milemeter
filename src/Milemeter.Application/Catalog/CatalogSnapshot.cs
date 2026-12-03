using Milemeter.Domain.Entities;

namespace Milemeter.Application.Catalog;

public record CatalogSnapshot(
    IReadOnlyList<Part> Parts,
    IReadOnlyList<FactKey> FactKeys,
    IReadOnlyList<ScheduleRule> Rules,
    IReadOnlyList<ModelFact> Facts,
    IReadOnlyList<ModelOverride> Overrides);
