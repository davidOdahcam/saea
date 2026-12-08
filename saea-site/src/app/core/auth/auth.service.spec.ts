import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { SKIP_ERROR_TOAST } from '@/app/core/http/api-error';
import { StorageKeys } from '@/app/core/layout/storage-keys';
import { Session } from './models/auth.model';
import { AuthService } from './auth.service';

function session(overrides: Partial<Session> = {}): Session {
    return {
        token: 'token-abc',
        expiresAtUtc: new Date(Date.now() + 60 * 60 * 1000).toISOString(),
        user: { id: '1', fullName: 'Ana Lima', email: 'ana@saea.ufrrj.br', role: 'Member' },
        ...overrides
    };
}

describe('AuthService', () => {
    let http: HttpTestingController;

    function setup(): AuthService {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
        http = TestBed.inject(HttpTestingController);
        return TestBed.inject(AuthService);
    }

    beforeEach(() => {
        sessionStorage.clear();
        localStorage.clear();
    });
    afterEach(() => {
        http.verify();
        vi.restoreAllMocks();
        vi.useRealTimers();
    });

    it('guarda a sessão após o login, sem exibir aviso de erro global', () => {
        const auth = setup();

        auth.login({ email: 'ana@saea.ufrrj.br', password: 'Senha@123' }).subscribe();
        const request = http.expectOne('/api/auth/login');
        expect(request.request.context.get(SKIP_ERROR_TOAST)).toBe(true);
        request.flush(session());

        expect(auth.isAuthenticated()).toBe(true);
        expect(auth.role()).toBe('Member');
        expect(auth.token()).toBe('token-abc');
        expect(JSON.parse(sessionStorage.getItem(StorageKeys.session)!).token).toBe('token-abc');
        expect(localStorage.getItem(StorageKeys.session)).toBeNull();
    });

    it('apaga a sessão que versões anteriores guardavam no localStorage, sem restaurá-la', () => {
        localStorage.setItem(StorageKeys.session, JSON.stringify(session()));

        const auth = setup();

        expect(auth.isAuthenticated()).toBe(false);
        expect(localStorage.getItem(StorageKeys.session)).toBeNull();
    });

    it('restaura a sessão salva que ainda não expirou', () => {
        sessionStorage.setItem(StorageKeys.session, JSON.stringify(session()));

        const auth = setup();

        expect(auth.isAuthenticated()).toBe(true);
        expect(auth.user()?.fullName).toBe('Ana Lima');
    });

    it('descarta a sessão salva que já expirou', () => {
        sessionStorage.setItem(StorageKeys.session, JSON.stringify(session({ expiresAtUtc: new Date(Date.now() - 1000).toISOString() })));

        const auth = setup();

        expect(auth.isAuthenticated()).toBe(false);
        expect(sessionStorage.getItem(StorageKeys.session)).toBeNull();
    });

    it('encerra a sessão quando o token vence', () => {
        sessionStorage.setItem(StorageKeys.session, JSON.stringify(session()));
        const auth = setup();

        expect(auth.hasValidSession(new Date(Date.now() + 2 * 60 * 60 * 1000))).toBe(false);
        expect(auth.isAuthenticated()).toBe(false);
    });

    it('sai, limpa a sessão e volta para o login', () => {
        sessionStorage.setItem(StorageKeys.session, JSON.stringify(session()));
        const auth = setup();
        const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

        auth.logout();

        expect(auth.isAuthenticated()).toBe(false);
        expect(sessionStorage.getItem(StorageKeys.session)).toBeNull();
        expect(navigate).toHaveBeenCalledWith(['/auth/login']);
    });

    it('define a página inicial pelo papel', () => {
        sessionStorage.setItem(StorageKeys.session, JSON.stringify(session({ user: { id: '2', fullName: 'Gestora', email: 'g@saea.ufrrj.br', role: 'Manager' } })));

        expect(setup().homePath()).toBe('/manager');
    });

    it('sem sessão, a página inicial é o login', () => {
        expect(setup().homePath()).toBe('/auth/login');
    });

    it('cadastra o membro e já inicia a sessão, sem aviso de erro global', () => {
        const auth = setup();

        auth.register({ fullName: 'Ana Lima', email: 'ana@saea.ufrrj.br', password: 'Senha@123' }).subscribe();
        const request = http.expectOne('/api/auth/register');
        expect(request.request.context.get(SKIP_ERROR_TOAST)).toBe(true);
        request.flush(session());

        expect(auth.isAuthenticated()).toBe(true);
        expect(auth.homePath()).toBe('/member');
    });

    it('pede o link de recuperação de senha sem abrir sessão nem exibir aviso de erro global', () => {
        const auth = setup();

        auth.requestPasswordReset({ email: 'ana@saea.ufrrj.br' }).subscribe();
        const request = http.expectOne('/api/auth/forgot-password');
        expect(request.request.method).toBe('POST');
        expect(request.request.body).toEqual({ email: 'ana@saea.ufrrj.br' });
        expect(request.request.context.get(SKIP_ERROR_TOAST)).toBe(true);
        request.flush(null, { status: 202, statusText: 'Accepted' });

        expect(auth.isAuthenticated()).toBe(false);
    });

    it('cria a nova senha com o token do link, sem abrir sessão nem exibir aviso de erro global', () => {
        const auth = setup();

        auth.resetPassword({ token: 'abc', password: 'Nova@1234' }).subscribe();
        const request = http.expectOne('/api/auth/reset-password');
        expect(request.request.body).toEqual({ token: 'abc', password: 'Nova@1234' });
        expect(request.request.context.get(SKIP_ERROR_TOAST)).toBe(true);
        request.flush(null, { status: 204, statusText: 'No Content' });

        expect(auth.isAuthenticated()).toBe(false);
    });

    it('volta ao login sozinho quando o token vence', () => {
        vi.useFakeTimers();
        sessionStorage.setItem(StorageKeys.session, JSON.stringify(session({ expiresAtUtc: new Date(Date.now() + 60_000).toISOString() })));
        const auth = setup();
        const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

        vi.advanceTimersByTime(59_000);
        expect(auth.isAuthenticated()).toBe(true);

        vi.advanceTimersByTime(1_000);
        expect(auth.isAuthenticated()).toBe(false);
        expect(navigate).toHaveBeenCalledWith(['/auth/login']);
    });

    it('ignora a sessão salva ilegível', () => {
        sessionStorage.setItem(StorageKeys.session, '{ não é json');

        expect(setup().isAuthenticated()).toBe(false);
    });

    it('descarta a sessão salva sem os dados do usuário', () => {
        sessionStorage.setItem(StorageKeys.session, JSON.stringify({ token: 'token-abc', expiresAtUtc: session().expiresAtUtc }));

        expect(setup().isAuthenticated()).toBe(false);
        expect(sessionStorage.getItem(StorageKeys.session)).toBeNull();
    });

    it('mantém a sessão em memória quando o navegador não deixa salvá-la', () => {
        const auth = setup();
        vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
            throw new DOMException('Cota excedida', 'QuotaExceededError');
        });

        auth.login({ email: 'ana@saea.ufrrj.br', password: 'Senha@123' }).subscribe();
        http.expectOne('/api/auth/login').flush(session());

        expect(auth.isAuthenticated()).toBe(true);
    });
});
