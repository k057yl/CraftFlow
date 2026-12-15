using CraftFlow.SharedKernel.Dtos.Subscriptions;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Subscriptions.Admin.GetPendingInvoices;

public record GetPendingInvoicesQuery : IRequest<Result<List<PendingInvoiceDto>>>;