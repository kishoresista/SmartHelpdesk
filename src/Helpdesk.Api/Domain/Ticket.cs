namespace Helpdesk.Api.Domain;

public enum TicketStatus { Open, InProgress, Resolved, Closed }
public enum TicketPriority { Low, Medium, High }

public class Ticket
{
    public int Id { get; private set; }
    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string Category { get; private set; } = "General";
    public TicketPriority Priority { get; private set; }
    public TicketStatus Status { get; private set; } = TicketStatus.Open;
    public DateTime CreatedUtc { get; private set; } = DateTime.UtcNow;

    private Ticket() { } // used by EF Core

    public Ticket(string title, string description, string category, TicketPriority priority)
    {
        Title = title.Trim();
        Description = description.Trim();
        Category = category;
        Priority = priority;
    }

    // Business rule: only these status moves are allowed
    public bool TryMoveTo(TicketStatus next)
    {
        var allowed = (Status, next) switch
        {
            (TicketStatus.Open, TicketStatus.InProgress) => true,
            (TicketStatus.InProgress, TicketStatus.Resolved) => true,
            (TicketStatus.Resolved, TicketStatus.Closed) => true,
            (TicketStatus.Resolved, TicketStatus.InProgress) => true,
            _ => false
        };
        if (allowed) Status = next;
        return allowed;
    }
}
