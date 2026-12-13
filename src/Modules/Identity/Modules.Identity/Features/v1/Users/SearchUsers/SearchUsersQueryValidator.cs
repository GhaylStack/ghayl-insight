using FluentValidation;
using GhaylInsight.Framework.Core.Localization;
using GhaylInsight.Framework.Web.Validation;
using GhaylInsight.Modules.Identity.Contracts.v1.Users.SearchUsers;
using Microsoft.Extensions.Localization;

namespace GhaylInsight.Modules.Identity.Features.v1.Users.SearchUsers;

public sealed class SearchUsersQueryValidator : AbstractValidator<SearchUsersQuery>
{
    public SearchUsersQueryValidator(IStringLocalizer<SharedResources> localizer)
    {
        Include(new PagedQueryValidator<SearchUsersQuery>(localizer));

        RuleFor(q => q.Search)
            .MaximumLength(200)
            .When(q => !string.IsNullOrEmpty(q.Search));

        RuleFor(q => q.RoleId)
            .MaximumLength(450)
            .When(q => !string.IsNullOrEmpty(q.RoleId));
    }
}