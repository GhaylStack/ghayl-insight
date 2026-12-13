using GhaylInsight.Modules.Tickets.Sla;
using System.Globalization;
using System.Net;
using GhaylInsight.Framework.Core.Context;
using GhaylInsight.Framework.Core.Exceptions;
using GhaylInsight.Modules.Tickets.Contracts.v1.Tickets;
using GhaylInsight.Modules.Tickets.Data;
using GhaylInsight.Modules.Tickets.Domain;
using GhaylInsight.Modules.Tickets.Localization;
using Mediator;
using GhaylInsight.Framework.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GhaylInsight.Modules.Tickets.Features.v1.Tickets.CreateTicket;

public sealed class CreateTicketCommandHandler(
    TicketsDbContext dbContext,
    ICurrentUser currentUser, TicketServiceLevels sla)
    : ICommandHandler<CreateTicketCommand, Guid>
{
    public async ValueTask<Guid> Handle(CreateTicketCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var reporterId = currentUser.GetUserId();
        if (reporterId == Guid.Empty)
        {
            throw new CustomException(
                "Cannot create a ticket without an authenticated reporter.",
                (IEnumerable<string>?)null,
                HttpStatusCode.Unauthorized)
                .Localized<TicketsResources>("Tickets.ReporterRequired");
        }

        await using var tx = await sla.LockAsync(cancellationToken).ConfigureAwait(false);
        // Sequential, tenant-scoped ticket numbers (TK-1, …). Count ALL rows incl. soft-deleted so a
        // deleted number isn't reused; racing writers collide on the unique index (→ 409, retryable).
        long count = await dbContext.Tickets
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .LongCountAsync(cancellationToken)
            .ConfigureAwait(false);
        string number = $"TK-{(count + 1).ToString(CultureInfo.InvariantCulture)}";

        var ticket = Ticket.Create(
            number: number,
            title: command.Title,
            description: command.Description,
            priority: command.Priority,
            reporterUserId: reporterId,
            assignedToUserId: command.AssignedToUserId, createdAtUtc: sla.Now);
        await sla.PinAsync(ticket, command.Category, cancellationToken).ConfigureAwait(false);

        dbContext.Tickets.Add(ticket);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
        return ticket.Id;
    }
}
