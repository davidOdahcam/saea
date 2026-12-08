using System.Globalization;
using Saea.Application.Notifications.Email;
using Saea.Domain.Users.Entities;

namespace Saea.Application.Auth;

internal static class PasswordResetEmail
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>
    /// O token vai depois do "#": o navegador não envia essa parte ao servidor, então ele não aparece
    /// nos logs de acesso do site nem da API.
    /// </summary>
    public static string Link(string siteUrl, string token) => $"{siteUrl.TrimEnd('/')}/auth/reset-password#token={token}";

    public static EmailContent Compose(string fullName, string email, string link, DateTime expiresAtUtc, TimeZoneInfo timeZone)
    {
        var minutes = (int)PasswordResetToken.Lifetime.TotalMinutes;
        var expires = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(expiresAtUtc, DateTimeKind.Utc), timeZone);
        return new EmailContent
        {
            Subject = "Recuperação de senha do SAEA",
            Title = "Recuperação de senha",
            Preheader = $"Use o link em até {minutes} minutos para criar uma nova senha.",
            Greeting = $"Olá, {fullName}.",
            Intro = ["Recebemos um pedido para criar uma nova senha para a sua conta no SAEA."],
            Details = [new("Conta", email), new("Válido até", expires.ToString("dd/MM/yyyy 'às' HH:mm", PtBr))],
            Notes = [$"O link vale por {minutes} minutos e só pode ser usado uma vez. Se você pedir outro, só o mais recente vai funcionar."],
            Action = new EmailAction("Criar nova senha", link, "Para criar a nova senha, acesse"),
            Outro = ["Se você não pediu a troca de senha, ignore este e-mail: a sua senha atual continua valendo."]
        };
    }
}
