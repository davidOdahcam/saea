import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MessageService } from 'primeng/api';
import { Observable, of, throwError } from 'rxjs';
import { ManagedReservation } from '@/app/features/moderation/models/moderation.model';
import { ModerationService } from '@/app/features/moderation/services/moderation.service';
import { managedReservation } from '@/app/features/moderation/testing/moderation-fixtures';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';
import { ApprovalsPage } from './approvals.page';

registerLocaleData(localePt, 'pt-BR');

const DESK = managedReservation();
const CABIN = managedReservation({
    id: 'res-2',
    resourceType: 'Room',
    resourceId: 'r35',
    resourceExternalId: 'ROOM-BCP01S035',
    resourceName: 'Cabine de estudo',
    roomName: 'Cabine de estudo',
    userName: 'Bruno Lima',
    userEmail: 'bruno@saea.ufrrj.br',
    notes: 'Grupo de estudo'
});

interface ModerationStub {
    pending: () => Observable<ManagedReservation[]>;
    approve: (id: string) => Observable<ManagedReservation>;
    reject: (id: string, reason: string) => Observable<ManagedReservation>;
}

export async function renderApprovals(overrides: Partial<ModerationStub> = {}, queue: ManagedReservation[] = [DESK, CABIN]) {
    const service = {
        pending: vi.fn(overrides.pending ?? (() => of(queue))),
        approve: vi.fn(overrides.approve ?? ((id: string) => of({ ...queue.find((r) => r.id === id)!, status: 'Approved' as const }))),
        reject: vi.fn(overrides.reject ?? ((id: string) => of({ ...queue.find((r) => r.id === id)!, status: 'Rejected' as const })))
    };
    TestBed.configureTestingModule({
        imports: [ApprovalsPage],
        providers: [MessageService, { provide: ModerationService, useValue: service }, { provide: LOCALE_ID, useValue: 'pt-BR' }, { provide: DATE_PIPE_DEFAULT_OPTIONS, useValue: { timezone: BUSINESS_TIMEZONE_OFFSET } }]
    });
    const fixture = TestBed.createComponent(ApprovalsPage);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const page = fixture.componentInstance as unknown as { query: { set(value: string): void }; reason: { set(value: string): void } };
    const rows = () => [...element.querySelectorAll('tbody tr')].map((row) => row.textContent!.replace(/\s+/g, ' ').trim());
    const button = (label: string) => [...document.body.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.getAttribute('aria-label') === label || b.textContent?.trim() === label)!;
    /** Botão do rodapé do diálogo aberto (as linhas da tabela têm botões com os mesmos rótulos). */
    const dialogButton = (label: string) => [...document.body.querySelectorAll<HTMLButtonElement>('.p-dialog button')].find((b) => b.textContent?.trim() === label)!;
    const messages = vi.spyOn(TestBed.inject(MessageService), 'add');
    return { fixture, element, page, service, rows, button, dialogButton, messages };
}

describe('ApprovalsPage', () => {
    it('lista os pedidos com recurso, local, período e solicitante', async () => {
        const { rows } = await renderApprovals();

        expect(rows()).toHaveLength(2);
        expect(rows()[0]).toContain('Mesa RDAF-00005');
        expect(rows()[0]).toContain('Acervo/Leitura · Pavimento 1 · Biblioteca Central');
        expect(rows()[0]).toContain('ter., 03/11');
        expect(rows()[0]).toContain('10:00 às 11:00');
        expect(rows()[0]).toContain('Ana Souza');
        expect(rows()[1]).toContain('Grupo de estudo');
    });

    it('busca pelo solicitante, pelo recurso ou pelo local', async () => {
        const { fixture, page, rows } = await renderApprovals();

        page.query.set('bruno@saea.ufrrj');
        await fixture.whenStable();
        expect(rows()).toHaveLength(1);
        expect(rows()[0]).toContain('Cabine de estudo');

        page.query.set('acervo');
        await fixture.whenStable();
        expect(rows()[0]).toContain('Mesa RDAF-00005');
    });

    it('aprova o pedido e o tira da fila', async () => {
        const { fixture, service, rows, button, messages } = await renderApprovals();

        button('Aprovar o pedido de Ana Souza para Mesa RDAF-00005').click();
        await fixture.whenStable();

        expect(service.approve).toHaveBeenCalledWith('res-1');
        expect(rows()).toHaveLength(1);
        expect(messages).toHaveBeenCalledWith(expect.objectContaining({ severity: 'success', summary: 'Pedido aprovado' }));
    });

    it('mostra o motivo e recarrega a fila quando a aprovação é recusada', async () => {
        const expired = new HttpErrorResponse({ status: 422, error: { code: 'reservation.expired', detail: 'A reserva expirou.' } });
        const { fixture, service, button, messages } = await renderApprovals({ approve: () => throwError(() => expired) });

        button('Aprovar o pedido de Ana Souza para Mesa RDAF-00005').click();
        await fixture.whenStable();

        expect(messages).toHaveBeenCalledWith(expect.objectContaining({ severity: 'error', detail: 'A reserva expirou.' }));
        expect(service.pending).toHaveBeenCalledTimes(2);
    });

    it('rejeita com o motivo informado', async () => {
        const { fixture, page, service, rows, button, dialogButton } = await renderApprovals();

        button('Rejeitar o pedido de Bruno Lima para Cabine de estudo').click();
        await fixture.whenStable();
        expect(document.querySelector('.p-dialog')!.textContent).toContain('Pedido de Bruno Lima para Cabine de estudo');
        dialogButton('Rejeitar').click();
        await fixture.whenStable();
        expect(document.querySelector('.p-dialog')!.textContent).toContain('Informe o motivo da rejeição.');
        expect(service.reject).not.toHaveBeenCalled();

        page.reason.set('  Sala em manutenção  ');
        dialogButton('Rejeitar').click();
        await fixture.whenStable();

        expect(service.reject).toHaveBeenCalledWith('res-2', 'Sala em manutenção');
        expect(rows()).toHaveLength(1);
    });

    it('avisa quando não há pedidos aguardando decisão', async () => {
        const { element } = await renderApprovals({}, []);

        expect(element.textContent).toContain('Nenhum pedido aguardando decisão.');
    });
});

describe('ApprovalsPage: decisão em lote', () => {
    const THIRD = managedReservation({ id: 'res-3', resourceExternalId: 'DESK-RDAF-00007', resourceName: 'DESK-RDAF-00007', userName: 'Carla Dias', userEmail: 'carla@saea.ufrrj.br' });
    const QUEUE = [DESK, CABIN, THIRD];

    async function selectAll(rendered: Awaited<ReturnType<typeof renderApprovals>>) {
        const page = rendered.fixture.componentInstance as unknown as { onSelectionChange(items: unknown[]): void; filtered(): unknown[] };
        page.onSelectionChange(page.filtered());
        await rendered.fixture.whenStable();
    }

    it('marca e desmarca todos pela caixa da barra, usada quando a tabela vira cartões', async () => {
        const rendered = await renderApprovals({}, QUEUE);
        const selectAllBox = rendered.element.querySelector<HTMLInputElement>('#approvals-select-all')!;

        selectAllBox.click();
        await rendered.fixture.whenStable();
        expect(rendered.element.textContent).toContain('3 pedidos selecionados');
        expect(selectAllBox.checked).toBe(true);

        selectAllBox.click();
        await rendered.fixture.whenStable();
        expect(rendered.element.textContent).not.toContain('pedidos selecionados');
    });

    it('aprova todos os selecionados de uma vez', async () => {
        const rendered = await renderApprovals({}, QUEUE);
        await selectAll(rendered);
        expect(rendered.element.textContent).toContain('3 pedidos selecionados');

        rendered.button('Aprovar selecionados').click();
        await rendered.fixture.whenStable();

        expect(rendered.service.approve.mock.calls.map(([id]) => id)).toEqual(['res-1', 'res-2', 'res-3']);
        expect(rendered.element.textContent).toContain('Nenhum pedido aguardando decisão.');
        expect(rendered.messages).toHaveBeenCalledWith(expect.objectContaining({ summary: 'Pedidos aprovados', detail: '3 pedidos aprovados.' }));
    });

    it('resume o lote quando parte dos pedidos é recusada e recarrega a fila', async () => {
        const expired = new HttpErrorResponse({ status: 422, error: { detail: 'A reserva expirou.' } });
        const rendered = await renderApprovals({ approve: (id) => (id === 'res-2' ? throwError(() => expired) : of(managedReservation({ id, status: 'Approved' }))) }, QUEUE);
        await selectAll(rendered);

        rendered.button('Aprovar selecionados').click();
        await rendered.fixture.whenStable();

        expect(rendered.messages).toHaveBeenCalledWith(expect.objectContaining({ severity: 'warn', detail: '2 aprovados; 1 recusado(s): A reserva expirou.' }));
        expect(rendered.service.pending).toHaveBeenCalledTimes(2);
    });

    it('rejeita todos os selecionados com o mesmo motivo', async () => {
        const rendered = await renderApprovals({}, QUEUE);
        await selectAll(rendered);

        rendered.button('Rejeitar selecionados').click();
        await rendered.fixture.whenStable();
        expect(document.querySelector('.p-dialog')!.textContent).toContain('Rejeitar 3 pedidos');
        (rendered.fixture.componentInstance as unknown as { reason: { set(value: string): void } }).reason.set('Biblioteca fechada para inventário');
        rendered.dialogButton('Rejeitar').click();
        await rendered.fixture.whenStable();

        expect(rendered.service.reject.mock.calls).toEqual([
            ['res-1', 'Biblioteca fechada para inventário'],
            ['res-2', 'Biblioteca fechada para inventário'],
            ['res-3', 'Biblioteca fechada para inventário']
        ]);
        expect(rendered.messages).toHaveBeenCalledWith(expect.objectContaining({ summary: 'Pedidos rejeitados' }));
    });
});
