using FluentValidation;
using Saea.Domain.Blocks.Entities;

namespace Saea.Application.Blocks;

public sealed class CreateBlockRequestValidator : AbstractValidator<CreateBlockRequest>
{
    public CreateBlockRequestValidator()
    {
        RuleFor(x => x.TargetType).IsInEnum().WithName("Tipo do alvo");
        RuleFor(x => x.TargetId).NotEmpty().WithMessage("Escolha o que será bloqueado.");
        RuleFor(x => x.Start).NotEmpty().WithName("Início");
        RuleFor(x => x.End).NotEmpty().WithName("Fim")
            .GreaterThan(x => x.Start).WithMessage("O fim do bloqueio deve ser posterior ao início.");
        RuleFor(x => x.Reason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage("Informe o motivo do bloqueio.")
            .MaximumLength(Block.MaxReasonLength).WithName("Motivo");
    }
}

public sealed class BlockScopeRequestValidator : AbstractValidator<BlockScopeRequest>
{
    public BlockScopeRequestValidator()
    {
        RuleFor(x => x.TargetType).IsInEnum().WithName("Tipo do alvo");
        RuleFor(x => x.TargetId).NotEmpty().WithMessage("Escolha o que será bloqueado.");
        RuleFor(x => x.Start).NotEmpty().WithName("Início");
        RuleFor(x => x.End).NotEmpty().WithName("Fim")
            .GreaterThan(x => x.Start).WithMessage("O fim do bloqueio deve ser posterior ao início.");
    }
}
