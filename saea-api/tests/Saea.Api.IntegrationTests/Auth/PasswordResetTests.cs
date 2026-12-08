using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Auth;
using Saea.Application.Common.Interfaces;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Notifications.Entities;
using Saea.Infra.Persistence;
using Saea.IoC.Middleware;

namespace Saea.Api.IntegrationTests.Auth;

[Collection(nameof(ApiCollection))]
public partial class PasswordResetTests(SaeaApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [GeneratedRegex("/auth/reset-password#token=([A-Za-z0-9_-]+)")]
    private static partial Regex ResetLink();

    /// <summary>Nos testes, a rotina de envio roda a cada segundo.</summary>
    private async Task<EmailMessage> WaitForEmailAsync(string address)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (true)
        {
            var email = factory.Emails.Sent.LastOrDefault(m => m.ToAddress == address);
            if (email is not null)
                return email;
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"O e-mail de recuperação não chegou a {address}.");
            await Task.Delay(200);
        }
    }

    private async Task<List<Notification>> ResetEmailsInOutboxAsync(Guid userId)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<SaeaDbContext>().Notifications.AsNoTracking()
            .Where(n => n.UserId == userId && n.Type == NotificationType.PasswordReset)
            .ToListAsync();
    }

    [Fact]
    public async Task Pedido_manda_o_link_por_email_e_o_link_cria_a_nova_senha()
    {
        var user = await factory.CreateUserAsync();

        var request = await _client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest(user.Email.ToUpperInvariant()));
        Assert.Equal(HttpStatusCode.Accepted, request.StatusCode);

        var email = await WaitForEmailAsync(user.Email);
        Assert.Equal("Recuperação de senha do SAEA", email.Subject);
        var token = ResetLink().Match(email.Body).Groups[1].Value;
        Assert.Contains($"/auth/reset-password#token={token}", email.HtmlBody);

        var reset = await _client.PostAsJsonAsync("/api/auth/reset-password", new NewPasswordRequest(token, "Nova@Senha1"));
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        var oldLogin = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(user.Email, TestData.DefaultPassword));
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        var newLogin = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(user.Email, "Nova@Senha1"));
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        var reuse = await _client.PostAsJsonAsync("/api/auth/reset-password", new NewPasswordRequest(token, "Outra@Senha1"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, reuse.StatusCode);
        Assert.Equal(ErrorCodes.PasswordResetInvalidLink, (await reuse.Content.ReadFromJsonAsync<ErrorResponse>())!.Code);
    }

    [Fact]
    public async Task Banco_guarda_so_o_hash_do_token_e_apaga_o_texto_do_email_depois_do_envio()
    {
        var user = await factory.CreateUserAsync();

        await _client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest(user.Email));
        var token = ResetLink().Match((await WaitForEmailAsync(user.Email)).Body).Groups[1].Value;

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
        var saved = await db.PasswordResetTokens.AsNoTracking().SingleAsync(t => t.UserId == user.Id);
        Assert.NotEqual(token, saved.TokenHash);
        Assert.Equal(64, saved.TokenHash.Length);

        var deadline = DateTime.UtcNow.AddSeconds(5);
        Notification outbox;
        while ((outbox = Assert.Single(await ResetEmailsInOutboxAsync(user.Id))).SentAt is null && DateTime.UtcNow < deadline)
            await Task.Delay(100);
        Assert.Equal((Notification.RedactedBody, (string?)null), (outbox.Body, outbox.HtmlBody));
        Assert.Null(outbox.ReservationId);
    }

    [Fact]
    public async Task Email_sem_conta_recebe_a_mesma_resposta_e_nada_e_enviado()
    {
        var address = $"{Guid.NewGuid():N}@saea.ufrrj.br";

        var response = await _client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest(address));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<SaeaDbContext>().Notifications.AnyAsync(n => n.RecipientEmail == address));
    }

    [Fact]
    public async Task Link_inventado_responde_422_com_o_codigo_do_link_invalido()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/reset-password", new NewPasswordRequest("inventado", "Nova@Senha1"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ErrorCodes.PasswordResetInvalidLink, (await response.Content.ReadFromJsonAsync<ErrorResponse>())!.Code);
    }

    [Fact]
    public async Task Dados_invalidos_respondem_400_nos_campos()
    {
        var forgot = await _client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest("nao-e-email"));
        var reset = await _client.PostAsJsonAsync("/api/auth/reset-password", new NewPasswordRequest("", "123"));

        Assert.Equal(HttpStatusCode.BadRequest, forgot.StatusCode);
        Assert.Contains("email", (await forgot.Content.ReadFromJsonAsync<ErrorResponse>())!.Errors!.Keys);
        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
        Assert.Equal(["password", "token"], (await reset.Content.ReadFromJsonAsync<ErrorResponse>())!.Errors!.Keys.Order());
    }
}
