using LP.Domain.Features.Shared.EmailTemplates.Entities;
using LP.Domain.Shared.Contracts.Repositories;
using System;
using System.Collections.Generic;
using System.Text;

namespace LP.Domain.Features.Shared.EmailTemplates.Contracts.Repositories;

public interface IEmailTemplateRepository : IRepository<EmailTemplate>
{
}
