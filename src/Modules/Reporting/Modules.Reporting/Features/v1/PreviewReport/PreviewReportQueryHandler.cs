using GhaylInsight.Modules.Reporting.Contracts;
using GhaylInsight.Modules.Reporting.Contracts.v1;
using Mediator;

namespace GhaylInsight.Modules.Reporting.Features.v1.PreviewReport;

public sealed class PreviewReportQueryHandler(ReportService service) : IQueryHandler<PreviewReportQuery, ReportResult>
{
    public async ValueTask<ReportResult> Handle(PreviewReportQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var output = await service.ExecuteAsync(query.Id, query.Parameters, null, cancellationToken).ConfigureAwait(false);
        return output.Result!;
    }
}