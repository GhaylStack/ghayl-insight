using GhaylInsight.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Billing.Contracts.v1.Invoices;

public sealed record GetInvoiceByIdQuery(Guid InvoiceId) : IQuery<InvoiceDto>;
