using FluentValidation;
using GhaylInsight.Modules.Organizations.Contracts.v1;
using GhaylInsight.Modules.Organizations.Localization;
using Microsoft.Extensions.Localization;

namespace GhaylInsight.Modules.Organizations.Features.v1.MoveUnit;

public sealed class MoveUnitCommandValidator : AbstractValidator<MoveUnitCommand>
{
    public MoveUnitCommandValidator(IStringLocalizer<OrganizationsResources> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        RuleFor(x => x.Id).NotEmpty().WithName(localizer["Organizations.Field.Id"]);
    }
}
