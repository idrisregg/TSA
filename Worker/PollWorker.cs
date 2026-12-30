using Microsoft.EntityFrameworkCore;
using tsa.Abst;
using tsa.Data;
using tsa.DataTransfer;
using tsa.Domains;
using tsa.tools;

namespace tsa.Worker;

public sealed class JobPollWorker(
    IJobListingSource source,
    ITelegramNotifier telegram,
    Parser parser,
    IServiceScopeFactory scopeFactory,
    ILogger<JobPollWorker> logger) : BackgroundService
{
    private readonly IJobListingSource _source = source;
    private readonly ITelegramNotifier _telegram = telegram;
    private readonly Parser _parser = parser;
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<JobPollWorker> _logger = logger;
    private readonly TimeSpan _interval = TimeSpan.FromHours(6);
    private readonly JobSearchFilter _filter = new(null, [], 3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var listings = await _source.FetchAsync(_filter, stoppingToken);
                var jobs = _parser.ParseAndFilter(listings, _filter);
                if (jobs.Count > 0)
                    await SaveAndNotifyNewJobsAsync(jobs, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Ouedkniss polling cycle failed.");
            }

            try
            {
                await Task.Delay(_interval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task SaveAndNotifyNewJobsAsync(
        IReadOnlyList<JobListing> jobs,
        CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var externalIds = jobs
            .Select(job => job.ExternalId)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var existingIds = await db.JobListings
            .AsNoTracking()
            .Where(job => externalIds.Contains(job.ExternalId))
            .Select(job => job.ExternalId)
            .ToHashSetAsync(ct);

        var seenIds = new HashSet<string>(existingIds, StringComparer.Ordinal);
        var newJobs = jobs
            .Where(job => seenIds.Add(job.ExternalId))
            .ToList();
        if (newJobs.Count == 0)
            return;

        db.JobListings.AddRange(newJobs);
        await db.SaveChangesAsync(ct);

        foreach (var job in newJobs.OrderBy(job => job.PublishedAt))
        {
            try
            {
                await _telegram.SendJobAsync(job, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Telegram notification failed for listing {ExternalId}.", job.ExternalId);
            }
        }
    }
}
