import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of, throwError } from 'rxjs';
import { BlockService } from '@/app/features/blocks/services/block.service';
import { block } from '@/app/features/blocks/testing/block-fixtures';
import { managedReservation } from '@/app/features/moderation/testing/moderation-fixtures';
import { MONDAY_9H } from '@/app/features/reservations/testing/reservation-fixtures';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';
import { BlocksPage } from './blocks.page';

registerLocaleData(localePt, 'pt-BR');

beforeEach(() => vi.useFakeTimers({ now: MONDAY_9H, toFake: ['Date'] }));
afterEach(() => vi.useRealTimers());

const ROOM = block();
const DESK = block({ id: 'b2', targetType: 'Desk', targetId: 'd5', targetName: 'DESK-RDAF-00005', targetExternalId: 'DESK-RDAF-00005', roomName: 'Acervo/Leitura', reason: 'Troca de cadeira' });
const EXPIRED = block({ id: 'b3', targetType: 'Building', targetId: 'p1', targetName: 'Biblioteca Central', targetExternalId: null, floorName: null, active: false, reason: 'Dedetização' });

export async function renderBlocks(service: Partial<Record<keyof BlockService, unknown>> = {}) {
    const blockService = {
        list: vi.fn((includeExpired: boolean) => of(includeExpired ? [ROOM, DESK, EXPIRED] : [ROOM, DESK])),
        end: vi.fn((id: string) => of({ ...[ROOM, DESK].find((b) => b.id === id)!, active: false, endedAt: '2026-11-02T12:00:00Z' })),
        affected: vi.fn(() => of([])),
        resolveAffected: vi.fn(() => of({ revoked: 0, rejected: 0 })),
        ...service
    };
    TestBed.configureTestingModule({
        imports: [BlocksPage],
        providers: [provideRouter([]), MessageService, { provide: BlockService, useValue: blockService }, { provide: LOCALE_ID, useValue: 'pt-BR' }, { provide: DATE_PIPE_DEFAULT_OPTIONS, useValue: { timezone: BUSINESS_TIMEZONE_OFFSET } }]
    });
    const fixture = TestBed.createComponent(BlocksPage);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const page = fixture.componentInstance as unknown as { query: { set(value: string): void }; onIncludeExpiredChange(value: boolean): void };
    const rows = () => [...element.querySelectorAll('tbody tr')].map((row) => row.textContent!.replace(/\s+/g, ' ').trim());
    return { fixture, element, page, blockService, rows };
}

describe('BlocksPage', () => {
    it('lista os bloqueios com alvo, local, período, motivo e situação', async () => {
        const { rows } = await renderBlocks();

        expect(rows()).toHaveLength(2);
        expect(rows()[0]).toContain('Sala');
        expect(rows()[0]).toContain('Acervo/Leitura');
        expect(rows()[0]).toContain('BCP01S034 · Pavimento 1 · Biblioteca Central');
        expect(rows()[0]).toContain('03/11/2026 às 08:00');
        expect(rows()[0]).toContain('até 03/11/2026 às 18:00');
        expect(rows()[0]).toContain('Inventário do acervo');
        expect(rows()[1]).toContain('Mesa RDAF-00005');
    });

    it('inclui os expirados quando pedido', async () => {
        const { fixture, page, blockService, rows } = await renderBlocks();

        page.onIncludeExpiredChange(true);
        await fixture.whenStable();

        expect(blockService.list).toHaveBeenLastCalledWith(true);
        expect(rows()).toHaveLength(3);
        expect(rows()[2]).toContain('Expirado');
        expect(rows()[2]).toContain('Edifício inteiro');
    });

    it('busca pelo alvo, pelo motivo ou pelo autor', async () => {
        const { fixture, page, rows } = await renderBlocks();

        page.query.set('cadeira');
        await fixture.whenStable();

        expect(rows()).toHaveLength(1);
        expect(rows()[0]).toContain('Mesa RDAF-00005');
    });
});

describe('BlocksPage: encerramento', () => {
    it('pede confirmação e encerra o bloqueio, que passa a aparecer como encerrado', async () => {
        const { fixture, element, blockService, rows } = await renderBlocks();
        const confirm = vi.spyOn(fixture.debugElement.injector.get(ConfirmationService), 'confirm');
        const add = vi.spyOn(TestBed.inject(MessageService), 'add');

        element.querySelector<HTMLButtonElement>('button[aria-label="Encerrar o bloqueio de Acervo/Leitura"]')!.click();
        const options = confirm.mock.calls[0][0];
        expect(options.message).toContain('Acervo/Leitura');
        options.accept!();
        await fixture.whenStable();

        expect(blockService.end).toHaveBeenCalledWith('b1');
        expect(rows()[0]).toContain('Encerrado');
        expect(element.querySelector('button[aria-label="Encerrar o bloqueio de Acervo/Leitura"]')).toBeNull();
        expect(add).toHaveBeenCalledWith(expect.objectContaining({ severity: 'success', summary: 'Bloqueio encerrado' }));
    });

    it('recarrega a lista quando o encerramento é recusado', async () => {
        const { fixture, element, blockService } = await renderBlocks({ end: vi.fn(() => throwError(() => new Error('já terminou'))) });
        const confirm = vi.spyOn(fixture.debugElement.injector.get(ConfirmationService), 'confirm');

        element.querySelector<HTMLButtonElement>('button[aria-label="Encerrar o bloqueio de Acervo/Leitura"]')!.click();
        confirm.mock.calls[0][0].accept!();
        await fixture.whenStable();

        expect(blockService.list).toHaveBeenCalledTimes(2);
    });
});

describe('BlocksPage: bloqueio encerrado antes de começar', () => {
    it('não mostra um fim anterior ao início', async () => {
        const cancelled = block({ active: false, endedAt: '2026-10-30T15:00:00Z', end: '2026-10-30T15:00:00Z' });
        const { fixture, page, rows } = await renderBlocks({ list: vi.fn(() => of([cancelled])) });

        page.onIncludeExpiredChange(true);
        await fixture.whenStable();

        expect(rows()[0]).toContain('encerrado antes de começar');
        expect(rows()[0]).not.toContain('até 30/10/2026');
    });
});

describe('BlocksPage: reservas afetadas', () => {
    it('mostra as reservas atingidas por um bloqueio e as trata de uma vez', async () => {
        const affected = [managedReservation({ status: 'Approved' })];
        const { fixture, element, blockService } = await renderBlocks({ affected: vi.fn(() => of(affected)) });

        element.querySelector<HTMLButtonElement>('button[aria-label="Ver as reservas afetadas pelo bloqueio de Acervo/Leitura"]')!.click();
        await fixture.whenStable();
        expect(document.querySelector('.p-dialog')!.textContent).toContain('Mesa RDAF-00005');

        [...document.querySelectorAll<HTMLButtonElement>('.p-dialog button')].find((b) => b.textContent?.includes('Revogar e rejeitar todas'))!.click();
        await fixture.whenStable();

        expect(blockService.resolveAffected).toHaveBeenCalledWith('b1');
        expect(document.querySelector('.p-dialog')!.textContent).toContain('Nenhuma reserva ativa é atingida por este bloqueio.');
    });
});
