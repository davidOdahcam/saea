import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '@/app/core/http/api-error';
import { ReservationService } from './reservation.service';

describe('ReservationService', () => {
    let service: ReservationService;
    let http: HttpTestingController;

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        service = TestBed.inject(ReservationService);
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => http.verify());

    it('consulta a disponibilidade do andar com o início em UTC, sem aviso global de erro', () => {
        service.availability('p1', 'f1', new Date('2026-11-03T13:00:00Z'), 60).subscribe();

        const request = http.expectOne('/api/buildings/p1/floors/f1/availability');
        expect(request.request.method).toBe('POST');
        expect(request.request.body).toEqual({ start: '2026-11-03T13:00:00.000Z', durationMinutes: 60 });
        expect(request.request.context.get(SKIP_ERROR_TOAST)).toBe(true);
        request.flush({ floorId: 'f1', start: '', end: '', resources: [] });
    });

    it('solicita a reserva, deixando a recusa para o diálogo de confirmação', () => {
        const body = { resourceType: 'Desk' as const, resourceId: 'd1', start: '2026-11-03T13:00:00.000Z', durationMinutes: 60, notes: null };

        service.create(body).subscribe();

        const request = http.expectOne('/api/reservations');
        expect(request.request.method).toBe('POST');
        expect(request.request.body).toEqual(body);
        expect(request.request.context.get(SKIP_ERROR_TOAST)).toBe(true);
        request.flush({});
    });

    it('lista as reservas do usuário', () => {
        service.mine().subscribe();

        http.expectOne('/api/reservations/mine').flush([]);
    });

    it('cancela a reserva', () => {
        service.cancel('r1').subscribe();

        const request = http.expectOne('/api/reservations/r1/cancel');
        expect(request.request.method).toBe('POST');
        request.flush({});
    });
});
