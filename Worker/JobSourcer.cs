using System.Net.Http.Json;
using tsa.Abst;
using tsa.DataTransfer;
using tsa.tools;

namespace tsa.Worker;

public sealed class JobSourcer(
    HttpClient http,
    Parser parser,
    ILogger<JobSourcer> logger) : IJobListingSource
{
    private const string SearchQuery = """
        query JobSearch($q: String, $filter: SearchFilterInput) {
          search(q: $q, filter: $filter) {
            announcements {
              data {
                id
                title
                slug
                description
                createdAt: refreshedAt
                cities {
                  name
                  region {
                    name
                  }
                }
                store {
                  name
                }
              }
            }
          }
        }
        """;

    private static readonly int[] CityIds =
    [
        599, 593, 603, 558, 565, 561, 556, 568, 595, 573, 606,
        586, 589, 569, 590, 594, 584, 563, 579, 607, 610
    ];

    private readonly HttpClient _http = http;
    private readonly Parser _parser = parser;
    private readonly ILogger<JobSourcer> _logger = logger;

    public async Task<IReadOnlyList<ListingDto>> FetchAsync(
        JobSearchFilter filter,
        CancellationToken ct = default)
    {
        var listings = new List<ListingDto>();

        for (var page = 1; page <= filter.MaxPages; page++)
        {
            using var response = await _http.PostAsJsonAsync("graphql", new
            {
                query = SearchQuery,
                variables = new
                {
                    q = (string?)null,
                    filter = new
                    {
                        categorySlug = "emploi_offres-informatique_technologie",
                        page,
                        regionIds = new[] { 16 },
                        cityIds = CityIds
                    }
                }
            }, ct);

            response.EnsureSuccessStatusCode();
            var raw = await response.Content.ReadAsStringAsync(ct);
            var pageListings = _parser.ParseListings(raw);
            if (pageListings.Count == 0)
                break;

            listings.AddRange(pageListings);
            _logger.LogInformation("Fetched {ListingCount} Ouedkniss listings from page {Page}", pageListings.Count, page);
        }

        return listings;
    }
}
