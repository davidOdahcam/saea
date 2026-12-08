namespace Saea.Application.Notifications.Email;

internal enum EmailTone
{
    Info,
    Success,
    Danger
}

internal sealed record EmailDetail(string Label, string Value);

internal sealed record EmailNotice(string Label, string Text);

/// <summary>No texto simples, que não tem botão, vira <see cref="TextLead"/> seguido do endereço.</summary>
internal sealed record EmailAction(string Label, string Url, string TextLead);

/// <summary>
/// O <see cref="EmailTemplate"/> monta com ele o texto simples e o HTML, para que as duas versões
/// nunca digam coisas diferentes.
/// </summary>
internal sealed record EmailContent
{
    public required string Subject { get; init; }

    /// <summary>Só no HTML: o texto simples não o repete, porque ele já está no assunto.</summary>
    public required string Title { get; init; }

    /// <summary>Resumo que os clientes de e-mail mostram depois do assunto, na lista de mensagens; só no HTML.</summary>
    public required string Preheader { get; init; }

    public EmailTone Tone { get; init; } = EmailTone.Info;
    public required string Greeting { get; init; }
    public IReadOnlyList<string> Intro { get; init; } = [];
    public EmailNotice? Notice { get; init; }
    public IReadOnlyList<EmailDetail> Details { get; init; } = [];
    public IReadOnlyList<string> Notes { get; init; } = [];
    public EmailAction? Action { get; init; }
    public IReadOnlyList<string> Outro { get; init; } = [];
}
