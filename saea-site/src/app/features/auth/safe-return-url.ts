/**
 * Aceita apenas caminhos internos do site como destino após o login, evitando
 * redirecionar o usuário para outro domínio (ex.: "//site-malicioso.com").
 */
export function safeReturnUrl(value: string | null | undefined): string | null {
    if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) return null;
    return value.startsWith('/auth') ? null : value;
}
