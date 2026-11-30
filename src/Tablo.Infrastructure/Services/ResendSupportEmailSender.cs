using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Tablo.Application.Support;

namespace Tablo.Infrastructure.Services;

public class ResendSupportEmailSender(HttpClient client, IOptions<SupportEmailSettings> options) : ISupportEmailSender
{
    public async Task<SupportEmailResult> SendAsync(SupportEmailNotification notification, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!settings.Enabled) return new(false, true, "Disabled");
        if (string.IsNullOrWhiteSpace(settings.ApiKey) || !MailAddress.TryCreate(settings.FromEmail, out _)
            || !MailAddress.TryCreate(settings.ToEmail, out _)
            || !Uri.TryCreate(settings.InboxUrl, UriKind.Absolute, out var inbox) || inbox.Scheme != "https")
            return new(false, false, "ConfigurationError");

        // Plain text, fixed recipient, and a fixed HTTPS endpoint; no chat contents leave the inbox.
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        request.Headers.Add("Idempotency-Key", $"tablo-support/{notification.MessageId:N}");
        request.Content = JsonContent.Create(new
        {
            from = settings.FromEmail,
            to = new[] { settings.ToEmail },
            subject = $"[Escalation] Unopened support message from {notification.RestaurantName}",
            text = $"A customer support message from {notification.RestaurantName} has NOT been opened by the support team within 5 minutes.\n\n"
                + $"Restaurant: {notification.RestaurantName}\n"
                + $"Restaurant ID: {notification.RestaurantId}\nReceived (UTC): {notification.CreatedUtc:O}\n"
                + $"\nPlease open the private support inbox immediately: {settings.InboxUrl}\n\nMessage reference: {notification.MessageId}"
        });
        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                var payload = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
                return payload.ValueKind == JsonValueKind.Object && payload.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(id.GetString())
                    ? new(true, false, "Accepted") : new(false, true, "InvalidResponse");
            }
            var retryable = response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout or HttpStatusCode.Conflict
                || (int)response.StatusCode >= 500;
            return new(false, retryable, $"HTTP_{(int)response.StatusCode}");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return new(false, true, "Timeout"); }
        catch (HttpRequestException) { return new(false, true, "NetworkError"); }
        catch (JsonException) { return new(false, true, "InvalidResponse"); }
    }
}
