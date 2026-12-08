import AxeBuilder from '@axe-core/playwright';
import { expect, Page } from '@playwright/test';

/** Usuários criados pela carga inicial (apenas para desenvolvimento). */
export const MEMBER = { email: 'aluno@saea.ufrrj.br', password: 'Aluno@123' };
export const MANAGER = { email: 'gestor@saea.ufrrj.br', password: 'Gestor@123' };
export const ADMIN = { email: 'admin@saea.ufrrj.br', password: 'Admin@123' };

export const MAIL_URL = process.env['E2E_MAIL_URL'] ?? 'http://localhost:8025';

export async function signIn(page: Page, user: { email: string; password: string }): Promise<void> {
    await page.goto('/auth/login');
    await page.locator('#email').fill(user.email);
    await page.locator('#password').fill(user.password);
    await page.getByRole('button', { name: 'Entrar' }).click();
    await expect(page).not.toHaveURL(/\/auth\/login/);
}

/**
 * O edifício é escolhido mesmo quando já vem preenchido, porque o banco de desenvolvimento pode ter
 * outros edifícios além do da carga inicial.
 */
export async function chooseFloor(page: Page, floor = 'Pavimento 2'): Promise<void> {
    await page.locator('#reserve-building').click();
    await page.getByRole('option', { name: 'Biblioteca Central' }).click();
    await page.locator('#reserve-floor').click();
    await page.getByRole('option', { name: floor }).click();
}

/**
 * O widget do VLibras fica de fora: é do governo federal, carregado do portal dele, e o SAEA não o
 * controla. Antes, espera as listas suspensas terminarem de fechar, para o axe não medir o contraste
 * das opções no meio da animação de saída.
 */
export async function expectAccessible(page: Page): Promise<void> {
    await expect(page.locator('.p-select-overlay')).toHaveCount(0);
    const { violations } = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).exclude('#vlibras-access-wrapper').exclude('#vlibras-app-root').analyze();
    const serious = violations.filter((violation) => violation.impact === 'serious' || violation.impact === 'critical');
    expect(serious.flatMap((violation) => violation.nodes.map((node) => `${violation.id} em ${node.target.join(' ')}: ${node.failureSummary}`))).toEqual([]);
}
