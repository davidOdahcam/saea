import { defineConfig, devices } from '@playwright/test';

/** Roda contra um ambiente já no ar (por padrão, o do docker compose), com os usuários da carga inicial. */
export default defineConfig({
    testDir: './e2e',
    outputDir: './e2e-results',
    timeout: 60_000,
    expect: { timeout: 15_000 },
    workers: 1,
    reporter: 'list',
    use: {
        ...devices['Desktop Chrome'],
        baseURL: process.env['E2E_BASE_URL'] ?? 'http://localhost:8080',
        channel: process.env['E2E_CHANNEL'],
        locale: 'pt-BR',
        timezoneId: 'America/Sao_Paulo',
        trace: 'retain-on-failure',
        screenshot: 'only-on-failure'
    }
});
