using GhaylInsight.Modules.Identity.Contracts.Services;
using GhaylInsight.Framework.Eventing.Abstractions;
using GhaylInsight.Framework.Web.Realtime;
using GhaylInsight.Modules.Notifications.Data;
using GhaylInsight.Modules.Notifications.Domain;
using GhaylInsight.Modules.Tickets.Contracts.Events;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace GhaylInsight.Modules.Notifications.IntegrationEventHandlers;

public sealed class TicketSlaBreachedEventHandler(NotificationsDbContext db, IHubContext<AppHub> hub, IMobileNotificationDelivery? push = null)
    : IIntegrationEventHandler<TicketSlaBreachedEvent>
{
    public async Task HandleAsync(TicketSlaBreachedEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);
        var item = Notification.Create(@event.RecipientId.ToString(), "ticket.sla", "Ticket service deadline exceeded",
            @event.Target, $"/tickets/{@event.TicketId}", @event.Source,
            new { @event.TicketId, @event.Target, @event.DueAtUtc }, @event.Id);
        await NotificationDelivery.DeliverAsync(db, hub, @event.TenantId, item, ct, push).ConfigureAwait(false);
    }
}
