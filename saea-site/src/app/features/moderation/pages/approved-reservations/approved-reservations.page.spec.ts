import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { ManagedReservation } from '@/app/features/moderation/models/moderation.model';
import { ModerationService } from '@/app/features/moderation/services/moderation.service';
import { managedReservation } from '@/app/features/moderation/testing/moderation-fixtures';
import { MONDAY_9H } from '@/app/features/reservations/testing/reservation-fixtures';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';
import { ApprovedReservationsPage } from './approved-reservations.page';

registerLocaleData(localePt, 'pt-BR');

beforeEach(() => vi.useFakeTimers({ now: MONDAY_9H, toFake: ['Date'] }));
afterEach(() => vi.useRealTimers());

const FUTURE = managedReservation({ id: 'res-1', status: 'Approved', decidedAt: '2026-11-02T12:30:00Z' });
const ONGOING = managedReservation({
    id: 'res-2',
    status: 'InProgress',
    checkedInAt: '2026-11-02T11:28:00Z',
    resourceType: 'Room',
    resourceId: 'r35',
    resourceExternalId: 'ROOM-BCP01S035',
    resourceName: 'Cabine de estudo',
    roomName: 'Cabine de estudo',
    userName: 'Bruno Lima',
    userEmail: 'bruno@saea.ufrrj.br',
    start: '2026-11-02T11:30:00Z',
    end: '2026-11-02T12:30:00Z'
});

async function render(reservations: ManagedReservation[] = [ONGOING, FUTURE]) {
    const service = {
        approved: vi.fn((from: Date | null, to: Date | null) => of(from || to ? [FUTURE] : reservations)),
        revoke: vi.fn((id: string) => of({ ...reservations.find((r) => r.id === id)!, status: 'Revoked' as const }))
    };
    TestBed.configureTestingModule({
        imports: [ApprovedReservationsPage],
        providers: [MessageService, { provide: ModerationService, useValue: service }, { provide: LOCALE_ID, useValue: 'pt-BR' }, { provide: DATE_PIPE_DEFAULT_OPTIONS, useValue: { timezone: BUSINESS_TIMEZONE_OFFSET } }]
    });
    const fixture = TestBed.createComponent(ApprovedReservationsPage);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const page = fixture.componentInstance as unknown as { onRangeChange(range: Date[] | null): void; reason: { set(value: string): void }; query: { set(value: string): void } };
    const rows = () => [...element.querySelectorAll('tbody tr')].map((row) => row.textContent!.replace(/\s+/g, ' ').trim());
    const messages = vi.spyOn(TestBed.inject(MessageService), 'add');
    return { fixture, element, page, service, rows, messages };
}

describe('ApprovedReservationsPage', () => {
    it('lista as aprovadas com solicitante, situação do check-in e data da aprovação', async () => {
        const { rows } = await render();

        expect(rows()).toHaveLength(2);
        expect(rows()[0]).toContain('Cabine de estudo');
        expect(rows()[0]).toContain('Em andamento');
        expect(rows()[0]).toContain('Check-in às 08:28');
        expect(rows()[1]).toContain('Mesa RDAF-00005');
        expect(rows()[1]).toContain('ter., 03/11');
        expect(rows()[1]).toContain('02/11 às 09:30');
        expect(rows()[1]).toContain('Aprovada');
        expect(rows()[1]).not.toContain('Em andamento');
    });

    it('informa que o não comparecimento liberou o horário, sem oferecer a revogação', async () => {
        const { element, rows } = await render([{ ...ONGOING, status: 'NoShow', checkedInAt: null }, FUTURE]);

        expect(rows()[0]).toContain('Não compareceu');
        expect(rows()[0]).toContain('Sem check-in: o horário foi liberado para outras reservas.');
        const revokeButtons = [...element.querySelectorAll('tbody tr')].map((row) => [...row.querySelectorAll('button')].some((button) => button.textContent!.includes('Revogar')));
        expect(revokeButtons).toEqual([false, true]);
    });

    it('indica a aprovada que já começou e ainda espera o check-in', async () => {
        const { rows } = await render([{ ...ONGOING, status: 'Approved', checkedInAt: null }]);

        expect(rows()[0]).toContain('Começou; aguardando o check-in');
    });

    it('filtra pelo período, do começo do primeiro dia ao fim do último no horário de Brasília', async () => {
        const { fixture, page, service, rows } = await render();

        page.onRangeChange([new Date(2026, 10, 3), null as unknown as Date]);
        expect(service.approved).toHaveBeenCalledTimes(1);
        page.onRangeChange([new Date(2026, 10, 3), new Date(2026, 10, 4)]);
        await fixture.whenStable();

        expect(service.approved).toHaveBeenLastCalledWith(new Date('2026-11-03T03:00:00Z'), new Date('2026-11-05T03:00:00Z'));
        expect(rows()).toHaveLength(1);
    });

    it('busca pelo solicitante', async () => {
        const { fixture, page, rows } = await render();

        page.query.set('bruno');
        await fixture.whenStable();

        expect(rows()).toHaveLength(1);
        expect(rows()[0]).toContain('Bruno Lima');
    });

    it('revoga com o motivo informado e tira a reserva da lista', async () => {
        const { fixture, page, service, rows, messages } = await render();
        const revokeButton = [...document.body.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.getAttribute('aria-label') === 'Revogar a reserva de Ana Souza para Mesa RDAF-00005')!;
        const dialogRevoke = () => [...document.body.querySelectorAll<HTMLButtonElement>('.p-dialog button')].find((b) => b.textContent?.trim() === 'Revogar')!;

        revokeButton.click();
        await fixture.whenStable();
        dialogRevoke().click();
        await fixture.whenStable();
        expect(document.querySelector('.p-dialog')!.textContent).toContain('Informe o motivo da revogação.');

        page.reason.set('Evento da biblioteca');
        dialogRevoke().click();
        await fixture.whenStable();

        expect(service.revoke).toHaveBeenCalledWith('res-1', 'Evento da biblioteca');
        expect(rows()).toHaveLength(1);
        expect(messages).toHaveBeenCalledWith(expect.objectContaining({ severity: 'success', summary: 'Reserva revogada' }));
    });
});
