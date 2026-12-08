import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '@/app/core/http/api-error';
import { UserService } from './user.service';

describe('UserService', () => {
    let service: UserService;
    let http: HttpTestingController;

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        service = TestBed.inject(UserService);
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => http.verify());

    it('lista com busca, filtros e página, omitindo os filtros vazios', () => {
        service.list({ q: '  ana ', role: 'Manager', active: false, page: 2, pageSize: 20 }).subscribe();
        const filtered = http.expectOne((r) => r.url === '/api/users');
        expect(filtered.request.params.toString()).toBe('page=2&pageSize=20&q=ana&role=Manager&active=false');
        filtered.flush({ items: [], total: 0, page: 2, pageSize: 20 });

        service.list({ q: ' ', role: null, active: null, page: 1, pageSize: 20 }).subscribe();
        expect(http.expectOne((r) => r.url === '/api/users').request.params.toString()).toBe('page=1&pageSize=20');
    });

    it('cria, edita e redefine a senha sem aviso global de erro', () => {
        service.create({ fullName: 'Ana Souza', email: 'ana@saea.ufrrj.br', password: 'Senha@123', role: 'Member', buildingId: null }).subscribe();
        const create = http.expectOne('/api/users');
        expect(create.request.method).toBe('POST');
        expect(create.request.body).toEqual({ fullName: 'Ana Souza', email: 'ana@saea.ufrrj.br', password: 'Senha@123', role: 'Member', buildingId: null });
        expect(create.request.context.get(SKIP_ERROR_TOAST)).toBe(true);
        create.flush({});

        service.update('u1', { fullName: 'Ana Souza', role: 'Manager', buildingId: 'p1' }).subscribe();
        const update = http.expectOne('/api/users/u1');
        expect(update.request.method).toBe('PUT');
        expect(update.request.body).toEqual({ fullName: 'Ana Souza', role: 'Manager', buildingId: 'p1' });
        update.flush({});

        service.resetPassword('u1', 'NovaSenha@2026').subscribe();
        const password = http.expectOne('/api/users/u1/password');
        expect(password.request.method).toBe('PATCH');
        expect(password.request.body).toEqual({ password: 'NovaSenha@2026' });
        expect(password.request.context.get(SKIP_ERROR_TOAST)).toBe(true);
        password.flush(null);
    });

    it('ativa e inativa', () => {
        service.activate('u1').subscribe();
        expect(http.expectOne('/api/users/u1/activate').request.method).toBe('PATCH');

        service.deactivate('u1').subscribe();
        expect(http.expectOne('/api/users/u1/deactivate').request.method).toBe('PATCH');
    });
});
