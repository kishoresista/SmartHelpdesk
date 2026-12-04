using Helpdesk.Api.Domain;

namespace Helpdesk.Api.Application;

public record CreateTicketRequest(string? Title, string? Description);
public record ChangeStatusRequest(TicketStatus Status);
public record Classification(string Category, TicketPriority Priority);

public interface ITicketClassifier
{
    Task<Classification> ClassifyAsync(string title, string description, CancellationToken ct);
}

public interface ITicketRepository
{
    Task AddAsync(Ticket ticket, CancellationToken ct);
    Task<Ticket?> FindAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<Ticket>> ListAsync(CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
}
