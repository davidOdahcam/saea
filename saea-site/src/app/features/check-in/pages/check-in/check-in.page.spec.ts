import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { Observable, of, throwError } from 'rxjs';
import { Reservation } from '@/app/features/reservations/models/reservation.model';
import { ReservationService } from '@/app/features/reservations/services/reservation.service';
import { reservation } from '@/app/features/reservations/testing/reservation-fixtures';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';
import { CheckInPage } from './check-in.page';

registerLocaleData(localePt, 'pt-BR');

const CODE = '0f3c2b9a8d7e4f61a5b4c3d2e1f00a1b';

function refusal(status: number, code: string, detail: string): Observable<never> {
    return throwError(() => new HttpErrorResponse({ status, error: { status, code, detail, title: 'Erro', args: [], traceId: 't' } }));
}

async function render(...responses: Observable<Reservation>[]) {
    const checkIn = vi.fn<(code: string) => Observable<Reservation>>(() => responses.shift()!);
    TestBed.configureTestingModule({
        imports: [CheckInPage],
        providers: [
            provideRouter([]),
            { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ code: CODE }) } } },
            { provide: ReservationService, useValue: { checkIn } },
            { provide: LOCALE_ID, useValue: 'pt-BR' },
            { provide: DATE_PIPE_DEFAULT_OPTIONS, useValue: { timezone: BUSINESS_TIMEZONE_OFFSET } }
        ]
    });
    const fixture = TestBed.createComponent(CheckInPage);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const text = () => element.textContent!.replace(/\s+/g, ' ');
    return { fixture, element, text, checkIn };
}

describe('CheckInPage', () => {
    it('faz o check-in com o código do QR Code e confirma a presença', async () => {
        const { text, checkIn, element } = await render(of(reservation({ status: 'InProgress', checkedInAt: '2026-11-03T12:52:00Z' })));

        expect(checkIn).toHaveBeenCalledWith(CODE);
        expect(text()).toContain('Check-in confirmado');
        expect(text()).toContain('Mesa RDAF-00005');
        expect(text()).toContain('Acervo/Leitura · Pavimento 1 · Biblioteca Central');
        expect(text()).toContain('terça-feira, 3 de novembro, das 10:00 às 11:00');
        expect(text()).toContain('Em andamento');
        expect(text()).toContain('Presença registrada às 09:52.');
        expect(element.querySelector('a[href="/member/reservations"]')).not.toBeNull();
    });

    it('mostra o motivo da recusa com um título para cada situação conhecida', async () => {
        const { text, element } = await render(refusal(422, 'checkin.closed', 'O prazo para o check-in terminou às 10:15; a reserva conta como não comparecimento, e o horário foi liberado para outras reservas.'));

        expect(text()).toContain('Check-in encerrado');
        expect(text()).toContain('O prazo para o check-in terminou às 10:15; a reserva conta como não comparecimento, e o horário foi liberado para outras reservas.');
        expect(element.querySelector('p-button')).toBeNull();
    });

    it('trata o check-in repetido como informação, não como erro', async () => {
        const { text, element } = await render(refusal(422, 'reservation.already_checked_in', 'O check-in desta reserva já foi feito às 09:52.'));

        expect(text()).toContain('Check-in já registrado');
        expect(text()).toContain('já foi feito às 09:52');
        expect(element.querySelector('.check-in__icon--info')).not.toBeNull();
    });

    it('permite tentar de novo quando o check-in ainda não abriu', async () => {
        const { fixture, text, element, checkIn } = await render(refusal(422, 'checkin.not_open', 'O check-in desta reserva abre às 09:45, 15 minutos antes do início.'), of(reservation({ status: 'InProgress', checkedInAt: '2026-11-03T12:46:00Z' })));
        expect(text()).toContain('Ainda é cedo para o check-in');

        element.querySelector<HTMLButtonElement>('p-button button')!.click();
        await fixture.whenStable();

        expect(checkIn).toHaveBeenCalledTimes(2);
        expect(text()).toContain('Check-in confirmado');
    });

    it('explica uma falha inesperada e oferece tentar de novo', async () => {
        const { text, element } = await render(throwError(() => new HttpErrorResponse({ status: 0 })));

        expect(text()).toContain('Não foi possível fazer o check-in');
        expect(text()).toContain('Não foi possível conectar ao servidor.');
        expect(element.querySelector('p-button')).not.toBeNull();
    });
});
