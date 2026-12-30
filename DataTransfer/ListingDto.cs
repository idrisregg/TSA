
namespace tsa.DataTransfer;

public sealed record ListingDto
(
    string ExternalId,
    string Title,
    Uri Url,
    string? CompanyName,
    string? Location,
    string? Description,
    IReadOnlyList<string> PhoneNumbers,
    DateTimeOffset? PublishedAt
);

public sealed record JobSearchFilter(
    string? RegionSlug,
    IReadOnlyList<string> Keywords,
    int MaxPages = 3
);