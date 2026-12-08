import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '@/app/core/http/api-error';
import { ModerationService } from './moderation.service';

describe('ModerationService', () => {
    let service: ModerationService;
    let http: HttpTestingController;

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        service = TestBed.inject(ModerationService);
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => http.verify());

    it('busca a fila de pedidos pendentes', () => {
        service.pending().subscribe();

        http.expectOne('/api/manager/reservations/pending').flush([]);
    });

    it('busca as aprovadas, com o período em UTC quando informado', () => {
        service.approved().subscribe();
        http.expectOne('/api/manager/reservations').flush([]);

        service.approved(new Date('2026-11-03T03:00:00Z'), new Date('2026-11-04T03:00:00Z')).subscribe();
        const request = http.expectOne((r) => r.url === '/api/manager/reservations');
        expect(request.request.params.get('from')).toBe('2026-11-03T03:00:00.000Z');
        expect(request.request.params.get('to')).toBe('2026-11-04T03:00:00.000Z');
        request.flush([]);
    });

    it('aprova sem aviso global de erro', () => {
        service.approve('r1').subscribe();

        const request = http.expectOne('/api/manager/reservations/r1/approve');
        expect(request.request.method).toBe('POST');
        expect(request.request.context.get(SKIP_ERROR_TOAST)).toBe(true);
        request.flush({});
    });

    it('rejeita e revoga com o motivo', () => {
        service.reject('r1', 'Mesa em manutenção').subscribe();
        const reject = http.expectOne('/api/manager/reservations/r1/reject');
        expect(reject.request.body).toEqual({ reason: 'Mesa em manutenção' });
        expect(reject.request.context.get(SKIP_ERROR_TOAST)).toBe(true);
        reject.flush({});

        service.revoke('r2', 'Evento da biblioteca').subscribe();
        const revoke = http.expectOne('/api/manager/reservations/r2/revoke');
        expect(revoke.request.body).toEqual({ reason: 'Evento da biblioteca' });
        revoke.flush({});
    });
});
