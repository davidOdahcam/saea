import { expect, test } from '@playwright/test';
import { chooseFloor, expectAccessible, MEMBER, signIn } from './support';

test('visitante abre a página de acessibilidade pelo login e volta ao sistema', async ({ page }) => {
    await page.goto('/auth/login');
    await page.getByRole('link', { name: 'Acessibilidade' }).click();

    await expect(page).toHaveURL(/\/accessibility$/);
    await expect(page).toHaveTitle('Acessibilidade · SAEA');
    await expect(page.getByRole('heading', { level: 1, name: 'Acessibilidade' })).toBeVisible();
    await expectAccessible(page);

    await page.getByRole('link', { name: 'Voltar ao SAEA' }).click();
    await expect(page).toHaveURL(/\/auth\/login$/);
});

test('membro chega ao menu e ao rodapé pelos atalhos e escolhe um recurso só com o teclado', async ({ page }) => {
    await signIn(page, MEMBER);
    await page.goto('/member/reserve');
    await expect(page.getByRole('heading', { level: 1, name: 'Nova reserva' })).toBeVisible();

    await page.keyboard.press('Tab');
    await expect(page.getByRole('link', { name: 'Ir para o conteúdo [1]' })).toBeFocused();
    await page.keyboard.press('Tab');
    await page.keyboard.press('Enter');
    await expect(page.getByRole('navigation', { name: 'Menu principal' }).getByRole('link', { name: 'Nova reserva' })).toBeFocused();
    await expect(page.getByRole('link', { name: 'Nova reserva' })).toHaveAttribute('aria-current', 'page');

    await chooseFloor(page);
    const free = page.locator('.resource-list__item:not([aria-disabled="true"])').first();
    await expect(free).toBeVisible();
    await free.focus();
    await page.keyboard.press('Enter');
    await expect(free).toHaveAttribute('aria-pressed', 'true');
    await expectAccessible(page);

    await page.locator('.layout-skip-link[accesskey="4"]').focus();
    await page.keyboard.press('Enter');
    await expect(page.locator('footer#rodape')).toBeFocused();
    await expect(page.locator('footer#rodape').getByRole('link', { name: 'Acessibilidade' })).toBeVisible();
});
