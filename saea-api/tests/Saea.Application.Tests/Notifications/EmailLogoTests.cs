using System.Buffers.Binary;
using Saea.Application.Notifications.Email;

namespace Saea.Application.Tests.Notifications;

public class EmailLogoTests
{
    [Fact]
    public void Assinatura_embutida_e_um_png_com_o_dobro_do_tamanho_exibido()
    {
        var png = EmailLogo.ReadPng();

        Assert.Equal([0x89, (byte)'P', (byte)'N', (byte)'G'], png[..4]);
        var (width, height) = (BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));
        Assert.Equal((EmailLogo.Width * 2, EmailLogo.Height * 2), (width, height));
    }

    [Fact]
    public void Cada_leitura_devolve_uma_copia()
    {
        var first = EmailLogo.ReadPng();
        first[0] = 0;

        Assert.Equal(0x89, EmailLogo.ReadPng()[0]);
    }
}
