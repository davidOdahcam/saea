import { expect, test } from '@playwright/test';
import { expectAccessible, MAIL_URL } from './support';

interface MailpitSummary {
    ID: string;
}

test('membro esquece a senha, recebe o link por e-mail e entra com a nova senha', async ({ page, request }) => {
    test.setTimeout(90_000);
    const id = Date.now();
    const email = `senha.${id}@saea.ufrrj.br`;

    const created = await request.post('/api/auth/register', { data: { fullName: `Pessoa Senha ${id}`, email, password: 'Antiga@123' } });
    expect(created.status()).toBe(201);

    await page.goto('/auth/login');
    await page.getByRole('link', { name: 'Esqueci minha senha' }).click();
    await expect(page).toHaveURL(/\/auth\/forgot-password$/);
    await expectAccessible(page);
    await page.locator('#email').fill(email);
    await page.getByRole('button', { name: 'Enviar link' }).click();
    await expect(page.getByRole('status')).toContainText(`Se houver uma conta ativa com o e-mail ${email}`);
    await expect(page.locator('p-message')).toHaveCSS('opacity', '1');
    await expectAccessible(page);

    let link = null as URL | null;
    await expect
        .poll(
            async () => {
                const search = await request.get(`${MAIL_URL}/api/v1/search`, { params: { query: `to:"${email}"` } });
                const [message] = ((await search.json()) as { messages: MailpitSummary[] }).messages;
                if (!message) return null;
                const { Subject, Text } = (await (await request.get(`${MAIL_URL}/api/v1/message/${message.ID}`)).json()) as { Subject: string; Text: string };
                const found = /https?:\/\/\S+\/auth\/reset-password#token=[\w-]+/.exec(Text);
                link = found ? new URL(found[0]) : null;
                return Subject;
            },
            { timeout: 45_000 }
        )
        .toBe('Recuperação de senha do SAEA');

    await page.goto(link!.pathname + link!.hash);
    await expectAccessible(page);
    await page.locator('#password').fill('Nova@1234');
    await page.locator('#confirmPassword').fill('Nova@1234');
    await page.getByRole('button', { name: 'Salvar nova senha' }).click();
    await expect(page).toHaveURL(/\/auth\/login$/);
    await expect(page.locator('.p-toast-message')).toContainText('Senha alterada');

    await page.locator('#email').fill(email);
    await page.locator('#password').fill('Antiga@123');
    await page.getByRole('button', { name: 'Entrar' }).click();
    await expect(page.locator('p-message')).toContainText('E-mail ou senha incorretos.');
    await page.locator('#password').fill('Nova@1234');
    await page.getByRole('button', { name: 'Entrar' }).click();
    await expect(page).toHaveURL(/\/member\/reserve$/);

    await page.goto(link!.pathname + link!.hash);
    await page.locator('#password').fill('Outra@1234');
    await page.locator('#confirmPassword').fill('Outra@1234');
    await page.getByRole('button', { name: 'Salvar nova senha' }).click();
    await expect(page.locator('p-message')).toContainText('Este link de recuperação não vale mais');
    await expect(page.getByRole('link', { name: 'Pedir um novo link' })).toBeVisible();
});
