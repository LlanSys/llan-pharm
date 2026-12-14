using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;

namespace LP.Application.Features.Accounting.Stock;

public sealed class PostWriteDownValidator : AbstractValidator<PostWriteDownCommand>
{
    public PostWriteDownValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
