using LP.Domain.Features.IAM.Users.Contracts.Repositories;
using LP.Domain.Shared.Contracts.Repositories;
using LP.Domain.Shared.Entities;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.Shared.DataContext;

namespace LP.Persistence.Features.Shared.EmailTemplates.Repositories;

internal sealed class SharedEmailTemplateRepository(SharedDBContext context) : Repository<EmailTemplate>(context), IEmailTemplateRepository { }
