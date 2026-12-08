import { expect, Page, test } from '@playwright/test';
import { ADMIN, chooseFloor, expectAccessible, MANAGER, MEMBER, signIn } from './support';

test.use({ viewport: { width: 360, height: 800 }, isMobile: true, hasTouch: true });

async function expectFitsScreen(page: Page): Promise<void> {
    const layout = await page.evaluate(() => {
        const width = document.documentElement.clientWidth;
        const cut = [...document.querySelectorAll('button')]
            .filter((button) => !button.closest('.layout-sidebar'))
            .filter((button) => {
                const box = button.getBoundingClientRect();
                return box.width > 0 && box.height > 0 && (box.left < 0 || box.right > width);
            })
            .map((button) => button.getAttribute('aria-label') ?? button.textContent?.trim() ?? '');
        return { scrollWidth: document.documentElement.scrollWidth, width, cut };
    });
    expect(layout.scrollWidth, 'largura da página').toBeLessThanOrEqual(layout.width);
    expect(layout.cut, 'botões fora da tela').toEqual([]);
}

async function openPage(page: Page, path: string, title: string): Promise<void> {
    await page.goto(path);
    await expect(page.getByRole('heading', { level: 1, name: title })).toBeVisible();
    await page.waitForLoadState('networkidle');
}

test('membro escolhe um recurso no celular e revisa a reserva pela barra fixa', async ({ page }) => {
    await signIn(page, MEMBER);
    await openPage(page, '/member/reserve', 'Nova reserva');
    await chooseFloor(page);
    const free = page.locator('.resource-list__item:not([aria-disabled="true"])').first();
    await expect(free).toBeVisible();
    await expectFitsScreen(page);
    await expectAccessible(page);

    await free.tap();
    const bar = page.getByRole('region', { name: 'Recurso escolhido' });
    await expect(bar).toBeInViewport();
    await expectFitsScreen(page);
    await bar.getByRole('button', { name: 'Revisar e reservar' }).tap();
    const dialog = page.getByRole('dialog', { name: 'Confirmar reserva' });
    await expect(dialog).toBeVisible();
    await expectFitsScreen(page);
    await expectAccessible(page);
    await dialog.getByRole('button', { name: 'Voltar' }).tap();

    await openPage(page, '/member/reservations', 'Minhas reservas');
    await expectFitsScreen(page);
    await expectAccessible(page);

    await page.getByRole('button', { name: 'Menu principal' }).tap();
    await expect(page.locator('.layout-sidebar').getByRole('link', { name: 'Nova reserva' })).toBeInViewport();
});

test('gestor usa a fila, as aprovadas, os bloqueios e os QR Codes no celular', async ({ page }) => {
    await signIn(page, MANAGER);
    for (const [path, title] of [
        ['/manager/approvals', 'Pedidos pendentes'],
        ['/manager/reservations', 'Reservas aprovadas'],
        ['/manager/blocks', 'Bloqueios'],
        ['/manager/blocks/new', 'Novo bloqueio'],
        ['/manager/qr-codes', 'QR Codes de check-in']
    ]) {
        await openPage(page, path, title);
        await expectFitsScreen(page);
        await expectAccessible(page);
    }
});

test('administrador gerencia os usuários no celular', async ({ page }) => {
    await signIn(page, ADMIN);
    await openPage(page, '/manager/users', 'Usuários');
    await expect(page.getByRole('button', { name: 'Editar Administrador' })).toBeVisible();
    await expectFitsScreen(page);
    await expectAccessible(page);
});
