import { Browser, expect, Page, test } from '@playwright/test';
import { chooseFloor, expectAccessible, MAIL_URL, MANAGER } from './support';

async function newPage(browser: Browser): Promise<Page> {
    return (await browser.newContext()).newPage();
}

async function sessionToken(page: Page): Promise<string> {
    return page.evaluate(() => (JSON.parse(sessionStorage.getItem('saea:session')!) as { token: string }).token);
}

interface CheckInCode {
    externalId: string;
    code: string;
}

test('membro se cadastra e solicita uma reserva, e o gestor a aprova', async ({ browser }) => {
    test.setTimeout(90_000);
    const id = Date.now();
    const name = `Pessoa E2E ${id}`;
    const email = `e2e.${id}@saea.ufrrj.br`;
    const password = 'Senha@123';

    const member = await newPage(browser);
    await member.goto('/auth/register');
    await expectAccessible(member);
    await member.locator('#fullName').fill(name);
    await member.locator('#email').fill(email);
    await member.locator('#password').fill(password);
    await member.locator('#confirmPassword').fill(password);
    await member.getByRole('button', { name: 'Criar conta' }).click();
    await expect(member).toHaveURL(/\/member\/reserve$/);

    await chooseFloor(member);
    const free = member.locator('.resource-list__item:not([aria-disabled="true"])').first();
    await expect(free).toBeVisible();
    await expectAccessible(member);
    const code = (await free.locator('.resource-list__code').innerText()).trim();
    await free.click();
    await member.getByRole('button', { name: 'Revisar e reservar' }).click();
    await member.locator('#reserve-notes').fill('Teste ponta a ponta');
    await member.getByRole('button', { name: 'Confirmar reserva' }).click();
    await expect(member.locator('.p-toast-message')).toContainText('Reserva solicitada');

    await member.goto('/member/reservations');
    const card = member.locator('.reservation-card', { hasText: code });
    await expect(card).toContainText('Pendente');
    await expectAccessible(member);

    const manager = await newPage(browser);
    await manager.goto('/auth/login');
    await manager.locator('#email').fill(MANAGER.email);
    await manager.locator('#password').fill(MANAGER.password);
    await manager.getByRole('button', { name: 'Entrar' }).click();
    await expect(manager).toHaveURL(/\/manager\/approvals$/);
    const approve = manager.getByRole('button', { name: `Aprovar o pedido de ${name}`, exact: false });
    await expect(approve).toBeVisible();
    await expectAccessible(manager);
    await approve.click();
    await expect(manager.locator('.p-toast-message')).toContainText('Pedido aprovado');
    await expect(approve).toHaveCount(0);

    const subjects = async (): Promise<string[]> => {
        const response = await manager.request.get(`${MAIL_URL}/api/v1/search`, { params: { query: `to:"${email}"` } });
        const { messages } = (await response.json()) as { messages: { Subject: string }[] };
        return messages.map((message) => message.Subject);
    };
    await expect.poll(subjects, { timeout: 30_000 }).toContainEqual(expect.stringMatching(/^Reserva aprovada: /));

    await member.reload();
    await expect(card).toContainText('Aprovada');
    await expect(card).toContainText('QR Code do espaço');

    await manager.goto('/manager/qr-codes');
    await manager.locator('#qr-floor').click();
    await manager.getByRole('option', { name: 'Pavimento 2' }).click();
    await expect(manager.locator('.qr-card', { hasText: code }).locator('img')).toBeVisible();
    await expectAccessible(manager);

    const token = await sessionToken(manager);
    const headers = { Authorization: `Bearer ${token}` };
    const [building] = (await (await manager.request.get('/api/buildings', { headers })).json()) as { id: string }[];
    const floors = (await (await manager.request.get(`/api/buildings/${building.id}/floors`, { headers })).json()) as { id: string; code: string }[];
    const floor = floors.find((f) => f.code === 'BCP02')!;
    const codes = (await (await manager.request.get(`/api/manager/buildings/${building.id}/floors/${floor.id}/check-in-codes`, { headers })).json()) as CheckInCode[];
    const qrCode = codes.find((c) => c.externalId.endsWith(code))!;

    await member.goto(`/member/checkin/${qrCode.code}`);
    await expect(member.locator('.check-in__title')).toHaveText(/Ainda é cedo para o check-in|Check-in confirmado/);
    await expectAccessible(member);
});
