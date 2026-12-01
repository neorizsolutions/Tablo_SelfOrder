namespace Tablo.Application.Support;

public class SupportEmailSettings
{
    public bool Enabled { get; set; }
    public string ApiKey { get; set; } = "";
    public string FromEmail { get; set; } = "notifications@neorizsolutions.com";
    public string ToEmail { get; set; } = "neorizsolutions@gmail.com";
    public string InboxUrl { get; set; } = "https://tabloself.neorizsolutions.com/platform/support";
    public int EscalationMinutes { get; set; } = 5;
}

public record SupportEmailNotification(Guid MessageId, Guid RestaurantId, string RestaurantName, DateTime CreatedUtc);
public record SupportEmailResult(bool Accepted, bool Retryable, string Status);

public interface ISupportEmailSender
{
    Task<SupportEmailResult> SendAsync(SupportEmailNotification notification, CancellationToken cancellationToken = default);
}
