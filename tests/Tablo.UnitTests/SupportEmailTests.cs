using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Common.Models;
using Tablo.Application.Support;
using Tablo.Domain.Entities;
using Tablo.Infrastructure.Persistence;
using Tablo.Infrastructure.Services;

namespace Tablo.UnitTests;

public class SupportEmailTests
{
    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> callback) : HttpMessageHandler
    {
        public int Requests { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        { Requests++; return callback(request); }
    }

    [Fact]
    public async Task Resend_UsesFixedRecipientAndStableIdempotencyKey_WithoutMessageContents()
    {
        var id = Guid.NewGuid();
        var handler = new Handler(async request =>
        {
            Assert.Equal("https://api.resend.com/emails", request.RequestUri!.ToString());
            Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
            Assert.Equal("test-key", request.Headers.Authorization.Parameter);
            Assert.Equal($"tablo-support/{id:N}", request.Headers.GetValues("Idempotency-Key").Single());
            var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            Assert.Equal("notifications@neorizsolutions.com", json.RootElement.GetProperty("from").GetString());
            Assert.Equal("neorizsolutions@gmail.com", json.RootElement.GetProperty("to")[0].GetString());
            Assert.Contains("/platform/support", json.RootElement.GetProperty("text").GetString());
            Assert.False(json.RootElement.TryGetProperty("html", out _));
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"id\":\"email-1\"}") };
        });
        var sender = new ResendSupportEmailSender(new HttpClient(handler), Options.Create(new SupportEmailSettings { Enabled = true, ApiKey = "test-key" }));
        Assert.True((await sender.SendAsync(new(id, Guid.NewGuid(), "Restaurant", DateTime.UtcNow))).Accepted);
    }

    [Theory]
    [InlineData(429, true)]
    [InlineData(503, true)]
    [InlineData(401, false)]
    [InlineData(422, false)]
    public async Task Resend_ClassifiesFailuresWithoutReturningProviderBodies(int status, bool retry)
    {
        var handler = new Handler(_ => Task.FromResult(new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent("sensitive-provider-error") }));
        var sender = new ResendSupportEmailSender(new HttpClient(handler), Options.Create(new SupportEmailSettings { Enabled = true, ApiKey = "test-key" }));
        var result = await sender.SendAsync(new(Guid.NewGuid(), Guid.NewGuid(), "Restaurant", DateTime.UtcNow));
        Assert.False(result.Accepted);
        Assert.Equal(retry, result.Retryable);
        Assert.Equal($"HTTP_{status}", result.Status);
    }

    [Fact]
    public async Task Resend_Disabled_DoesNotMakeNetworkRequests()
    {
        var handler = new Handler(_ => throw new Exception("Must not send"));
        var sender = new ResendSupportEmailSender(new HttpClient(handler), Options.Create(new SupportEmailSettings()));
        Assert.Equal("Disabled", (await sender.SendAsync(new(Guid.NewGuid(), Guid.NewGuid(), "Restaurant", DateTime.UtcNow))).Status);
        Assert.Equal(0, handler.Requests);
    }

    private static ApplicationDbContext Database() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
        new Mock<ICurrentTenant>().Object, new Mock<IEncryptionService>().Object);

    [Fact]
    public async Task Queue_AcceptedEmail_IsPersistedAndNotSentAgain()
    {
        using var db = Database();
        var message = new SupportMessage { EmailNotificationPending = true, EmailRestaurantName = "Cafe" };
        db.SupportMessages.Add(message); await db.SaveChangesAsync();
        var sender = new Mock<ISupportEmailSender>();
        sender.Setup(s => s.SendAsync(It.IsAny<SupportEmailNotification>(), It.IsAny<CancellationToken>())).ReturnsAsync(new SupportEmailResult(true, false, "Accepted"));
        var dispatcher = new SupportEmailDispatcher(db, sender.Object, Options.Create(new SupportEmailSettings { Enabled = true }), NullLogger<SupportEmailDispatcher>.Instance);
        await dispatcher.DispatchAsync(); await dispatcher.DispatchAsync();
        Assert.NotNull(message.EmailNotificationSentUtc);
        Assert.False(message.EmailNotificationPending);
        sender.Verify(s => s.SendAsync(It.IsAny<SupportEmailNotification>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Queue_FailedEmail_RetriesOnlyTransientFailures(bool retryable)
    {
        using var db = Database();
        var message = new SupportMessage { EmailNotificationPending = true };
        db.SupportMessages.Add(message); await db.SaveChangesAsync();
        var sender = new Mock<ISupportEmailSender>();
        sender.Setup(s => s.SendAsync(It.IsAny<SupportEmailNotification>(), It.IsAny<CancellationToken>())).ReturnsAsync(new SupportEmailResult(false, retryable, "HTTP_429"));
        await new SupportEmailDispatcher(db, sender.Object, Options.Create(new SupportEmailSettings { Enabled = true }), NullLogger<SupportEmailDispatcher>.Instance).DispatchAsync();
        Assert.Equal(retryable, message.EmailNotificationPending);
        Assert.Equal(1, message.EmailNotificationAttempts);
        Assert.Null(message.EmailNotificationSentUtc);
        if (retryable) Assert.True(message.EmailNotificationNextAttemptUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task Queue_DoesNotRetryAfterProviderDeduplicationWindow()
    {
        using var db = Database();
        var message = new SupportMessage { EmailNotificationPending = true, CreatedUtc = DateTime.UtcNow.AddDays(-2) };
        db.SupportMessages.Add(message); await db.SaveChangesAsync();
        var sender = new Mock<ISupportEmailSender>();
        await new SupportEmailDispatcher(db, sender.Object, Options.Create(new SupportEmailSettings { Enabled = true }), NullLogger<SupportEmailDispatcher>.Instance).DispatchAsync();
        Assert.Equal("RetryWindowExpired", message.EmailNotificationStatus);
        Assert.False(message.EmailNotificationPending);
        sender.Verify(s => s.SendAsync(It.IsAny<SupportEmailNotification>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Support_OnlyNewRestaurantMessagesAreQueued_AndRetryDoesNotCreateAnother()
    {
        using var db = Database();
        var restaurant = new Restaurant { Name = "Cafe" };
        var role = new Role { Name = "RestaurantOwner" };
        var actor = new Employee { Username = "Owner", RestaurantId = restaurant.Id, Restaurant = restaurant, RoleId = role.Id, Role = role };
        db.Employees.Add(actor); await db.SaveChangesAsync();
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.IsAuthenticated).Returns(true);
        currentUser.SetupGet(u => u.Id).Returns(actor.Id);
        var service = new SupportService(db, currentUser.Object, Options.Create(new SupportEmailSettings { Enabled = true }));
        var request = new SendSupportMessageRequest(Guid.NewGuid(), "Help");
        await service.SendMessageAsync(null, request); await service.SendMessageAsync(null, request);
        Assert.True((await db.SupportMessages.SingleAsync()).EmailNotificationPending);
        actor.Restaurant = null; actor.RestaurantId = null; role.Name = "SupportAgent";
        await db.SaveChangesAsync();
        await service.SendMessageAsync(restaurant.Id, new(Guid.NewGuid(), "Reply"));
        Assert.Single(await db.SupportMessages.Where(m => m.EmailNotificationPending).ToListAsync());

        // When SupportAgent opens messages, escalation email is cancelled and marked OpenedBeforeEscalation
        var unread = await db.SupportMessages.SingleAsync(m => m.EmailNotificationPending);
        Assert.Null(unread.ReadAtUtc);
        await service.GetMessagesAsync(restaurant.Id, new PagedRequest { Page = 1, PageSize = 20 });
        var readMessage = await db.SupportMessages.SingleAsync(m => m.Id == unread.Id);
        Assert.NotNull(readMessage.ReadAtUtc);
        Assert.False(readMessage.EmailNotificationPending);
        Assert.Equal("OpenedBeforeEscalation", readMessage.EmailNotificationStatus);
    }
}
