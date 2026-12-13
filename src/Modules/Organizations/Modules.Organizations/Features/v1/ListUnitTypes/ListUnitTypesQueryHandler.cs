using GhaylInsight.Modules.Organizations.Authorization;
using GhaylInsight.Modules.Organizations.Contracts.v1;
using GhaylInsight.Modules.Organizations.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;
using P = GhaylInsight.Modules.Organizations.Contracts.Authorization.OrganizationsPermissions;

namespace GhaylInsight.Modules.Organizations.Features.v1.ListUnitTypes;

public sealed class ListUnitTypesQueryHandler(OrganizationsDbContext db, OrganizationAccess access)
    : IQueryHandler<ListUnitTypesQuery, List<UnitTypeDto>>
{
    public async ValueTask<List<UnitTypeDto>> Handle(ListUnitTypesQuery query, CancellationToken cancellationToken)
    {
        await access.RequireAsync(P.View, cancellationToken).ConfigureAwait(false);
        return await db.UnitTypes.OrderBy(t => t.Name).Select(t => new UnitTypeDto(t.Id, t.Name, t.ArabicName))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}
