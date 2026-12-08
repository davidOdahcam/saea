import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { Observable, of, throwError } from 'rxjs';
import { BuildingService } from '@/app/features/buildings/services/building.service';
import { Reservation } from '@/app/features/reservations/models/reservation.model';
import { ReservationService } from '@/app/features/reservations/services/reservation.service';
import { LIBRARY, MONDAY_9H, reservation, standing } from '@/app/features/reservations/testing/reservation-fixtures';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';
import { MyReservationsPage } from './my-reservations.page';

registerLocaleData(localePt, 'pt-BR');

beforeEach(() => vi.useFakeTimers({ now: MONDAY_9H, toFake: ['Date'] }));
afterEach(() => vi.useRealTimers());

const CABIN = reservation({
    id: 'res-2',
    resourceType: 'Room',
    resourceId: 'r35',
    resourceExternalId: 'ROOM-BCP01S035',
    resourceName: 'Cabine de estudo',
    roomName: 'Cabine de estudo',
    status: 'Approved',
    notes: 'Estudo em grupo'
});
const REJECTED = reservation({ id: 'res-3', resourceExternalId: 'DESK-RDAF-00006', resourceName: 'DESK-RDAF-00006', status: 'Rejected', decisionReason: 'Mesa em manutenção', canCancel: false });
const EXPIRED = reservation({ id: 'res-4', status: 'Expired', canCancel: false });

async function render(reservations: Reservation[] = [CABIN, reservation(), REJECTED, EXPIRED], cancel: (id: string) => Observable<Reservation> = (id) => of({ ...reservations.find((r) => r.id === id)!, status: 'Cancelled', canCancel: false })) {
    const mine = vi.fn(() => of(reservations));
    const cancelSpy = vi.fn(cancel);
    TestBed.configureTestingModule({
        imports: [MyReservationsPage],
        providers: [
            provideRouter([]),
            MessageService,
            { provide: ReservationService, useValue: { mine, cancel: cancelSpy, standing: () => of(standing({ recentNoShows: 1 })) } },
            { provide: BuildingService, useValue: { list: () => of([LIBRARY]) } },
            { provide: LOCALE_ID, useValue: 'pt-BR' },
            { provide: DATE_PIPE_DEFAULT_OPTIONS, useValue: { timezone: BUSINESS_TIMEZONE_OFFSET } }
        ]
    });
    const fixture = TestBed.createComponent(MyReservationsPage);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const page = fixture.componentInstance as unknown as { query: { set(value: string): void }; status: { set(value: string): void } };
    const titles = () => [...element.querySelectorAll('.reservation-card__title')].map((t) => t.textContent!.trim());
    return { fixture, element, page, titles, mine, cancel: cancelSpy };
}

describe('MyReservationsPage', () => {
    it('lista as reservas com recurso, local, período no horário de Brasília e situação', async () => {
        const { element, titles } = await render();

        expect(titles()).toEqual(['Cabine de estudo', 'Mesa RDAF-00005', 'Mesa RDAF-00006', 'Mesa RDAF-00005']);
        const first = element.querySelector('.reservation-card')!.textContent!.replace(/\s+/g, ' ');
        expect(first).toContain('BCP01S035');
        expect(first).toContain('Pavimento 1 · Biblioteca Central');
        expect(first).toContain('terça-feira, 3 de novembro de 2026, das 10:00 às 11:00');
        expect(first).toContain('Aprovada');
        expect(first).toContain('Estudo em grupo');
        expect(element.textContent).toContain('Acervo/Leitura · Pavimento 1 · Biblioteca Central');
        expect(element.textContent).toContain('Expirada');
    });

    it('avisa os não comparecimentos recentes', async () => {
        const { element } = await render();

        expect(element.querySelector('app-attendance-notice')!.textContent).toContain('Você tem 1 não comparecimento nos últimos 30 dias.');
    });

    it('orienta o check-in de cada reserva conforme a situação', async () => {
        const { element } = await render([
            CABIN,
            reservation({ id: 'res-5', status: 'Completed', checkedInAt: '2026-10-28T12:58:00Z', start: '2026-10-28T13:00:00Z', end: '2026-10-28T14:00:00Z', canCancel: false }),
            reservation({ id: 'res-6', status: 'NoShow', start: '2026-10-27T13:00:00Z', end: '2026-10-27T14:00:00Z', checkInOpensAt: '2026-10-27T12:45:00Z', checkInClosesAt: '2026-10-27T13:15:00Z', canCancel: false })
        ]);

        const hints = [...element.querySelectorAll('.reservation-card__check-in')].map((hint) => hint.textContent!.replace(/\s+/g, ' ').trim());
        expect(hints).toEqual(['Ao chegar, faça o check-in pelo QR Code do espaço, das 09:45 às 10:15.', 'Check-in feito às 09:58.', 'Como não houve check-in até 10:15, a reserva conta como não comparecimento, e o horário foi liberado.']);
        expect(element.textContent).toContain('Não compareceu');
    });

    it('mostra o motivo da decisão', async () => {
        const { element } = await render();

        expect(element.querySelector('.reservation-card__reason')!.textContent).toContain('Mesa em manutenção');
    });

    it('filtra pela situação', async () => {
        const { fixture, page, titles } = await render();

        page.status.set('Rejected');
        await fixture.whenStable();

        expect(titles()).toEqual(['Mesa RDAF-00006']);
    });

    it('busca por recurso, sala, andar ou edifício sem diferenciar acentos', async () => {
        const { fixture, page, titles, element } = await render();

        page.query.set('cabíne');
        await fixture.whenStable();
        expect(titles()).toEqual(['Cabine de estudo']);

        page.query.set('rdaf-00006');
        await fixture.whenStable();
        expect(titles()).toEqual(['Mesa RDAF-00006']);

        page.query.set('auditório');
        await fixture.whenStable();
        expect(element.textContent).toContain('Nenhuma reserva encontrada.');
    });

    it('convida a fazer a primeira reserva quando não há nenhuma', async () => {
        const { element } = await render([]);

        expect(element.textContent).toContain('Você ainda não tem reservas.');
        expect(element.querySelector('a[href="/member/reserve"]')).not.toBeNull();
    });
});

describe('MyReservationsPage: cancelamento', () => {
    const cancelButtons = (element: HTMLElement) => [...element.querySelectorAll<HTMLButtonElement>('.reservation-card__actions button')];

    it('oferece cancelar só as reservas que ainda podem ser canceladas', async () => {
        const { element } = await render();

        expect(cancelButtons(element).map((b) => b.getAttribute('aria-label'))).toEqual(['Cancelar a reserva de Cabine de estudo', 'Cancelar a reserva de Mesa RDAF-00005']);
    });

    it('pede confirmação com o prazo da política e cancela a reserva aprovada', async () => {
        const { fixture, element, cancel } = await render();
        const confirmation = fixture.debugElement.injector.get(ConfirmationService);
        const confirm = vi.spyOn(confirmation, 'confirm');
        const add = vi.spyOn(TestBed.inject(MessageService), 'add');

        cancelButtons(element)[0].click();
        const options = confirm.mock.calls[0][0];
        expect(options.message).toContain('Cancelar a reserva de Cabine de estudo em terça-feira, 3 de novembro, das 10:00 às 11:00?');
        expect(options.message).toContain('Reservas aprovadas só podem ser canceladas até 2 horas antes do início.');

        options.accept!();
        await fixture.whenStable();

        expect(cancel).toHaveBeenCalledWith('res-2');
        expect(element.querySelector('.reservation-card')!.textContent).toContain('Cancelada');
        expect(cancelButtons(element)).toHaveLength(1);
        expect(add).toHaveBeenCalledWith(expect.objectContaining({ severity: 'success', summary: 'Reserva cancelada' }));
    });

    it('explica quando o prazo para cancelar a reserva aprovada terminou', async () => {
        const { element } = await render([{ ...CABIN, canCancel: false }]);

        expect(element.querySelector('.reservation-card__hint:not(.reservation-card__check-in)')!.textContent).toContain('reservas aprovadas podem ser canceladas até 2 horas antes do início');
        expect(cancelButtons(element)).toHaveLength(0);
    });

    it('recarrega a lista quando o cancelamento é recusado', async () => {
        const { fixture, element, mine } = await render([CABIN], () => throwError(() => new Error('prazo encerrado')));
        const confirm = vi.spyOn(fixture.debugElement.injector.get(ConfirmationService), 'confirm');

        cancelButtons(element)[0].click();
        confirm.mock.calls[0][0].accept!();
        await fixture.whenStable();

        expect(mine).toHaveBeenCalledTimes(2);
    });
});
