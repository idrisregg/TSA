using System.Globalization;
using System.Text.Json;
using tsa.DataTransfer;
using tsa.Domains;

namespace tsa.tools;

public sealed class Parser
{
    public IReadOnlyList<ListingDto> ParseListings(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return [];

        using var document = JsonDocument.Parse(raw);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Ouedkniss returned an unexpected GraphQL payload.");

        if (root.TryGetProperty("errors", out var errors) &&
            errors.ValueKind == JsonValueKind.Array &&
            errors.GetArrayLength() > 0)
        {
            var messages = errors.EnumerateArray()
                .Select(error => GetString(error, "message") ?? "GraphQL request failed");
            throw new InvalidDataException($"Ouedkniss GraphQL request failed: {string.Join("; ", messages)}");
        }

        if (!root.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Object ||
            !data.TryGetProperty("search", out var search) ||
            search.ValueKind != JsonValueKind.Object ||
            !search.TryGetProperty("announcements", out var announcements) ||
            announcements.ValueKind != JsonValueKind.Object ||
            !announcements.TryGetProperty("data", out var items) ||
            items.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("Ouedkniss response did not contain search announcements.");
        }

        var listings = new List<ListingDto>();
        foreach (var item in items.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
                continue;

            var externalId = GetString(item, "id");
            var title = GetString(item, "title");
            if (string.IsNullOrWhiteSpace(externalId) || string.IsNullOrWhiteSpace(title))
                continue;

            var slug = GetString(item, "slug");
            var urlString = string.IsNullOrWhiteSpace(slug)
                ? $"https://www.ouedkniss.com/annonce/{Uri.EscapeDataString(externalId)}"
                : $"https://www.ouedkniss.com/{slug}";
            if (!Uri.TryCreate(urlString, UriKind.Absolute, out var url))
                continue;

            var companyName = item.TryGetProperty("store", out var store) &&
                              store.ValueKind == JsonValueKind.Object
                ? GetString(store, "name")
                : null;

            var location = GetLocation(item);
            var description = GetString(item, "description");
            var publishedAtText = GetString(item, "createdAt");
            DateTimeOffset? publishedAt = DateTimeOffset.TryParse(
                publishedAtText,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out var parsedDate)
                ? parsedDate
                : null;

            listings.Add(new ListingDto(
                ExternalId: externalId,
                Title: title,
                Url: url,
                CompanyName: companyName,
                Location: location,
                Description: description,
                PhoneNumbers: [],
                PublishedAt: publishedAt
            ));
        }

        return listings;
    }

    public IReadOnlyList<JobListing> ParseAndFilter(
        IReadOnlyList<ListingDto> listings,
        JobSearchFilter filter)
    {
        var keywords = filter.Keywords
            .Where(keyword => !string.IsNullOrWhiteSpace(keyword))
            .Select(keyword => keyword.Trim())
            .ToArray();
        var firstSeenAt = DateTimeOffset.UtcNow;
        var jobs = new List<JobListing>();

        foreach (var listing in listings)
        {
            if (string.IsNullOrWhiteSpace(listing.ExternalId) ||
                string.IsNullOrWhiteSpace(listing.Title) ||
                !listing.Url.IsAbsoluteUri)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(filter.RegionSlug) &&
                !listing.Url.AbsolutePath.Contains(filter.RegionSlug, StringComparison.OrdinalIgnoreCase) &&
                !(listing.Location?.Contains(filter.RegionSlug, StringComparison.OrdinalIgnoreCase) ?? false))
            {
                continue;
            }

            if (keywords.Length > 0 &&
                !keywords.Any(keyword =>
                    listing.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    (listing.Description?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false)))
            {
                continue;
            }

            jobs.Add(new JobListing
            {
                Id = Guid.NewGuid(),
                ExternalId = listing.ExternalId.Trim(),
                Title = listing.Title.Trim(),
                Url = listing.Url.AbsoluteUri,
                CompanyName = listing.CompanyName,
                Location = listing.Location,
                Description = listing.Description,
                PhoneNumbers = listing.PhoneNumbers.ToList(),
                PublishedAt = listing.PublishedAt,
                FirstSeenAt = firstSeenAt,
                LastSeenAt = firstSeenAt
            });
        }

        return jobs;
    }

    private static string? GetLocation(JsonElement item)
    {
        if (!item.TryGetProperty("cities", out var cities) ||
            cities.ValueKind != JsonValueKind.Array ||
            cities.GetArrayLength() == 0 ||
            cities[0].ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var city = GetString(cities[0], "name");
        var region = cities[0].TryGetProperty("region", out var regionElement) &&
                     regionElement.ValueKind == JsonValueKind.Object
            ? GetString(regionElement, "name")
            : null;

        return (city, region) switch
        {
            ({ } cityName, { } regionName) => $"{cityName}, {regionName}",
            ({ } cityName, null) => cityName,
            (null, { } regionName) => regionName,
            _ => null
        };
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
            return null;

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null
        };
    }
}
