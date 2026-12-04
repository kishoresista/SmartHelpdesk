using System.ClientModel;
using Helpdesk.Api.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OpenAI;

namespace Helpdesk.Api.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddHelpdesk(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<HelpdeskDbContext>(o =>
        {
            var connection = config.GetConnectionString("Helpdesk") ?? "Data Source=helpdesk.db";
            if (config["Database:Provider"] == "SqlServer") o.UseSqlServer(connection);
            else o.UseSqlite(connection);
        });

        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<TicketService>();
        services.AddSingleton<RuleBasedClassifier>();

        // Factory: choose the classifier from configuration
        var key = config["Ai:ApiKey"];
        if (string.IsNullOrWhiteSpace(key))
        {
            services.AddSingleton<ITicketClassifier>(sp => sp.GetRequiredService<RuleBasedClassifier>());
            return services;
        }

        var model = config["Ai:Model"] ?? throw new InvalidOperationException("Ai:Model is missing");
        var options = new OpenAIClientOptions();
        if (config["Ai:Endpoint"] is { Length: > 0 } endpoint) options.Endpoint = new Uri(endpoint);

        services.AddSingleton<IChatClient>(
            new OpenAIClient(new ApiKeyCredential(key), options).GetChatClient(model).AsIChatClient());
        services.AddSingleton<ITicketClassifier>(sp => new FallbackClassifier(
            new AiTicketClassifier(sp.GetRequiredService<IChatClient>()),
            sp.GetRequiredService<RuleBasedClassifier>(),
            sp.GetRequiredService<ILogger<FallbackClassifier>>()));
        return services;
    }
}
