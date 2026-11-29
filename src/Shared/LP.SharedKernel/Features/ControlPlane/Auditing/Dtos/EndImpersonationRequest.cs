using System;

namespace LP.SharedKernel.Features.ControlPlane.Auditing.Dtos;

public record EndImpersonationRequest(Guid ImpersonationRecordId);
