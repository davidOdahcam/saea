import { registerLocaleData } from '@angular/common';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Observable, of, throwError } from 'rxjs';
import { AttendanceStanding } from '@/app/features/reservations/models/reservation.model';
import { ReservationService } from '@/app/features/reservations/services/reservation.service';
import { standing } from '@/app/features/reservations/testing/reservation-fixtures';
import { AttendanceNotice } from './attendance-notice';

registerLocaleData(localePt, 'pt-BR');

async function render(response: Observable<AttendanceStanding>) {
    TestBed.configureTestingModule({
        imports: [AttendanceNotice],
        providers: [
            { provide: ReservationService, useValue: { standing: () => response } },
            { provide: LOCALE_ID, useValue: 'pt-BR' }
        ]
    });
    const fixture = TestBed.createComponent(AttendanceNotice);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    return { element, text: element.textContent!.replace(/\s+/g, ' ').trim() };
}

describe('AttendanceNotice', () => {
    it('não aparece para quem não tem não comparecimentos recentes', async () => {
        const { text } = await render(of(standing()));

        expect(text).toBe('');
    });

    it('avisa quantos não comparecimentos o membro tem e o que acontece ao atingir o limite', async () => {
        const { text } = await render(of(standing({ recentNoShows: 1 })));

        expect(text).toBe('Você tem 1 não comparecimento nos últimos 30 dias. Com 3, as novas reservas ficam suspensas por 7 dias. Ao chegar, faça o check-in pelo QR Code do espaço.');
    });

    it('mostra até quando as novas reservas estão suspensas, no horário de Brasília', async () => {
        const { element, text } = await render(of(standing({ recentNoShows: 3, suspendedUntil: '2026-11-09T13:15:00Z' })));

        expect(text).toBe('Suas novas reservas estão suspensas até 09/11 às 10:15, por 3 não comparecimentos nos últimos 30 dias. As reservas que você já tem continuam valendo.');
        expect(element.querySelector('.p-message-error')).not.toBeNull();
    });

    it('explica, depois da suspensão, que um novo não comparecimento suspende outra vez', async () => {
        const { text } = await render(of(standing({ recentNoShows: 3 })));

        expect(text).toBe('Você tem 3 não comparecimentos nos últimos 30 dias. Enquanto houver 3 ou mais nesse período, cada novo não comparecimento suspende as novas reservas por 7 dias.');
    });

    it('não aparece se a consulta falhar', async () => {
        const { text } = await render(throwError(() => new Error('offline')));

        expect(text).toBe('');
    });
});
