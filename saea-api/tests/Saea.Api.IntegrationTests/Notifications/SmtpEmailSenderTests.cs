using System.Net.Http.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Settings;
using Saea.Application.Notifications.Email;
using Saea.Infra.Services;

namespace Saea.Api.IntegrationTests.Notifications;

public class SmtpEmailSenderTests : IAsyncLifetime
{
    private const int SmtpPort = 1025;
    private const int ApiPort = 8025;

    private readonly IContainer _mailpit = new ContainerBuilder("axllent/mailpit:v1.33.0")
        .WithPortBinding(SmtpPort, assignRandomHostPort: true)
        .WithPortBinding(ApiPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request.ForPort(ApiPort).ForPath("/livez")))
        .Build();

    public Task InitializeAsync() => _mailpit.StartAsync();

    public Task DisposeAsync() => _mailpit.DisposeAsync().AsTask();

    private SmtpEmailSender Sender() => new(Options.Create(new EmailSettings
    {
        Enabled = true,
        Host = _mailpit.Hostname,
        Port = _mailpit.GetMappedPublicPort(SmtpPort),
        Security = EmailSecurity.Auto,
        FromAddress = "nao-responda@saea.ufrrj.br",
        FromName = "SAEA"
    }));

    private HttpClient MailpitApi() => new() { BaseAddress = new Uri($"http://{_mailpit.Hostname}:{_mailpit.GetMappedPublicPort(ApiPort)}") };

    [Fact]
    public async Task Mensagem_chega_ao_servidor_com_remetente_destinatario_assunto_e_acentos()
    {
        await Sender().SendAsync(new EmailMessage("maria@saea.ufrrj.br", "Maria Ação", "Reserva aprovada: Cabine de estudo em 03/11 às 10:00",
            "Olá, Maria Ação.\n\nSua reserva foi aprovada."));

        using var api = MailpitApi();
        var summary = Assert.Single((await api.GetFromJsonAsync<MailpitList>("/api/v1/messages"))!.Messages);
        Assert.Equal(new MailpitAddress("SAEA", "nao-responda@saea.ufrrj.br"), summary.From);
        Assert.Equal([new MailpitAddress("Maria Ação", "maria@saea.ufrrj.br")], summary.To);
        Assert.Equal("Reserva aprovada: Cabine de estudo em 03/11 às 10:00", summary.Subject);

        var message = await api.GetFromJsonAsync<MailpitMessage>($"/api/v1/message/{summary.Id}");
        Assert.Equal("Olá, Maria Ação.\n\nSua reserva foi aprovada.", message!.Text.ReplaceLineEndings("\n").TrimEnd());
        Assert.Equal("", message.Html);
    }

    [Fact]
    public async Task Mensagem_com_html_leva_o_texto_o_html_e_a_assinatura_embutida()
    {
        var html = $"<!DOCTYPE html><html><body><img src=\"cid:{EmailLogo.ContentId}\" alt=\"UFRRJ\"><p>Olá, Maria Ação.</p></body></html>";

        await Sender().SendAsync(new EmailMessage("maria@saea.ufrrj.br", "Maria Ação", "Reserva aprovada", "Olá, Maria Ação.", html));

        using var api = MailpitApi();
        var summary = Assert.Single((await api.GetFromJsonAsync<MailpitList>("/api/v1/messages"))!.Messages);
        var message = (await api.GetFromJsonAsync<MailpitMessage>($"/api/v1/message/{summary.Id}"))!;
        Assert.Equal("Olá, Maria Ação.", message.Text.ReplaceLineEndings("\n").TrimEnd());
        Assert.Contains("<p>Olá, Maria Ação.</p>", message.Html);
        var logo = Assert.Single(message.Inline);
        Assert.Equal((EmailLogo.ContentId, EmailLogo.MediaType, EmailLogo.ReadPng().Length), (logo.ContentId, logo.ContentType, logo.Size));
        Assert.Empty(message.Attachments);
    }

    private sealed record MailpitAddress(string Name, string Address);

    private sealed record MailpitSummary(string Id, MailpitAddress From, List<MailpitAddress> To, string Subject);

    private sealed record MailpitList(List<MailpitSummary> Messages);

    private sealed record MailpitPart(string ContentId, string ContentType, int Size);

    private sealed record MailpitMessage(string Text, string Html, List<MailpitPart> Inline, List<MailpitPart> Attachments);
}
