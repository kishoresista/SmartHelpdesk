using Helpdesk.Api.Domain;

namespace Helpdesk.Api.Application;

public class TicketService(ITicketRepository repository, ITicketClassifier classifier)
{
    public async Task<Ticket> CreateAsync(string title, string description, CancellationToken ct)
    {
        var result = await classifier.ClassifyAsync(title, description, ct);
        var ticket = new Ticket(title, description, result.Category, result.Priority);
        await repository.AddAsync(ticket, ct);
        await repository.SaveAsync(ct);
        return ticket;
    }

    public Task<IReadOnlyList<Ticket>> ListAsync(CancellationToken ct) => repository.ListAsync(ct);

    // null = ticket not found, false = move not allowed
    public async Task<bool?> ChangeStatusAsync(int id, TicketStatus next, CancellationToken ct)
    {
        var ticket = await repository.FindAsync(id, ct);
        if (ticket is null) return null;
        if (!ticket.TryMoveTo(next)) return false;
        await repository.SaveAsync(ct);
        return true;
    }
}
