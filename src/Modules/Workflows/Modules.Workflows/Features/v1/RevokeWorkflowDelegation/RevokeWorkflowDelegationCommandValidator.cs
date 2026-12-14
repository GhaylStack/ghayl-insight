using FluentValidation;
using GhaylInsight.Modules.Workflows.Contracts.v1;

namespace GhaylInsight.Modules.Workflows.Features.v1.RevokeWorkflowDelegation;

public sealed class RevokeWorkflowDelegationCommandValidator : AbstractValidator<RevokeWorkflowDelegationCommand>
{
    public RevokeWorkflowDelegationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
