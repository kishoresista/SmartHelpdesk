using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Helpdesk.Api.Endpoints;
using Helpdesk.Api.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHelpdesk(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddFixedWindowLimiter("api", w =>
    {
        w.PermitLimit = 60;
        w.Window = TimeSpan.FromMinutes(1);
    });
});

var app = builder.Build();

app.UseExceptionHandler();   // returns safe error details
app.UseDefaultFiles();       // serves the React build from wwwroot
app.UseStaticFiles();
app.UseRateLimiter();
app.MapHealthChecks("/health");
app.MapTicketEndpoints();

// Learning shortcut: creates tables on first run. Use EF migrations for real releases.
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>().Database.EnsureCreated();

app.Run();

public partial class Program; // lets integration tests start the app
