using LP.SharedKernel.Features.Shared.Notifications.Dtos;
using LP.SharedKernel.Dtos.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace LP.Application.Features.Shared.Notifications.Contracts.Interfaces;

public interface IEmailService
{
    Task<AppResponse<SendEmailResponse>> SendEmailAsync(SendEmailRequest sendEmailRequest, CancellationToken cancellationToken);
}
