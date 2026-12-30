
using tsa.Domains;

namespace tsa.Abst;
public interface ITelegramNotifier
{
    Task SendJobAsync(JobListing job, CancellationToken ct = default);
}