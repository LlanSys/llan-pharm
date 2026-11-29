using MediatR;
using LP.SharedKernel.Dtos.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace LP.SharedKernel.Features.Shared.Notifications.Dtos;

public record SendEmailRequest : IRequest<AppResponse<SendEmailResponse>>
{
    public string? To { get; set; }
    public string? Subject { get; set; }
    public string? Body { get; set; }
}
