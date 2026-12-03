using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
namespace LP.Application.Features.Operations.ProfessionalAccess;
// A live domain eligibility check, not an executed prescription decision or a transferable permission token.
// The calling workflow must also enforce live IAM permission/MFA and coordinate its transaction before mutation.
public interface IProfessionalAccessEvaluator
{
    Task<ProfessionalAccessDecision> EvaluateAsync(Guid branchId, ProfessionalAction action, bool offline, CancellationToken ct);
}
