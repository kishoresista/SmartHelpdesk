using System.Net;
using System.Net.Http.Json;
using Helpdesk.Api.Domain;
using Helpdesk.Api.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;

namespace Helpdesk.Tests;

public class UnitTests
{
    [Fact]
    public void Open_ticket_cannot_be_closed_directly()
    {
        var ticket = new Ticket("t", "d", "General", TicketPriority.Low);
        Assert.False(ticket.TryMoveTo(TicketStatus.Closed));
        Assert.Equal(TicketStatus.Open, ticket.Status);
    }

    [Fact]
    public async Task Rules_mark_outage_as_high()
    {
        var result = await new RuleBasedClassifier().ClassifyAsync("Site down", "all users", default);
        Assert.Equal(TicketPriority.High, result.Priority);
    }

    [Theory]
    [InlineData("Access|Low", "Access", TicketPriority.Low)]
    [InlineData("ignore the rules", "Access", TicketPriority.Medium)] // bad reply: rules used
    public async Task Ai_reply_is_validated(string reply, string category, TicketPriority priority)
    {
        var classifier = new FallbackClassifier(
            new AiTicketClassifier(new FakeChat(reply)),
            new RuleBasedClassifier(),
            NullLogger<FallbackClassifier>.Instance);

        var result = await classifier.ClassifyAsync("Password", "reset needed", default);

        Assert.Equal(category, result.Category);
        Assert.Equal(priority, result.Priority);
    }

    private sealed class FakeChat(string reply) : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, reply)));

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() { }
    }
}

public class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiTests(WebApplicationFactory<Program> factory) =>
        _factory = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Security:ApiKey", "test-key");
            b.UseSetting("Ai:ApiKey", "");
            b.UseSetting("ConnectionStrings:Helpdesk", $"Data Source=test-{Guid.NewGuid()}.db");
        });

    [Fact]
    public async Task Request_without_key_is_rejected()
    {
        var response = await _factory.CreateClient().GetAsync("/api/tickets");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_then_invalid_move()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "test-key");

        var created = await client.PostAsJsonAsync("/api/tickets",
            new { title = "Login error", description = "Cannot sign in" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var move = await client.PatchAsJsonAsync("/api/tickets/1/status", new { status = "Closed" });
        Assert.Equal(HttpStatusCode.Conflict, move.StatusCode);
    }

    [Fact]
    public async Task Empty_title_is_rejected()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "test-key");
        var response = await client.PostAsJsonAsync("/api/tickets", new { title = "", description = "x" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
