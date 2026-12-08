using CraftFlow.SharedKernel.Dtos.Sanitation;
using CraftFlow.SharedKernel.Result;
using MediatR;

namespace CraftFlow.Api.Modules.CoreDomainServices.Sanitation.GetFacilitiesSanitationStatus;

public record GetFacilitiesSanitationStatusQuery : IRequest<Result<List<FacilitySanitationStatusDto>>>;