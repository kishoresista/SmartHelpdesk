using Helpdesk.Api.Application;

namespace Helpdesk.Api.Endpoints;

public static class TicketEndpoints
{
    public static void MapTicketEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api/tickets").RequireRateLimiting("api");

        // Simple shared key for learning; replace with Microsoft Entra ID later
        api.AddEndpointFilter(async (context, next) =>
        {
            var expected = app.Configuration["Security:ApiKey"];
            var supplied = context.HttpContext.Request.Headers["X-Api-Key"].ToString();
            return !string.IsNullOrEmpty(expected) && supplied == expected
                ? await next(context)
                : Results.Unauthorized();
        });

        api.MapGet("/", async (TicketService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(ct)));

        api.MapPost("/", async (CreateTicketRequest request, TicketService service, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 120 ||
                string.IsNullOrWhiteSpace(request.Description) || request.Description.Length > 2000)
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["ticket"] = ["Title (max 120) and description (max 2000) are required."]
                });

            var ticket = await service.CreateAsync(request.Title, request.Description, ct);
            return Results.Created($"/api/tickets/{ticket.Id}", ticket);
        });

        api.MapPatch("/{id:int}/status",
            async (int id, ChangeStatusRequest request, TicketService service, CancellationToken ct) =>
                await service.ChangeStatusAsync(id, request.Status, ct) switch
                {
                    null => Results.NotFound(),
                    false => Results.Conflict("That status change is not allowed."),
                    true => Results.NoContent()
                });
    }
}
