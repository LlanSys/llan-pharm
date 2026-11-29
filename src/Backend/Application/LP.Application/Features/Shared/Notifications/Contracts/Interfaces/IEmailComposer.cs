using LP.SharedKernel.Features.Shared.Notifications.Dtos;
using LP.Application.Features.IAM.Users.IntegrationEvents;
using LP.Domain.Features.IAM.Users.Events;
using LP.Domain.Shared.Contracts.Common;
using LP.Domain.Shared.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.EmailTemplates.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace LP.Application.Features.Shared.Notifications.Contracts.Interfaces;

public interface IEmailComposer<TEvent> where TEvent : IIntegrationEvent
{
    Task<AppResponse<ComposeEmailResponse>> ComposeAsync(TEvent evt, CancellationToken ct);
    Task<EmailTemplate?> ResolveTemplateAsync(EmailTemplateType emailTemplateType, CancellationToken cancellationToken);

}
