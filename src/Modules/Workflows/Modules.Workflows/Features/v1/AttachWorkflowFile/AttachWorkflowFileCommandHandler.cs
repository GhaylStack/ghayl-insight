using GhaylInsight.Framework.Core.Exceptions;
using GhaylInsight.Modules.Files.Contracts.v1.Queries;
using GhaylInsight.Modules.Files.Contracts.v1.DTOs;
using GhaylInsight.Modules.Workflows.Domain;
using GhaylInsight.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylInsight.Modules.Workflows.Features.v1.AttachWorkflowFile;

public sealed class AttachWorkflowFileCommandHandler(WorkflowWriter writer, IMediator mediator) : ICommandHandler<AttachWorkflowFileCommand, Guid>
{
    public ValueTask<Guid> Handle(AttachWorkflowFileCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return writer.WriteAsync(async () =>
        {
            var db = writer.Db;
            var request = await db.Requests.SingleOrDefaultAsync(r => r.Id == command.Id, cancellationToken).ConfigureAwait(false)
                ?? throw WorkflowWriter.Missing();
            if (request.Status is not ("Draft" or "Returned") || !await writer.Access.OwnerAsync(request, cancellationToken).ConfigureAwait(false))
                throw new ForbiddenException();
            var file = await mediator.Send(new GetFileMetadataQuery(command.FileId), cancellationToken).ConfigureAwait(false);
            if (file.OwnerType != "WorkflowRequest" || file.OwnerId != request.Id || file.Visibility != Visibility.Private ||
                file.Status != FileAssetStatus.Available || file.DeletedOnUtc.HasValue) throw WorkflowWriter.Conflict();
            if (!await db.Attachments.AnyAsync(a => a.FileId == command.FileId, cancellationToken).ConfigureAwait(false))
                db.Attachments.Add(new WorkflowAttachment { TenantId = writer.Access.Tenant, RequestId = request.Id, FileId = command.FileId });
            return request.Id;
        }, cancellationToken);
    }
}
