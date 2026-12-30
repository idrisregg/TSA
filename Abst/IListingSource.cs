using tsa.DataTransfer;

namespace tsa.Abst;

public interface IJobListingSource
{
    Task<IReadOnlyList<ListingDto>> FetchAsync(
        JobSearchFilter filter,
        CancellationToken ct = default);
}
