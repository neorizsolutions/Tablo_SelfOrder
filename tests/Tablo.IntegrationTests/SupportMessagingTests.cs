using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tablo.Api.Common;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Common.Models;
using Tablo.Application.PlatformAdmin;
using Tablo.Application.Support;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Infrastructure.Persistence;
using Xunit;

namespace Tablo.IntegrationTests;

public class SupportMessagingTests(TabloWebApplicationFactory factory) : IClassFixture<TabloWebApplicationFactory>
{
    private async Task<HttpClient> LoginAsync(string email, string password)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        login.EnsureSuccessStatusCode();
        var data = (await login.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", data.AccessToken);
        return client;
    }

    private async Task<HttpClient> SupportClientAsync()
    {
        // Exercise the dedicated role without storing the deployed account's password in tests.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var role = await db.Roles.IgnoreQueryFilters().SingleAsync(r => r.Id == Guid.Parse("7f0941ba-9058-4837-bf21-a5de5b3d6210"));
        var seed = await db.Employees.IgnoreQueryFilters().SingleAsync(e => e.Email == "support@tablo.com");
        seed.RestaurantId.Should().BeNull();
        seed.RoleId.Should().Be(role.Id);
        var suppliedPassword = Environment.GetEnvironmentVariable("TABLO_SUPPORT_TEST_PASSWORD");
        if (!string.IsNullOrEmpty(suppliedPassword))
        {
            hasher.VerifyPassword(suppliedPassword, seed.PasswordHash).Should().BeTrue();
            return await LoginAsync(seed.Email, suppliedPassword);
        }
        var suffix = Guid.NewGuid().ToString("N");
        var agent = new Employee { Username = "Support_" + suffix, Email = suffix + "@support.test", RoleId = role.Id, PasswordHash = hasher.HashPassword("SupportTest123!") };
        db.Employees.Add(agent);
        await db.SaveChangesAsync();
        return await LoginAsync(agent.Email, "SupportTest123!");
    }

    private async Task<(HttpClient Owner, Guid Id)> RestaurantAsync(HttpClient admin)
    {
        var suffix = Guid.NewGuid().ToString("N");
        var email = suffix + "@restaurant.test";
        var create = await admin.PostAsJsonAsync("/api/v1/platformadmin/restaurants", new CreatePlatformRestaurantRequest(
            RestaurantName: "Support Restaurant " + suffix, OwnerUsername: "Owner_" + suffix,
            OwnerEmail: email, OwnerPassword: "RestaurantTest123!", EnabledModules: new() { "DigitalMenu" }));
        create.EnsureSuccessStatusCode();
        var restaurant = (await create.Content.ReadFromJsonAsync<ApiResponse<PlatformRestaurantResponse>>())!.Data!;
        return (await LoginAsync(email, "RestaurantTest123!"), restaurant.Id);
    }

    private sealed class CountingEmailSender : ISupportEmailSender
    {
        public int Sends;
        public Task<SupportEmailResult> SendAsync(SupportEmailNotification notification, System.Threading.CancellationToken cancellationToken = default)
        {
            System.Threading.Interlocked.Increment(ref Sends);
            return Task.FromResult(new SupportEmailResult(true, false, "Accepted"));
        }
    }

    [Fact]
    public async Task Support_EmailQueue_ConcurrentWorkersSendOnlyOnce()
    {
        var admin = await LoginAsync("admin@tablo.com", "Admin123!");
        var (_, restaurantId) = await RestaurantAsync(admin);
        Guid messageId;
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var actor = await db.Employees.IgnoreQueryFilters().SingleAsync(e => e.RestaurantId == restaurantId);
            var message = new SupportMessage { RestaurantId = restaurantId, SenderId = actor.Id, SenderName = actor.Username,
                Body = "Need help", ClientMessageId = Guid.NewGuid(), EmailNotificationPending = true, EmailRestaurantName = "Cafe" };
            db.SupportMessages.Add(message); await db.SaveChangesAsync(); messageId = message.Id;
        }
        using var first = factory.Services.CreateScope();
        using var second = factory.Services.CreateScope();
        var sender = new CountingEmailSender();
        var settings = Microsoft.Extensions.Options.Options.Create(new SupportEmailSettings { Enabled = true });
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<Tablo.Infrastructure.Services.SupportEmailDispatcher>.Instance;
        var one = new Tablo.Infrastructure.Services.SupportEmailDispatcher(first.ServiceProvider.GetRequiredService<IApplicationDbContext>(), sender, settings, logger);
        var two = new Tablo.Infrastructure.Services.SupportEmailDispatcher(second.ServiceProvider.GetRequiredService<IApplicationDbContext>(), sender, settings, logger);
        await Task.WhenAll(one.DispatchAsync(), two.DispatchAsync());
        sender.Sends.Should().Be(1);
        using var verify = factory.Services.CreateScope();
        var saved = await verify.ServiceProvider.GetRequiredService<ApplicationDbContext>().SupportMessages.IgnoreQueryFilters().SingleAsync(m => m.Id == messageId);
        saved.EmailNotificationPending.Should().BeFalse();
        saved.EmailNotificationSentUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Support_AnonymousRequiresLogin_AndAgentCannotAccessOtherModules()
    {
        var anonymous = await factory.CreateClient().GetAsync("/api/v1/support/conversations");
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var agent = await SupportClientAsync();
        (await agent.GetAsync("/api/v1/support/conversations")).StatusCode.Should().Be(HttpStatusCode.OK);
        foreach (var path in new[] { "/api/v1/orders", "/api/v1/menu/categories", "/api/v1/platformadmin/restaurants" })
            (await agent.GetAsync(path)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await agent.GetAsync("/api/v1/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await agent.PostAsJsonAsync("/api/v1/auth/register-owner", new { })).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Support_RestaurantAgentAndSuperAdmin_CanExchangePrivateMessages()
    {
        var admin = await LoginAsync("admin@tablo.com", "Admin123!");
        var support = await SupportClientAsync();
        var (owner, id) = await RestaurantAsync(admin);
        var (other, otherId) = await RestaurantAsync(admin);
        var request = new SendSupportMessageRequest(Guid.NewGuid(), "Please help with my printer.");
        var send = await owner.PostAsJsonAsync("/api/v1/support/messages", request);
        send.EnsureSuccessStatusCode();
        var original = (await send.Content.ReadFromJsonAsync<ApiResponse<SupportMessageResponse>>())!.Data!;
        original.RestaurantId.Should().Be(id);
        original.FromSupport.Should().BeFalse();
        foreach (var client in new[] { support, admin })
        {
            var reply = await client.PostAsJsonAsync($"/api/v1/support/messages?restaurantId={id}", new SendSupportMessageRequest(Guid.NewGuid(), "We can help."));
            reply.EnsureSuccessStatusCode();
            (await reply.Content.ReadFromJsonAsync<ApiResponse<SupportMessageResponse>>())!.Data!.FromSupport.Should().BeTrue();
        }
        var messages = (await owner.GetFromJsonAsync<ApiResponse<PagedResponse<SupportMessageResponse>>>("/api/v1/support/messages"))!.Data!;
        messages.TotalCount.Should().Be(3);
        messages.Items.Should().OnlyContain(m => m.RestaurantId == id);
        (await other.GetAsync($"/api/v1/support/messages?restaurantId={id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await other.PostAsJsonAsync($"/api/v1/support/messages?restaurantId={id}", request)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var otherMessages = (await other.GetFromJsonAsync<ApiResponse<PagedResponse<SupportMessageResponse>>>("/api/v1/support/messages"))!.Data!;
        otherMessages.TotalCount.Should().Be(0);
        var ownInbox = (await owner.GetFromJsonAsync<ApiResponse<PagedResponse<SupportConversationResponse>>>("/api/v1/support/conversations"))!.Data!;
        ownInbox.Items.Should().ContainSingle(c => c.RestaurantId == id);
        var inbox = (await support.GetFromJsonAsync<ApiResponse<PagedResponse<SupportConversationResponse>>>("/api/v1/support/conversations?search=Support%20Restaurant"))!.Data!;
        inbox.Items.Should().Contain(c => c.RestaurantId == id && c.LastMessage == "We can help.");
        // Team members can initiate conversations even when the restaurant has not written first.
        (await support.PostAsJsonAsync($"/api/v1/support/messages?restaurantId={otherId}", new SendSupportMessageRequest(Guid.NewGuid(), "Welcome to Tablo support."))).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Support_RetriesDoNotDuplicate_AndValidationPreventsEmptyOrLongMessages()
    {
        var admin = await LoginAsync("admin@tablo.com", "Admin123!");
        var (owner, id) = await RestaurantAsync(admin);
        var request = new SendSupportMessageRequest(Guid.NewGuid(), "One message only.");
        var attempts = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => owner.PostAsJsonAsync("/api/v1/support/messages", request)));
        foreach (var attempt in attempts) attempt.EnsureSuccessStatusCode();
        (await owner.GetFromJsonAsync<ApiResponse<PagedResponse<SupportMessageResponse>>>("/api/v1/support/messages"))!.Data!.TotalCount.Should().Be(1);
        var changed = await owner.PostAsJsonAsync("/api/v1/support/messages", request with { Body = "Different content" });
        changed.IsSuccessStatusCode.Should().BeFalse();
        foreach (var body in new[] { "   ", new string('x', 4001) })
            (await owner.PostAsJsonAsync("/api/v1/support/messages", new SendSupportMessageRequest(Guid.NewGuid(), body))).IsSuccessStatusCode.Should().BeFalse();
        // Persisted account state is checked even when the access token has not expired.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var restaurant = await db.Restaurants.IgnoreQueryFilters().SingleAsync(r => r.Id == id);
        restaurant.AccessStatus = AccessStatus.Blocked;
        await db.SaveChangesAsync();
        (await owner.GetAsync("/api/v1/support/messages")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Support_MessageHistory_IsPaginatedInChronologicalOrder()
    {
        var admin = await LoginAsync("admin@tablo.com", "Admin123!");
        var (owner, id) = await RestaurantAsync(admin);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var actor = await db.Employees.IgnoreQueryFilters().SingleAsync(e => e.RestaurantId == id);
        for (var i = 0; i < 55; i++) db.SupportMessages.Add(new SupportMessage { RestaurantId = id, SenderId = actor.Id, SenderName = actor.Username, ClientMessageId = Guid.NewGuid(), Body = "Message " + i, CreatedUtc = DateTime.UtcNow.AddMinutes(i - 60) });
        await db.SaveChangesAsync();
        var latest = (await owner.GetFromJsonAsync<ApiResponse<PagedResponse<SupportMessageResponse>>>("/api/v1/support/messages?pageSize=50"))!.Data!;
        latest.TotalPages.Should().Be(2);
        latest.Items.First().Body.Should().Be("Message 5");
        latest.Items.Last().Body.Should().Be("Message 54");
        var older = (await owner.GetFromJsonAsync<ApiResponse<PagedResponse<SupportMessageResponse>>>("/api/v1/support/messages?page=2&pageSize=50"))!.Data!;
        older.Items.Should().HaveCount(5);
    }
}
