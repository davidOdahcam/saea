import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { MessageService } from 'primeng/api';
import { UserRole } from '@/app/core/auth/models/auth.model';
import { StorageKeys } from '@/app/core/layout/storage-keys';
import { routes } from './app.routes';

function signIn(role: UserRole): void {
    sessionStorage.setItem(StorageKeys.session, JSON.stringify({ token: 't', expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(), user: { id: '1', fullName: 'Ana Lima', email: 'ana@saea.ufrrj.br', role } }));
}

async function open(url: string): Promise<{ url: string; text: string }> {
    TestBed.configureTestingModule({ providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting(), MessageService] });
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    return { url: TestBed.inject(Router).url, text: (harness.routeNativeElement as HTMLElement).textContent ?? '' };
}

describe('rotas do site', () => {
    beforeEach(() => sessionStorage.clear());

    it('leva o visitante ao login, guardando a página pedida', async () => {
        expect((await open('/member/reserve')).url).toBe('/auth/login?returnUrl=%2Fmember%2Freserve');
    });

    it('leva ao login quem lê o QR Code sem sessão, guardando o check-in pedido', async () => {
        expect((await open('/member/checkin/0f3c2b9a8d7e4f61a5b4c3d2e1f00a1b')).url).toBe('/auth/login?returnUrl=%2Fmember%2Fcheckin%2F0f3c2b9a8d7e4f61a5b4c3d2e1f00a1b');
    });

    it('leva o QR Code antigo (/student) ao check-in da área do membro, passando pelo login', async () => {
        expect((await open('/student/checkin/0f3c2b9a8d7e4f61a5b4c3d2e1f00a1b')).url).toBe('/auth/login?returnUrl=%2Fmember%2Fcheckin%2F0f3c2b9a8d7e4f61a5b4c3d2e1f00a1b');
    });

    it('leva os endereços antigos de /student para a área do membro', async () => {
        signIn('Member');

        expect((await open('/student/reservations')).url).toBe('/member/reservations');
    });

    it('leva o membro da raiz para a tela de reserva', async () => {
        signIn('Member');

        expect((await open('/')).url).toBe('/member/reserve');
    });

    it('leva o gestor da raiz para os pedidos pendentes', async () => {
        signIn('Manager');

        expect((await open('/')).url).toBe('/manager/approvals');
    });

    it('nega ao membro as telas de gestão', async () => {
        signIn('Member');

        expect((await open('/manager/blocks')).url).toBe('/auth/access');
    });

    it('abre para o gestor os QR Codes de check-in', async () => {
        signIn('Manager');

        expect((await open('/manager/qr-codes')).url).toBe('/manager/qr-codes');
    });

    it('nega ao gestor a gestão de usuários, que é só do administrador', async () => {
        signIn('Manager');

        expect((await open('/manager/users')).url).toBe('/auth/access');
    });

    it('abre a gestão de usuários para o administrador', async () => {
        signIn('Admin');

        const page = await open('/manager/users');

        expect(page.url).toBe('/manager/users');
        expect(page.text).toContain('Usuários');
    });

    it('nega ao gestor a área do membro', async () => {
        signIn('Manager');

        expect((await open('/member/reservations')).url).toBe('/auth/access');
    });

    it('abre a página de acessibilidade para o visitante e para quem entrou', async () => {
        expect((await open('/accessibility')).text).toContain('Atalhos de teclado');

        TestBed.resetTestingModule();
        signIn('Member');
        expect((await open('/accessibility')).url).toBe('/accessibility');
    });

    it('mostra a página de não encontrado para endereços desconhecidos', async () => {
        const page = await open('/nao-existe');

        expect(page.url).toBe('/nao-existe');
        expect(page.text).toContain('Página não encontrada');
    });
});
