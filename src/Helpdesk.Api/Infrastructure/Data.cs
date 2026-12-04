using Helpdesk.Api.Application;
using Helpdesk.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Api.Infrastructure;

public class HelpdeskDbContext(DbContextOptions<HelpdeskDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Ticket>(e =>
        {
            e.Property(t => t.Title).HasMaxLength(120);
            e.Property(t => t.Description).HasMaxLength(2000);
            e.Property(t => t.Category).HasMaxLength(40);
            e.HasIndex(t => t.Status);
        });
    }
}

public class TicketRepository(HelpdeskDbContext db) : ITicketRepository
{
    public async Task AddAsync(Ticket ticket, CancellationToken ct) => await db.Tickets.AddAsync(ticket, ct);

    public Task<Ticket?> FindAsync(int id, CancellationToken ct) =>
        db.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct);

    // Read-only query: no change tracking, newest first, capped at 100
    public async Task<IReadOnlyList<Ticket>> ListAsync(CancellationToken ct) =>
        await db.Tickets.AsNoTracking().OrderByDescending(t => t.Id).Take(100).ToListAsync(ct);

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
