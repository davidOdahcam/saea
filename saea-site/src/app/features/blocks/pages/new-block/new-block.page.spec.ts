import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { Observable, of, throwError } from 'rxjs';
import { Block, CreateBlockRequest } from '@/app/features/blocks/models/block.model';
import { BlockService } from '@/app/features/blocks/services/block.service';
import { block } from '@/app/features/blocks/testing/block-fixtures';
import { FloorResources } from '@/app/features/buildings/models/building.model';
import { BuildingService } from '@/app/features/buildings/services/building.service';
import { ManagedReservation } from '@/app/features/moderation/models/moderation.model';
import { managedReservation } from '@/app/features/moderation/testing/moderation-fixtures';
import { GROUND_FLOOR, LIBRARY, MONDAY_9H } from '@/app/features/reservations/testing/reservation-fixtures';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';
import { BLOCK_PREVIEW_DEBOUNCE_MS, NewBlockPage } from './new-block.page';

registerLocaleData(localePt, 'pt-BR');

const RESOURCES: FloorResources = {
    floorId: 'f1',
    rooms: [
        {
            id: 'r34',
            externalId: 'ROOM-BCP01S034',
            name: 'Acervo/Leitura',
            isReservable: false,
            capacity: 150,
            desks: [
                { id: 'd5', externalId: 'DESK-RDAF-00005', name: 'DESK-RDAF-00005', isReservable: true },
                { id: 'd7', externalId: 'DESK-RDAF-00007', name: 'DESK-RDAF-00007', isReservable: false }
            ]
        },
        { id: 'r35', externalId: 'ROOM-BCP01S035', name: 'Cabine de estudo', isReservable: true, capacity: 4, desks: [] },
        { id: 'r4', externalId: 'ROOM-BCP01S004', name: 'Secretaria', isReservable: false, capacity: 2, desks: [{ id: 'd9', externalId: 'DESK-LLCO-00001', name: 'DESK-LLCO-00001', isReservable: false }] }
    ]
};

interface NewBlockState {
    targetType: { set(value: string): void };
    resourceId: { set(value: string): void };
    startDate: { set(value: Date): void };
    startTime: { set(value: string): void };
    endDate: { set(value: Date): void };
    endTime: { set(value: string): void };
    reason: { set(value: string): void };
    roomOptions(): { label: string; value: string }[];
    deskGroups(): { label: string; items: { label: string; value: string }[] }[];
    canSubmit(): boolean;
    periodError(): string | null;
    submit(): void;
    resolveAffected: { set(value: boolean): void };
}

async function render(create: (request: CreateBlockRequest) => Observable<Block> = () => of(block()), affected: ManagedReservation[] = []) {
    const blockService = {
        create: vi.fn(create),
        preview: vi.fn(() => of(affected)),
        resolveAffected: vi.fn(() => of({ revoked: 1, rejected: 1 }))
    };
    TestBed.configureTestingModule({
        imports: [NewBlockPage],
        providers: [
            provideRouter([]),
            MessageService,
            { provide: BlockService, useValue: blockService },
            { provide: BLOCK_PREVIEW_DEBOUNCE_MS, useValue: 0 },
            { provide: BuildingService, useValue: { listManaged: () => of([LIBRARY]), listFloors: () => of([GROUND_FLOOR]), getFloorResources: () => of(RESOURCES) } },
            { provide: LOCALE_ID, useValue: 'pt-BR' },
            { provide: DATE_PIPE_DEFAULT_OPTIONS, useValue: { timezone: BUSINESS_TIMEZONE_OFFSET } }
        ]
    });
    const fixture = TestBed.createComponent(NewBlockPage);
    await fixture.whenStable();
    const page = fixture.componentInstance as unknown as NewBlockState;
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    /** Terça, 3/11, das 8h às 18h. */
    const fillPeriod = async () => {
        page.startDate.set(new Date(2026, 10, 3));
        page.startTime.set('08:00');
        page.endDate.set(new Date(2026, 10, 3));
        page.endTime.set('18:00');
        page.reason.set('  Inventário do acervo  ');
        await fixture.whenStable();
        await new Promise((resolve) => setTimeout(resolve));
        await fixture.whenStable();
    };
    return { fixture, page, blockService, navigate, fillPeriod, element: fixture.nativeElement as HTMLElement };
}

describe('NewBlockPage', () => {
    beforeEach(() => vi.useFakeTimers({ now: MONDAY_9H, toFake: ['Date'] }));
    afterEach(() => vi.useRealTimers());

    it('oferece as salas que fazem sentido bloquear e as mesas reserváveis agrupadas pela sala', async () => {
        const { page } = await render();

        expect(page.roomOptions()).toEqual([
            { label: 'Acervo/Leitura (BCP01S034)', value: 'r34' },
            { label: 'Cabine de estudo (BCP01S035)', value: 'r35' }
        ]);
        expect(page.deskGroups()).toEqual([{ label: 'Acervo/Leitura', items: [{ label: 'Mesa RDAF-00005', value: 'd5' }] }]);
    });

    it('cria o bloqueio da sala com o período em UTC e volta à lista', async () => {
        const { fixture, page, blockService, navigate, fillPeriod } = await render();
        page.resourceId.set('r34');
        await fillPeriod();

        expect(page.canSubmit()).toBe(true);
        page.submit();
        await fixture.whenStable();

        expect(blockService.create).toHaveBeenCalledWith({ targetType: 'Room', targetId: 'r34', start: '2026-11-03T11:00:00.000Z', end: '2026-11-03T21:00:00.000Z', reason: 'Inventário do acervo' });
        expect(navigate).toHaveBeenCalledWith('/manager/blocks');
    });

    it('bloqueia o edifício inteiro sem escolher sala', async () => {
        const { fixture, page, blockService, fillPeriod } = await render();
        page.targetType.set('Building');
        await fillPeriod();

        page.submit();
        await fixture.whenStable();

        expect(blockService.create).toHaveBeenCalledWith(expect.objectContaining({ targetType: 'Building', targetId: 'p1' }));
    });

    it('não deixa criar com o fim antes do início', async () => {
        const { fixture, page, fillPeriod } = await render();
        page.resourceId.set('r35');
        await fillPeriod();

        page.endTime.set('07:00');
        await fixture.whenStable();

        expect(page.periodError()).toBe('O fim do bloqueio deve ser posterior ao início.');
        expect(page.canSubmit()).toBe(false);
    });

    it('mostra o motivo quando a API recusa o bloqueio', async () => {
        const error = new HttpErrorResponse({ status: 422, error: { detail: 'O bloqueio precisa terminar no futuro.' } });
        const { fixture, page, navigate, fillPeriod, element } = await render(() => throwError(() => error));
        page.resourceId.set('r35');
        await fillPeriod();

        page.submit();
        await fixture.whenStable();

        expect(element.textContent).toContain('O bloqueio precisa terminar no futuro.');
        expect(navigate).not.toHaveBeenCalled();
    });
});

describe('NewBlockPage: reservas afetadas', () => {
    beforeEach(() => vi.useFakeTimers({ now: MONDAY_9H, toFake: ['Date'] }));
    afterEach(() => vi.useRealTimers());

    const AFFECTED = [managedReservation({ id: 'res-1', status: 'Approved' }), managedReservation({ id: 'res-2', resourceExternalId: 'DESK-RDAF-00006', resourceName: 'DESK-RDAF-00006', userName: 'Bruno Lima' })];

    it('mostra as reservas que o bloqueio atingiria antes de confirmar', async () => {
        const { page, blockService, fillPeriod, element } = await render(undefined, AFFECTED);
        page.resourceId.set('r34');
        await fillPeriod();

        expect(blockService.preview).toHaveBeenLastCalledWith({ targetType: 'Room', targetId: 'r34', start: '2026-11-03T11:00:00.000Z', end: '2026-11-03T21:00:00.000Z' });
        const section = element.querySelector('.new-block__affected')!.textContent!.replace(/\s+/g, ' ');
        expect(section).toContain('Há 2 reservas ativas');
        expect(section).toContain('Mesa RDAF-00005');
        expect(section).toContain('Bruno Lima');
    });

    it('trata as afetadas logo depois de criar, quando marcado', async () => {
        const { fixture, page, blockService, fillPeriod } = await render(undefined, AFFECTED);
        const add = vi.spyOn(TestBed.inject(MessageService), 'add');
        page.resourceId.set('r34');
        await fillPeriod();

        page.submit();
        await fixture.whenStable();

        expect(blockService.resolveAffected).toHaveBeenCalledWith('b1');
        expect(add).toHaveBeenCalledWith(expect.objectContaining({ summary: 'Bloqueio criado', detail: expect.stringContaining('1 reserva revogada e 1 pedido rejeitado.') }));
    });

    it('só cria o bloqueio quando o tratamento é desmarcado', async () => {
        const { fixture, page, blockService, fillPeriod } = await render(undefined, AFFECTED);
        page.resourceId.set('r34');
        await fillPeriod();

        page.resolveAffected.set(false);
        page.submit();
        await fixture.whenStable();

        expect(blockService.create).toHaveBeenCalled();
        expect(blockService.resolveAffected).not.toHaveBeenCalled();
    });

    it('avisa quando nenhuma reserva será atingida', async () => {
        const { page, fillPeriod, element } = await render();
        page.resourceId.set('r35');
        await fillPeriod();

        expect(element.textContent).toContain('Nenhuma reserva ativa será atingida.');
    });
});
