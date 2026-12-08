import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import localePt from '@angular/common/locales/pt';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { Observable, of, throwError } from 'rxjs';
import { Floor } from '@/app/features/buildings/models/building.model';
import { BuildingService } from '@/app/features/buildings/services/building.service';
import { CreateReservationRequest, FloorAvailability, Reservation } from '@/app/features/reservations/models/reservation.model';
import { ReservationService } from '@/app/features/reservations/services/reservation.service';
import { FIRST_FLOOR, GROUND_FLOOR, LIBRARY, MONDAY_9H, standing } from '@/app/features/reservations/testing/reservation-fixtures';
import { FloorMap } from '@/app/shared/components/floor-map/floor-map';
import { MapResource } from '@/app/shared/components/floor-map/map-resource';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';
import { AVAILABILITY_DEBOUNCE_MS, ReservePage } from './reserve.page';

registerLocaleData(localePt, 'pt-BR');

beforeEach(() => localStorage.clear());

interface ReservePageState {
    buildingId: () => string | null;
    floorId: { (): string | null; set(value: string): void };
    date: { (): unknown; set(value: unknown): void };
    disabledDays: () => number[];
    startOptions: () => string[];
    start: { (): string | null; set(value: string): void };
    durationOptions: () => { label: string; value: number }[];
    duration: () => number | null;
    period: () => { start: Date; durationMinutes: number } | null;
    selectedId: () => string | null;
    select(resource: MapResource): void;
}

const AVAILABILITY: FloorAvailability = {
    floorId: 'f1',
    start: '2026-11-02T12:30:00Z',
    end: '2026-11-02T13:30:00Z',
    resources: [
        { id: 'd5', type: 'Desk', externalId: 'DESK-RDAF-00005', name: 'DESK-RDAF-00005', roomId: 'r34', roomName: 'Acervo/Leitura', capacity: null, available: false },
        { id: 'r35', type: 'Room', externalId: 'ROOM-BCP01S035', name: 'Cabine de estudo', roomId: 'r35', roomName: 'Cabine de estudo', capacity: 4, available: true }
    ]
};

async function renderReservePage(options: { floors?: Floor[]; availability?: () => Observable<FloorAvailability>; create?: (request: CreateReservationRequest) => Observable<Reservation> } = {}) {
    const availability = vi.fn(options.availability ?? (() => of(AVAILABILITY)));
    const create = vi.fn(options.create ?? (() => of({} as Reservation)));
    TestBed.configureTestingModule({
        imports: [ReservePage],
        providers: [
            provideRouter([]),
            provideHttpClient(),
            provideHttpClientTesting(),
            MessageService,
            { provide: BuildingService, useValue: { list: () => of([LIBRARY]), listFloors: () => of(options.floors ?? [GROUND_FLOOR]) } },
            { provide: ReservationService, useValue: { availability, create, standing: () => of(standing()) } },
            { provide: AVAILABILITY_DEBOUNCE_MS, useValue: 0 },
            { provide: LOCALE_ID, useValue: 'pt-BR' },
            { provide: DATE_PIPE_DEFAULT_OPTIONS, useValue: { timezone: BUSINESS_TIMEZONE_OFFSET } }
        ]
    });
    const fixture = TestBed.createComponent(ReservePage);
    await fixture.whenStable();
    const page = fixture.componentInstance as unknown as ReservePageState;
    /** Espera a consulta de disponibilidade (debounce zerado nos testes) e a renderização. */
    const settle = async () => {
        await fixture.whenStable();
        await new Promise((resolve) => setTimeout(resolve));
        await fixture.whenStable();
    };
    return { fixture, page, availability, create, settle, element: fixture.nativeElement as HTMLElement };
}

describe('ReservePage: filtros', () => {
    beforeEach(() => vi.useFakeTimers({ now: MONDAY_9H, toFake: ['Date'] }));
    afterEach(() => vi.useRealTimers());

    it('escolhe sozinho o único edifício e o único andar, no próximo dia com horários', async () => {
        const { page } = await renderReservePage();

        expect(page.buildingId()).toBe('p1');
        expect(page.floorId()).toBe('f1');
        expect(page.date()).toEqual({ year: 2026, month: 11, day: 2 });
    });

    it('pede a escolha do andar na lista enquanto nenhum está escolhido', async () => {
        const { element } = await renderReservePage({ floors: [GROUND_FLOOR, FIRST_FLOOR] });

        expect(element.querySelector('app-resource-list')!.textContent).toContain('Selecione um andar para ver as salas e mesas.');
    });

    it('espera a escolha do andar quando há mais de um', async () => {
        const { page } = await renderReservePage({ floors: [GROUND_FLOOR, FIRST_FLOOR] });

        expect(page.floorId()).toBeNull();
        page.floorId.set('f2');
        expect(page.floorId()).toBe('f2');
    });

    it('sugere o primeiro início possível e uma hora de duração', async () => {
        const { page } = await renderReservePage();

        expect(page.startOptions()[0]).toBe('09:30');
        expect(page.start()).toBe('09:30');
        expect(page.duration()).toBe(60);
        expect(page.period()).toEqual({ start: new Date('2026-11-02T12:30:00Z'), durationMinutes: 60 });
    });

    it('limita as durações ao fechamento e mantém o início escolhido ao trocar de dia', async () => {
        const { fixture, page } = await renderReservePage();

        page.start.set('19:00');
        await fixture.whenStable();
        expect(page.durationOptions().map((o) => o.label)).toEqual(['30 min', '1 hora']);

        page.date.set({ year: 2026, month: 11, day: 3 });
        await fixture.whenStable();
        expect(page.start()).toBe('19:00');
        expect(page.startOptions()[0]).toBe('08:00');
    });

    it('desabilita no calendário os dias em que o edifício não abre', async () => {
        const { page } = await renderReservePage();

        expect(page.disabledDays()).toEqual([0]);
    });
});

describe('ReservePage: disponibilidade', () => {
    beforeEach(() => vi.useFakeTimers({ now: MONDAY_9H, toFake: ['Date'] }));
    afterEach(() => vi.useRealTimers());

    const mapOf = (fixture: ComponentFixture<ReservePage>) => fixture.debugElement.query(By.directive(FloorMap)).componentInstance as FloorMap;

    it('consulta o período escolhido e mostra a situação na planta e na lista', async () => {
        const { fixture, availability, settle, element } = await renderReservePage();

        await settle();

        expect(availability).toHaveBeenCalledOnce();
        expect(availability).toHaveBeenCalledWith('p1', 'f1', new Date('2026-11-02T12:30:00Z'), 60);
        expect(
            mapOf(fixture)
                .resources()
                .map((r: MapResource) => [r.externalId, r.available])
        ).toEqual([
            ['DESK-RDAF-00005', false],
            ['ROOM-BCP01S035', true]
        ]);
        expect(element.textContent).toContain('1 de 2 livres no horário');
        expect(element.querySelectorAll('app-resource-list .resource-list__item')).toHaveLength(2);
    });

    it('consulta de novo quando o período muda', async () => {
        const { fixture, page, availability, settle } = await renderReservePage();
        await settle();

        page.start.set('10:30');
        await fixture.whenStable();
        await settle();

        expect(availability).toHaveBeenCalledTimes(2);
        expect(availability).toHaveBeenLastCalledWith('p1', 'f1', new Date('2026-11-02T13:30:00Z'), 60);
    });

    it('mostra o motivo quando a API recusa o período', async () => {
        const error = new HttpErrorResponse({ status: 422, error: { detail: 'A reserva deve começar pelo menos 5 minutos depois de agora.' } });
        const { settle, element } = await renderReservePage({ availability: () => throwError(() => error) });

        await settle();

        expect(element.textContent).toContain('A reserva deve começar pelo menos 5 minutos depois de agora.');
    });

    it('guarda a escolha enquanto o recurso continuar livre', async () => {
        const { fixture, page, settle } = await renderReservePage();
        await settle();

        page.select({ id: 'r35', externalId: 'ROOM-BCP01S035', name: 'Cabine de estudo', type: 'Room', available: true });
        await fixture.whenStable();

        expect(page.selectedId()).toBe('r35');
        expect(mapOf(fixture).selectedId()).toBe('r35');
    });

    it('avisa por que um recurso ocupado não pode ser escolhido', async () => {
        const { fixture, settle } = await renderReservePage();
        await settle();
        const messages = TestBed.inject(MessageService);
        const add = vi.spyOn(messages, 'add');

        mapOf(fixture).unavailableSelected.emit({ id: 'd5', externalId: 'DESK-RDAF-00005', name: 'DESK-RDAF-00005', type: 'Desk', available: false });

        expect(add).toHaveBeenCalledWith(expect.objectContaining({ severity: 'warn', detail: expect.stringContaining('Já existe uma reserva para Mesa RDAF-00005') }));
    });
});

describe('ReservePage: recurso bloqueado', () => {
    beforeEach(() => vi.useFakeTimers({ now: MONDAY_9H, toFake: ['Date'] }));
    afterEach(() => vi.useRealTimers());

    it('explica que o recurso está bloqueado no período', async () => {
        const blocked: FloorAvailability = { ...AVAILABILITY, resources: AVAILABILITY.resources.map((r) => (r.id === 'd5' ? { ...r, reason: 'Blocked' as const } : r)) };
        const { fixture, settle } = await renderReservePage({ availability: () => of(blocked) });
        await settle();
        const add = vi.spyOn(TestBed.inject(MessageService), 'add');

        fixture.debugElement.query(By.directive(FloorMap)).componentInstance.unavailableSelected.emit({ id: 'd5', externalId: 'DESK-RDAF-00005', name: 'DESK-RDAF-00005', type: 'Desk', available: false });

        expect(add).toHaveBeenCalledWith(expect.objectContaining({ detail: 'Há um bloqueio para Mesa RDAF-00005 nesse período. Escolha outro horário ou outro recurso.' }));
    });
});

describe('ReservePage: confirmação', () => {
    beforeEach(() => vi.useFakeTimers({ now: MONDAY_9H, toFake: ['Date'] }));
    afterEach(() => vi.useRealTimers());

    const cabin: MapResource = { id: 'r35', externalId: 'ROOM-BCP01S035', name: 'Cabine de estudo', type: 'Room', available: true };
    const buttonByText = (element: HTMLElement, text: string) => [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;

    async function renderWithSelection(options: Parameters<typeof renderReservePage>[0] = {}) {
        const rendered = await renderReservePage(options);
        await rendered.settle();
        rendered.page.select(cabin);
        await rendered.fixture.whenStable();
        return rendered;
    }

    it('resume a escolha com o período no horário de Brasília', async () => {
        const { element } = await renderWithSelection();

        const summary = element.querySelector('.reserve-selection')!.textContent!.replace(/\s+/g, ' ');
        expect(summary).toContain('Cabine de estudo');
        expect(summary).toContain('Até 4 pessoas');
        expect(summary).toContain('segunda-feira, 2 de novembro, das 09:30 às 10:30 (1 hora)');
    });

    it('repete a escolha numa barra fixa, para o celular, que também abre a confirmação', async () => {
        const { fixture, element } = await renderWithSelection();

        const bar = element.querySelector<HTMLElement>('.reserve-bar')!;
        expect(bar.textContent!.replace(/\s+/g, ' ')).toContain('Cabine de estudo');
        expect(bar.textContent!.replace(/\s+/g, ' ')).toContain('seg., 02/11 · 09:30 às 10:30');
        expect(element.classList).toContain('reserve-page--selected');

        bar.querySelector('button')!.click();
        await fixture.whenStable();
        expect(document.body.querySelector('.reserve-summary')).not.toBeNull();
    });

    it('não mostra a barra enquanto nada foi escolhido', async () => {
        const { element, settle } = await renderReservePage();
        await settle();

        expect(element.querySelector('.reserve-bar')).toBeNull();
        expect(element.classList).not.toContain('reserve-page--selected');
    });

    it('mostra a capacidade da sala no resumo da confirmação', async () => {
        const { fixture, element } = await renderWithSelection();

        buttonByText(element, 'Revisar e reservar').click();
        await fixture.whenStable();

        const term = [...document.body.querySelectorAll('.reserve-summary dt')].find((dt) => dt.textContent!.trim() === 'Capacidade');
        expect(term?.nextElementSibling?.textContent?.trim()).toBe('Até 4 pessoas');
    });

    it('mostra na confirmação as regras de aprovação, cancelamento, limite e check-in da política', async () => {
        const { fixture, element } = await renderWithSelection();

        buttonByText(element, 'Revisar e reservar').click();
        await fixture.whenStable();

        const dialog = document.body.textContent!.replace(/\s+/g, ' ');
        expect(dialog).toContain('A reserva fica pendente até a análise do gestor');
        expect(dialog).toContain('uma aprovada, até 2 horas antes do início');
        expect(dialog).toContain('até 2 reservas ativas');
        expect(dialog).toContain('faça o check-in pelo QR Code do espaço, de 15 min antes até 15 min depois do início');
        expect(dialog).toContain('Sem check-in, o horário é liberado para outras pessoas');
        expect(dialog).toContain('3 em 30 dias suspendem as novas reservas por 7 dias');
    });

    it('solicita a reserva com as observações e consulta a disponibilidade de novo', async () => {
        const { fixture, element, page, create, availability, settle } = await renderWithSelection();
        const add = vi.spyOn(TestBed.inject(MessageService), 'add');
        buttonByText(element, 'Revisar e reservar').click();
        await fixture.whenStable();

        (page as unknown as { notes: { set(value: string): void } }).notes.set('  Estudo em grupo  ');
        buttonByText(document.body, 'Confirmar reserva').click();
        await settle();

        expect(create).toHaveBeenCalledWith({ resourceType: 'Room', resourceId: 'r35', start: '2026-11-02T12:30:00.000Z', durationMinutes: 60, notes: 'Estudo em grupo' });
        expect(add).toHaveBeenCalledWith(expect.objectContaining({ severity: 'success', summary: 'Reserva solicitada' }));
        expect(availability).toHaveBeenCalledTimes(2);
    });

    it('mantém a confirmação aberta com o motivo quando a reserva é recusada', async () => {
        const conflict = new HttpErrorResponse({ status: 409, error: { code: 'reservation.conflict', detail: 'Este recurso já está reservado em parte desse horário.' } });
        const { fixture, element, availability, settle } = await renderWithSelection({ create: () => throwError(() => conflict) });
        buttonByText(element, 'Revisar e reservar').click();
        await fixture.whenStable();

        buttonByText(document.body, 'Confirmar reserva').click();
        await settle();

        expect(document.body.textContent).toContain('Este recurso já está reservado em parte desse horário.');
        expect(buttonByText(document.body, 'Confirmar reserva')).toBeTruthy();
        expect(availability).toHaveBeenCalledTimes(2);
    });

    describe('quando outra pessoa fica com o recurso', () => {
        const conflict = new HttpErrorResponse({ status: 409, error: { code: 'reservation.conflict', detail: 'Este recurso já está reservado em parte desse horário.' } });
        const taken: FloorAvailability = { ...AVAILABILITY, resources: AVAILABILITY.resources.map((resource) => ({ ...resource, available: resource.id !== cabin.id })) };

        async function confirmTakenResource() {
            const answers = [AVAILABILITY, taken];
            const rendered = await renderWithSelection({ availability: () => of(answers.shift() ?? taken), create: () => throwError(() => conflict) });
            buttonByText(rendered.element, 'Revisar e reservar').click();
            await rendered.fixture.whenStable();
            buttonByText(document.body, 'Confirmar reserva').click();
            await rendered.settle();
            return rendered;
        }

        it('mantém o pedido e o motivo no diálogo, sem permitir confirmar de novo', async () => {
            const { page, create } = await confirmTakenResource();

            expect(page.selectedId()).toBeNull();
            expect(document.body.querySelector('.reserve-summary')?.textContent).toContain('Cabine de estudo');
            expect(document.body.textContent).toContain('Este recurso já está reservado em parte desse horário.');
            expect(buttonByText(document.body, 'Confirmar reserva').disabled).toBe(true);
            expect(create).toHaveBeenCalledTimes(1);
        });

        it('revisa o recurso escolhido em seguida, sem o motivo anterior', async () => {
            const { fixture, element, page } = await confirmTakenResource();
            buttonByText(document.body, 'Voltar').click();
            await fixture.whenStable();

            page.select({ id: 'd5', externalId: 'DESK-RDAF-00005', name: 'DESK-RDAF-00005', type: 'Desk', available: true });
            await fixture.whenStable();
            buttonByText(element, 'Revisar e reservar').click();
            await fixture.whenStable();

            expect(document.body.querySelector('.reserve-summary')?.textContent).toContain('Mesa RDAF-00005');
            expect(document.body.textContent).not.toContain('Este recurso já está reservado em parte desse horário.');
            expect(buttonByText(document.body, 'Confirmar reserva').disabled).toBe(false);
        });
    });
});

describe('ReservePage: última escolha', () => {
    beforeEach(() => vi.useFakeTimers({ now: MONDAY_9H, toFake: ['Date'] }));
    afterEach(() => vi.useRealTimers());

    it('volta ao último edifício e andar escolhidos', async () => {
        localStorage.setItem('saea:reserve-selection', JSON.stringify({ buildingId: 'p1', floorId: 'f2' }));

        const { page } = await renderReservePage({ floors: [GROUND_FLOOR, FIRST_FLOOR] });

        expect(page.buildingId()).toBe('p1');
        expect(page.floorId()).toBe('f2');
    });

    it('guarda a escolha do andar para a próxima visita', async () => {
        const { fixture, page } = await renderReservePage({ floors: [GROUND_FLOOR, FIRST_FLOOR] });

        page.floorId.set('f1');
        await fixture.whenStable();

        expect(JSON.parse(localStorage.getItem('saea:reserve-selection')!)).toEqual({ buildingId: 'p1', floorId: 'f1' });
    });

    it('ignora uma escolha lembrada que não existe mais', async () => {
        localStorage.setItem('saea:reserve-selection', JSON.stringify({ buildingId: 'p1', floorId: 'removido' }));

        const { page } = await renderReservePage({ floors: [GROUND_FLOOR, FIRST_FLOOR] });

        expect(page.floorId()).toBeNull();
    });
});
