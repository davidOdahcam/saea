import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '@/app/core/http/api-error';
import { BlockService } from './block.service';

describe('BlockService', () => {
    let service: BlockService;
    let http: HttpTestingController;
    const scope = { targetType: 'Room' as const, targetId: 'r1', start: '2026-11-03T11:00:00.000Z', end: '2026-11-03T21:00:00.000Z' };

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        service = TestBed.inject(BlockService);
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => http.verify());

    it('lista os bloqueios, com ou sem os expirados', () => {
        service.list().subscribe();
        expect(http.expectOne((r) => r.url === '/api/manager/blocks').request.params.get('includeExpired')).toBe('false');

        service.list(true).subscribe();
        expect(http.expectOne((r) => r.url === '/api/manager/blocks').request.params.get('includeExpired')).toBe('true');
    });

    it('cria o bloqueio sem aviso global de erro', () => {
        service.create({ ...scope, reason: 'Inventário' }).subscribe();

        const request = http.expectOne('/api/manager/blocks');
        expect(request.request.method).toBe('POST');
        expect(request.request.body).toEqual({ ...scope, reason: 'Inventário' });
        expect(request.request.context.get(SKIP_ERROR_TOAST)).toBe(true);
        request.flush({});
    });

    it('encerra o bloqueio', () => {
        service.end('b1').subscribe();

        expect(http.expectOne('/api/manager/blocks/b1/end').request.method).toBe('POST');
    });

    it('mostra as reservas que um bloqueio atingiria e as de um bloqueio existente', () => {
        service.preview(scope).subscribe();
        const preview = http.expectOne('/api/manager/blocks/preview');
        expect(preview.request.body).toEqual(scope);
        preview.flush([]);

        service.affected('b1').subscribe();
        http.expectOne('/api/manager/blocks/b1/affected-reservations').flush([]);
    });

    it('trata as reservas afetadas', () => {
        service.resolveAffected('b1').subscribe();

        const request = http.expectOne('/api/manager/blocks/b1/affected-reservations/resolve');
        expect(request.request.method).toBe('POST');
        request.flush({ revoked: 1, rejected: 2 });
    });
});
