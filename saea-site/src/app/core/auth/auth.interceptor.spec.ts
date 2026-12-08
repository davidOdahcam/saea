import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { StorageKeys } from '@/app/core/layout/storage-keys';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
    let http: HttpClient;
    let controller: HttpTestingController;
    let auth: AuthService;
    let messages: MessageService;

    beforeEach(() => {
        sessionStorage.setItem(
            StorageKeys.session,
            JSON.stringify({
                token: 'token-abc',
                expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(),
                user: { id: '1', fullName: 'Ana', email: 'ana@saea.ufrrj.br', role: 'Member' }
            })
        );
        TestBed.configureTestingModule({
            providers: [MessageService, provideRouter([]), provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()]
        });
        http = TestBed.inject(HttpClient);
        controller = TestBed.inject(HttpTestingController);
        auth = TestBed.inject(AuthService);
        messages = TestBed.inject(MessageService);
        vi.spyOn(messages, 'add');
        vi.spyOn(auth, 'logout').mockImplementation(() => undefined);
    });

    afterEach(() => {
        controller.verify();
        sessionStorage.clear();
    });

    it('envia o token nas chamadas à API', () => {
        http.get('/api/reservations/mine').subscribe();

        expect(controller.expectOne('/api/reservations/mine').request.headers.get('Authorization')).toBe('Bearer token-abc');
    });

    it('não envia o token para outros endereços (ex.: plantas SVG)', () => {
        http.get('/floors/bcp01.svg', { responseType: 'text' }).subscribe();

        expect(controller.expectOne('/floors/bcp01.svg').request.headers.has('Authorization')).toBe(false);
    });

    it('encerra a sessão quando a API recusa o token', () => {
        http.get('/api/reservations/mine').subscribe({ error: () => undefined });
        controller.expectOne('/api/reservations/mine').flush(null, { status: 401, statusText: 'Unauthorized' });

        expect(auth.logout).toHaveBeenCalled();
        expect(messages.add).toHaveBeenCalledWith(expect.objectContaining({ summary: 'Sessão encerrada' }));
    });

    it('não encerra a sessão por 401 nas rotas de autenticação', () => {
        http.post('/api/auth/login', {}).subscribe({ error: () => undefined });
        controller.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

        expect(auth.logout).not.toHaveBeenCalled();
    });
});
