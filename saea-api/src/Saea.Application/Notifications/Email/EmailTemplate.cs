using System.Text;

namespace Saea.Application.Notifications.Email;

/// <summary>
/// O HTML segue as práticas de e-mail (tabelas, estilos no próprio elemento, largura de até 600 px
/// e nada de script) para sair igual no Gmail, no Outlook e no celular.
/// </summary>
internal static class EmailTemplate
{
    public const string Footer = "Esta é uma mensagem automática do SAEA, o Sistema de Alocação de Espaço Acadêmico; não é preciso respondê-la.";

    private const string University = "Universidade Federal Rural do Rio de Janeiro";

    private const string Primary = "#14387f";
    private const string PrimarySoft = "#f3f5f9";
    private const string PrimaryLine = "#c7cfe0";

    private const string Heading = "#0f172a";
    private const string Text = "#334155";
    private const string Secondary = "#475569";
    private const string Muted = "#64748b";
    private const string Line = "#e2e8f0";
    private const string Panel = "#f8fafc";

    private const string Success = "#15803d";
    private const string SuccessSoft = "#f0fdf4";
    private const string Danger = "#b91c1c";
    private const string DangerSoft = "#fef2f2";

    private const string Font = "'Lato', 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif";

    public static string RenderText(EmailContent content)
    {
        List<string> paragraphs = [content.Greeting, .. content.Intro];
        if (content.Notice is { } notice)
        {
            var line = $"{notice.Label}: {notice.Text}";
            if (content.Intro.Count > 0)
                paragraphs[^1] += "\n" + line;
            else
                paragraphs.Add(line);
        }
        if (content.Details.Count > 0)
            paragraphs.Add(string.Join('\n', content.Details.Select(d => $"{d.Label}: {d.Value}")));
        paragraphs.AddRange(content.Notes);
        if (content.Action is { } action)
            paragraphs.Add($"{action.TextLead} {action.Url}");
        paragraphs.AddRange(content.Outro);
        paragraphs.Add(Footer);
        return string.Join("\n\n", paragraphs);
    }

    /// <summary>Todo texto do conteúdo é escapado.</summary>
    public static string RenderHtml(EmailContent content)
    {
        var (accent, soft) = content.Tone switch
        {
            EmailTone.Success => (Success, SuccessSoft),
            EmailTone.Danger => (Danger, DangerSoft),
            _ => (Primary, PrimarySoft)
        };

        var main = new StringBuilder();
        main.Append(Paragraph(content.Greeting));
        foreach (var paragraph in content.Intro)
            main.Append(Paragraph(paragraph));
        if (content.Notice is { } notice)
            main.Append(Notice(notice, accent, soft));
        if (content.Details.Count > 0)
            main.Append(Details(content.Details, accent));
        foreach (var note in content.Notes)
            main.Append(Paragraph(note));
        if (content.Action is { } action)
            main.Append(Button(action));
        if (content.Outro.Count > 0)
            main.Append(Outro(content.Outro));

        var previewFiller = string.Concat(Enumerable.Repeat("&#847;&zwnj;&nbsp;", 60));

        return $$"""
            <!DOCTYPE html>
            <html lang="pt-BR" xmlns="http://www.w3.org/1999/xhtml" xmlns:o="urn:schemas-microsoft-com:office:office">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta http-equiv="X-UA-Compatible" content="IE=edge">
            <meta name="x-apple-disable-message-reformatting">
            <meta name="format-detection" content="telephone=no, date=no, address=no, email=no">
            <meta name="color-scheme" content="light">
            <meta name="supported-color-schemes" content="light">
            <title>{{Encode(content.Subject)}}</title>
            <!--[if !mso]><!--><link href="https://fonts.googleapis.com/css2?family=Lato:wght@400;700&amp;display=swap" rel="stylesheet"><!--<![endif]-->
            <!--[if mso]><noscript><xml><o:OfficeDocumentSettings><o:PixelsPerInch>96</o:PixelsPerInch></o:OfficeDocumentSettings></xml></noscript><![endif]-->
            <!--[if mso]><style>body, table, td, p, a, h1 { font-family: Arial, sans-serif !important; }</style><![endif]-->
            <style>
            :root { color-scheme: light; supported-color-schemes: light; }
            body { margin: 0; padding: 0; width: 100% !important; -webkit-text-size-adjust: 100%; -ms-text-size-adjust: 100%; }
            table, td { mso-table-lspace: 0pt; mso-table-rspace: 0pt; }
            img { border: 0; outline: none; text-decoration: none; -ms-interpolation-mode: bicubic; }
            a { color: {{Primary}}; }
            @media only screen and (max-width: 620px) {
            .saea-outer { padding: 16px 12px !important; }
            .saea-head { padding: 12px 20px 10px 12px !important; }
            .saea-main { padding: 24px 20px 12px !important; }
            .saea-title { font-size: 22px !important; line-height: 28px !important; }
            .saea-label, .saea-value { display: block !important; width: auto !important; }
            .saea-label { padding: 8px 0 0 !important; }
            .saea-value { padding: 0 0 4px !important; }
            }
            </style>
            </head>
            <body style="margin:0;padding:0;background-color:{{PrimarySoft}};">
            <div style="display:none;font-size:1px;line-height:1px;max-height:0;max-width:0;opacity:0;overflow:hidden;mso-hide:all;">{{Encode(content.Preheader)}}{{previewFiller}}</div>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:{{PrimarySoft}};">
            <tr><td class="saea-outer" align="center" style="padding:32px 16px;">
            <!--[if mso]><table role="presentation" width="600" cellpadding="0" cellspacing="0" border="0" align="center"><tr><td><![endif]-->
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="max-width:600px;margin:0 auto;">
            <tr><td style="background-color:#ffffff;border:1px solid {{Line}};border-radius:12px;overflow:hidden;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">
            <tr><td height="4" style="height:4px;font-size:4px;line-height:4px;background-color:{{Primary}};border-radius:11px 11px 0 0;">&nbsp;</td></tr>
            <tr><td class="saea-head" style="padding:18px 40px 16px 32px;border-bottom:1px solid {{Line}};">
            <table role="presentation" cellpadding="0" cellspacing="0" border="0"><tr>
            <td valign="middle"><img src="cid:{{EmailLogo.ContentId}}" width="{{EmailLogo.Width}}" height="{{EmailLogo.Height}}" alt="UFRRJ" style="display:block;width:{{EmailLogo.Width}}px;height:{{EmailLogo.Height}}px;border:0;font-family:{{Font}};font-size:18px;font-weight:700;color:{{Primary}};"></td>
            <td valign="middle" style="padding:0 16px 0 8px;"><table role="presentation" cellpadding="0" cellspacing="0" border="0"><tr><td width="1" height="28" style="width:1px;height:28px;font-size:0;line-height:0;background-color:{{PrimaryLine}};">&nbsp;</td></tr></table></td>
            <td valign="middle" style="font-family:{{Font}};font-size:20px;line-height:24px;font-weight:700;letter-spacing:0.04em;color:{{Primary}};">SAEA</td>
            </tr></table>
            </td></tr>
            <tr><td class="saea-main" style="padding:32px 40px 24px;font-family:{{Font}};">
            <h1 class="saea-title" style="margin:0 0 20px;font-family:{{Font}};font-size:24px;line-height:32px;font-weight:700;color:{{Heading}};">{{Encode(content.Title)}}</h1>
            {{main}}
            </td></tr>
            </table>
            </td></tr>
            <tr><td align="center" style="padding:24px 24px 0;font-family:{{Font}};font-size:13px;line-height:20px;color:{{Muted}};">
            <p style="margin:0 0 6px;font-family:{{Font}};font-size:13px;line-height:20px;color:{{Muted}};">{{Encode(Footer)}}</p>
            <p style="margin:0;font-family:{{Font}};font-size:13px;line-height:20px;font-weight:700;color:{{Secondary}};">{{University}}</p>
            </td></tr>
            </table>
            <!--[if mso]></td></tr></table><![endif]-->
            </td></tr>
            </table>
            </body>
            </html>
            """;
    }

    private static string Paragraph(string text)
        => $"""<p style="margin:0 0 16px;font-family:{Font};font-size:16px;line-height:24px;color:{Text};">{Encode(text)}</p>""" + "\n";

    private static string Outro(IReadOnlyList<string> paragraphs)
    {
        var text = string.Concat(paragraphs.Select(p =>
            $"""<p style="margin:0 0 8px;font-family:{Font};font-size:14px;line-height:22px;color:{Secondary};">{Encode(p)}</p>"""));
        return $$"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:16px 0 0;">
            <tr><td style="padding:16px 0 0;border-top:1px solid {{Line}};">{{text}}</td></tr>
            </table>

            """;
    }

    private static string Notice(EmailNotice notice, string accent, string soft) => $$"""
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:0 0 24px;border-collapse:separate;">
        <tr><td style="padding:12px 16px;background-color:{{soft}};border-left:4px solid {{accent}};border-radius:0 8px 8px 0;font-family:{{Font}};">
        <p style="margin:0 0 4px;font-family:{{Font}};font-size:12px;line-height:16px;font-weight:700;letter-spacing:0.06em;text-transform:uppercase;color:{{accent}};">{{Encode(notice.Label)}}</p>
        <p style="margin:0;font-family:{{Font}};font-size:16px;line-height:24px;color:{{Heading}};">{{Encode(notice.Text)}}</p>
        </td></tr>
        </table>

        """;

    /// <summary>No celular, o rótulo passa para cima do valor.</summary>
    private static string Details(IReadOnlyList<EmailDetail> details, string accent)
    {
        var rows = new StringBuilder();
        foreach (var detail in details)
            rows.Append($$"""
                <tr>
                <td class="saea-label" width="104" valign="top" style="width:104px;padding:6px 16px 6px 0;font-family:{{Font}};font-size:12px;line-height:22px;font-weight:700;letter-spacing:0.06em;text-transform:uppercase;color:{{Muted}};">{{Encode(detail.Label)}}</td>
                <td class="saea-value" valign="top" style="padding:6px 0;font-family:{{Font}};font-size:16px;line-height:22px;color:{{Heading}};">{{Encode(detail.Value)}}</td>
                </tr>

                """);

        return $$"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:8px 0 24px;border-collapse:separate;background-color:{{Panel}};border:1px solid {{Line}};border-left:4px solid {{accent}};border-radius:8px;">
            <tr><td style="padding:12px 20px;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">
            {{rows}}</table>
            </td></tr>
            </table>

            """;
    }

    /// <summary>
    /// Botão no azul Rural que funciona também no Outlook (o preenchimento vai na célula, por
    /// mso-padding-alt), com o endereço por extenso logo abaixo, para quando o botão não abrir.
    /// </summary>
    private static string Button(EmailAction action)
    {
        var url = Encode(action.Url);
        return $$"""
            <table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:8px 0 16px;border-collapse:separate;">
            <tr><td align="center" bgcolor="{{Primary}}" style="border-radius:8px;background-color:{{Primary}};mso-padding-alt:12px 28px;">
            <a href="{{url}}" target="_blank" style="display:inline-block;padding:12px 28px;font-family:{{Font}};font-size:16px;line-height:20px;font-weight:700;color:#ffffff;text-decoration:none;border-radius:8px;">{{Encode(action.Label)}}</a>
            </td></tr>
            </table>
            <p style="margin:0 0 8px;font-family:{{Font}};font-size:13px;line-height:20px;color:{{Muted}};">Se o botão não funcionar, copie este endereço no navegador:<br><a href="{{url}}" target="_blank" style="color:{{Primary}};word-break:break-all;">{{url}}</a></p>

            """;
    }

    /// <summary>Mantém os acentos, em vez de trocá-los por entidades, e transforma as quebras de linha em &lt;br&gt;.</summary>
    private static string Encode(string text)
        => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;")
            .ReplaceLineEndings("<br>");
}
