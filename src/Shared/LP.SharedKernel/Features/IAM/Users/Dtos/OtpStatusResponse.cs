using System;
using System.Collections.Generic;
using System.Text;

namespace LP.SharedKernel.Features.IAM.Users.Dtos;

public record OtpStatusResponse(
    bool IsConfigured,
    bool IsEnabled,
    string ProviderName,
    string DisplayName
);
