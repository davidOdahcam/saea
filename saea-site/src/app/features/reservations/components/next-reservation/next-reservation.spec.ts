import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Reservation } from '@/app/features/reservations/models/reservation.model';
import { MONDAY_9H, reservation } from '@/app/features/reservations/testing/reservation-fixtures';
import { describeTimeUntil } from '@/app/features/reservations/utils/reservation-display';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';
import { NextReservation } from './next-reservation';

registerLocaleData(localePt, 'pt-BR');

describe('describeTimeUntil', () => {
    it.each([
        [30_000, 'menos de 1 minuto'],
        [60_000, '1 minuto'],
        [45 * 60_000, '45 minutos'],
        [60 * 60_000, '1 hora'],
        [135 * 60_000, '2 horas e 15 minutos'],
        [25 * 60 * 60_000, '1 dia e 1 hora'],
        [3 * 24 * 60 * 60_000 + 4 * 60 * 60_000 + 59 * 60_000, '3 dias e 4 horas'],
        [2 * 24 * 60 * 60_000, '2 dias']
    ])('%i ms → "%s"', (milliseconds, text) => {
        expect(describeTimeUntil(milliseconds)).toBe(text);
    });
});

describe('NextReservation', () => {
    beforeEach(() => vi.useFakeTimers({ now: MONDAY_9H, toFake: ['Date'] }));
    afterEach(() => vi.useRealTimers());

    async function render(reservations: Reservation[]) {
        TestBed.configureTestingModule({
            imports: [NextReservation],
            providers: [
                { provide: LOCALE_ID, useValue: 'pt-BR' },
                { provide: DATE_PIPE_DEFAULT_OPTIONS, useValue: { timezone: BUSINESS_TIMEZONE_OFFSET } }
            ]
        });
        const fixture = TestBed.createComponent(NextReservation);
        fixture.componentRef.setInput('reservations', reservations);
        await fixture.whenStable();
        return (fixture.nativeElement as HTMLElement).textContent!.replace(/\s+/g, ' ');
    }

    it('destaca a próxima reserva aprovada ou pendente, com a contagem para o início', async () => {
        const text = await render([
            reservation({ id: 'later', start: '2026-11-05T13:00:00Z', end: '2026-11-05T14:00:00Z', status: 'Approved' }),
            reservation({ id: 'cancelled', start: '2026-11-02T13:00:00Z', end: '2026-11-02T14:00:00Z', status: 'Cancelled' }),
            reservation({ id: 'next', start: '2026-11-03T13:00:00Z', end: '2026-11-03T14:00:00Z', status: 'Pending' })
        ]);

        expect(text).toContain('Próxima reserva');
        expect(text).toContain('Mesa RDAF-00005');
        expect(text).toContain('terça-feira, 3 de novembro, das 10:00 às 11:00');
        expect(text).toContain('Começa em 1 dia e 1 hora');
        expect(text).toContain('Aguardando a análise do gestor.');
    });

    it('mostra quanto falta para terminar a reserva em andamento e quando foi o check-in', async () => {
        const text = await render([reservation({ start: '2026-11-02T11:30:00Z', end: '2026-11-02T12:30:00Z', status: 'InProgress', checkedInAt: '2026-11-02T11:26:00Z' })]);

        expect(text).toContain('Em andamento');
        expect(text).toContain('Termina em 30 minutos');
        expect(text).toContain('Check-in feito às 08:26.');
    });

    it('orienta o check-in da aprovada: o horário antes da janela e o destaque com ela aberta', async () => {
        const upcoming = await render([reservation({ status: 'Approved' })]);
        expect(upcoming).toContain('Ao chegar, faça o check-in pelo QR Code do espaço, das 09:45 às 10:15.');

        TestBed.resetTestingModule();
        const open = await render([reservation({ status: 'Approved', start: '2026-11-02T12:10:00Z', end: '2026-11-02T13:10:00Z', checkInOpensAt: '2026-11-02T11:55:00Z', checkInClosesAt: '2026-11-02T12:25:00Z' })]);
        expect(open).toContain('Check-in aberto: leia o QR Code do espaço até 09:25.');
    });

    it('não destaca a reserva em que o membro não compareceu', async () => {
        const text = await render([reservation({ status: 'NoShow', start: '2026-11-02T11:30:00Z', end: '2026-11-02T12:30:00Z' })]);

        expect(text.trim()).toBe('');
    });

    it('não aparece sem reservas futuras', async () => {
        const text = await render([reservation({ status: 'Expired' }), reservation({ start: '2026-11-01T13:00:00Z', end: '2026-11-01T14:00:00Z', status: 'Approved' })]);

        expect(text.trim()).toBe('');
    });
});
