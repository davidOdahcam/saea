namespace Saea.Application.Common.Settings;

/// <summary>
/// Com o envio desligado, nenhum aviso é registrado, e nada se acumula para sair quando ele for
/// ligado. A senha vem de user-secrets ou da variável Email__Password, nunca do repositório.
/// </summary>
public sealed class EmailSettings
{
    public const string SectionName = "Email";

    public bool Enabled { get; set; }
    public string SiteUrl { get; set; } = "http://localhost:8080";
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public EmailSecurity Security { get; set; } = EmailSecurity.Auto;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromAddress { get; set; } = "nao-responda@saea.ufrrj.br";
    public string FromName { get; set; } = "SAEA";

    /// <summary>0 desliga o lembrete.</summary>
    public int ReminderMinutesBefore { get; set; } = 60;

    public int DispatchIntervalSeconds { get; set; } = 15;
    public int MaxAttempts { get; set; } = 5;
}

public enum EmailSecurity
{
    /// <summary>Decide pela porta: TLS desde a conexão na 465; nas demais, STARTTLS se o servidor oferecer.</summary>
    Auto,

    None,
    StartTls,
    SslOnConnect
}
