using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using tsa.Abst;
using tsa.Domains;

namespace tsa.Service;

public sealed class TelegramOptions
{
    public string BotToken { get; init; } = string.Empty;
    public string ChatId { get; init; } = string.Empty;
}

public sealed class TelegramNotifier(HttpClient http, IOptions<TelegramOptions> options) : ITelegramNotifier
{
    private readonly HttpClient _http = http;
    private readonly TelegramOptions _options = options.Value;

    public async Task SendJobAsync(JobListing job, CancellationToken ct = default)
    {
        var phone = job.PhoneNumbers.Count > 0
        ? string.Join(", ", job.PhoneNumbers.Select(p => p.Trim()))
            : "No phone provided";

        var description = string.IsNullOrWhiteSpace(job.Description) ? "No description" : job.Description.Trim();
        if (description.Length > 500)
        {
            description = description[..500] + "...";
        }

        var text = $"""
            Title: {job.Title}
            Company: {job.CompanyName}
            Location: {job.Location}
            📞 {phone}
            📝 {description}
            """;

        var payload = new
        {
            chat_id = _options.ChatId,
            text
        };

        var url = $"https://api.telegram.org/bot{_options.BotToken}/sendMessage";
        var response = await _http.PostAsJsonAsync(url, payload, ct);
        response.EnsureSuccessStatusCode();
    }
}
