namespace Saea.Application.Notifications.Email;

/// <summary>
/// Vai dentro de cada e-mail, referida no HTML por Content-ID, porque muitos clientes bloqueiam
/// imagens externas e não exibem SVG. O PNG tem o dobro de <see cref="Width"/> e <see cref="Height"/>,
/// para telas de alta densidade, e um selo branco que o mantém legível nos clientes que escurecem
/// a mensagem.
/// </summary>
public static class EmailLogo
{
    public const string ContentId = "ufrrj-logo@saea";
    public const string FileName = "ufrrj-logo.png";
    public const string MediaType = "image/png";

    public const int Width = 143;
    public const int Height = 56;

    private const string ResourceName = "Saea.Application.Notifications.Email.ufrrj-logo.png";

    private static readonly Lazy<byte[]> Png = new(Load);

    public static byte[] ReadPng() => [.. Png.Value];

    private static byte[] Load()
    {
        using var stream = typeof(EmailLogo).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"O recurso {ResourceName} não está embutido no assembly.");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }
}
