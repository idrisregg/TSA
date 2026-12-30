
namespace tsa.Domains;

public sealed class JobListing
{
    public Guid Id { get; set; }
    public required string ExternalId { get; set; }
    public required string Title { get; set; }
    public required string Url { get; set; }
    public string? CompanyName { get; set; }
    public string? Location { get; set; }
    public string? Description { get; set; }
    public List<string> PhoneNumbers { get; set; } = [];
    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset FirstSeenAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public ICollection<AlertDelivery> Deliveries { get; set; } = [];
}

public enum DeliveryStatus
{
    Pending,
    Sent,
    Failed,
    Retrying
}

public sealed class AlertDelivery
{
    public Guid Id { get; set; }
    public Guid JobListingId { get; set; }
    public JobListing JobListing { get; set; } = null!;
    public required string Channel { get; set; }       // e.g., "Telegram"
    public required string TargetChatId { get; set; }   // e.g., "-1001234567890"
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Pending;
    public int AttemptCount { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastAttemptAt { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
}
