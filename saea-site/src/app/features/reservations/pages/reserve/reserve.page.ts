import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, InjectionToken, linkedSignal, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { DatePicker } from 'primeng/datepicker';
import { Dialog } from 'primeng/dialog';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { Textarea } from 'primeng/textarea';
import { catchError, debounceTime, finalize, interval, map, Observable, of, scan, startWith, switchMap } from 'rxjs';
import { apiErrorCode, apiErrorMessage } from '@/app/core/http/api-error';
import { Building, Floor } from '@/app/features/buildings/models/building.model';
import { BuildingService } from '@/app/features/buildings/services/building.service';
import { AttendanceNotice } from '@/app/features/reservations/components/attendance-notice/attendance-notice';
import { FloorAvailability, ResourceAvailability } from '@/app/features/reservations/models/reservation.model';
import { ReservationService } from '@/app/features/reservations/services/reservation.service';
import { readReserveSelection, saveReserveSelection } from '@/app/features/reservations/utils/reserve-selection';
import { closedWeekDays, durations, formatDuration, lastBookableDay, nextOpenDay, startTimes } from '@/app/features/reservations/utils/reservation-schedule';
import { FloorMap } from '@/app/shared/components/floor-map/floor-map';
import { capacityLabel, MapResource, resourceCode, resourceName } from '@/app/shared/components/floor-map/map-resource';
import { ResourceList } from '@/app/shared/components/floor-map/resource-list';
import { Breadcrumb, PageHero } from '@/app/shared/components/page-hero/page-hero';
import { businessToday, calendarDateFromPicker, CalendarDate, toPickerDate, toUtc } from '@/app/shared/utils/business-time';

const DEFAULT_DURATION = 60;

/** Mesmo limite da API. */
const MAX_NOTES_LENGTH = 1000;

export const AVAILABILITY_DEBOUNCE_MS = new InjectionToken<number>('AVAILABILITY_DEBOUNCE_MS', { factory: () => 250 });

interface AvailabilityQuery {
    buildingId: string;
    floorId: string;
    start: Date;
    durationMinutes: number;
    /** Muda para consultar de novo o mesmo período (ex.: depois de uma reserva). */
    version: number;
}

/** Durante uma nova consulta do mesmo andar, os dados anteriores continuam na tela. */
interface AvailabilityState {
    loading: boolean;
    floorId: string | null;
    data: FloorAvailability | null;
    error: string | null;
}

const IDLE: AvailabilityState = { loading: false, floorId: null, data: null, error: null };

interface ReservationReview {
    resource: ResourceAvailability;
    name: string;
    code: string;
    capacity: string | null;
}

@Component({
    selector: 'app-reserve-page',
    imports: [DatePipe, FormsModule, Button, DatePicker, Dialog, Message, Select, Textarea, AttendanceNotice, FloorMap, PageHero, ResourceList],
    templateUrl: './reserve.page.html',
    styleUrl: './reserve.page.scss',
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { '[class.reserve-page--selected]': 'selected() !== null' }
})
export class ReservePage {
    private readonly buildingService = inject(BuildingService);
    private readonly reservationService = inject(ReservationService);
    private readonly messages = inject(MessageService);
    private readonly debounceMs = inject(AVAILABILITY_DEBOUNCE_MS);

    protected readonly breadcrumb: Breadcrumb[] = [{ label: 'Reservas' }, { label: 'Nova reserva' }];

    private readonly remembered = readReserveSelection();

    protected readonly buildings = toSignal(this.buildingService.list().pipe(catchError(() => of<Building[]>([]))), { initialValue: null });
    protected readonly buildingId = linkedSignal<Building[] | null, string | null>({
        source: this.buildings,
        computation: (buildings, previous) => keepOrSingle(buildings ?? [], previous?.value ?? this.remembered.buildingId)
    });
    protected readonly building = computed(() => this.buildings()?.find((b) => b.id === this.buildingId()) ?? null);

    protected readonly floors = toSignal(
        toObservable(this.buildingId).pipe(
            switchMap((id) =>
                id
                    ? this.buildingService.listFloors(id).pipe(
                          startWith<Floor[]>([]),
                          catchError(() => of<Floor[]>([]))
                      )
                    : of<Floor[]>([])
            )
        ),
        { initialValue: [] }
    );
    protected readonly floorId = linkedSignal<Floor[], string | null>({
        source: this.floors,
        computation: (floors, previous) => keepOrSingle(floors, previous?.value ?? this.remembered.floorId)
    });
    protected readonly floor = computed(() => this.floors().find((f) => f.id === this.floorId()) ?? null);

    protected readonly date = linkedSignal<Building | null, CalendarDate | null>({
        source: this.building,
        computation: (building, previous) => {
            if (!building) return null;
            const kept = previous?.value;
            return kept && startTimes(building, kept).length > 0 ? kept : nextOpenDay(building);
        }
    });

    protected readonly pickerDate = computed(() => {
        const date = this.date();
        return date ? toPickerDate(date) : null;
    });
    protected readonly minDate = computed(() => toPickerDate(businessToday()));
    protected readonly maxDate = computed(() => {
        const building = this.building();
        return building ? toPickerDate(lastBookableDay(building)) : null;
    });
    protected readonly disabledDays = computed(() => {
        const building = this.building();
        return building ? closedWeekDays(building) : [];
    });

    /**
     * Relógio da tela, atualizado a cada 15 segundos para os horários de hoje não ficarem para trás:
     * com atualizações espaçadas, a tela chegaria a oferecer um início que a API já recusa pela antecedência.
     */
    private readonly now = toSignal(interval(15_000).pipe(map(() => new Date())), { initialValue: new Date() });

    protected readonly startOptions = computed(() => {
        const building = this.building();
        const date = this.date();
        return building && date ? startTimes(building, date, this.now()) : [];
    });
    protected readonly start = linkedSignal<string[], string | null>({
        source: this.startOptions,
        computation: (options, previous) => (previous?.value && options.includes(previous.value) ? previous.value : (options[0] ?? null))
    });

    protected readonly durationOptions = computed(() => {
        const building = this.building();
        const date = this.date();
        const start = this.start();
        return building && date && start ? durations(building, date, start).map((minutes) => ({ label: formatDuration(minutes), value: minutes })) : [];
    });
    protected readonly duration = linkedSignal<{ value: number }[], number | null>({
        source: this.durationOptions,
        computation: (options, previous) => {
            const values = options.map((option) => option.value);
            if (previous?.value && values.includes(previous.value)) return previous.value;
            return values.includes(DEFAULT_DURATION) ? DEFAULT_DURATION : (values[0] ?? null);
        }
    });

    protected readonly period = computed(() => {
        const date = this.date();
        const start = this.start();
        const duration = this.duration();
        return date && start && duration ? { start: toUtc(date, start), durationMinutes: duration } : null;
    });

    private readonly version = signal(0);
    private readonly query = computed<AvailabilityQuery | null>(
        () => {
            const buildingId = this.buildingId();
            const floorId = this.floor()?.id;
            const period = this.period();
            const version = this.version();
            return buildingId && floorId && period ? { buildingId, floorId, ...period, version } : null;
        },
        { equal: sameQuery }
    );

    protected readonly availability = toSignal(
        toObservable(this.query).pipe(
            debounceTime(this.debounceMs),
            switchMap((query) => (query ? this.loadAvailability(query) : of(IDLE))),
            scan((previous, next) => (next.loading ? { ...next, data: previous.floorId === next.floorId ? previous.data : null } : next), IDLE)
        ),
        { initialValue: IDLE }
    );

    protected readonly resources = computed<MapResource[]>(() => this.availability().data?.resources.map((r) => ({ id: r.id, externalId: r.externalId, name: r.name, type: r.type, available: r.available, capacity: r.capacity })) ?? []);
    protected readonly availableCount = computed(() => this.resources().filter((r) => r.available).length);
    protected readonly emptyList = computed(() => {
        const availability = this.availability();
        if (!this.floor()) return { title: 'Nenhum andar escolhido.', description: 'Selecione um andar para ver as salas e mesas.' };
        if (availability.loading) return { title: 'Consultando a disponibilidade...', description: '' };
        if (availability.error) return { title: 'Disponibilidade não consultada.', description: 'Veja o motivo no aviso da planta.' };
        return { title: 'Nenhum recurso encontrado.', description: 'Este andar não tem recursos reserváveis.' };
    });

    protected readonly selectedId = linkedSignal<MapResource[], string | null>({
        source: this.resources,
        computation: (resources, previous) => (previous?.value && resources.some((r) => r.id === previous.value && r.available) ? previous.value : null)
    });
    protected readonly selected = computed(() => this.availability().data?.resources.find((r) => r.id === this.selectedId()) ?? null);
    protected readonly selectedName = computed(() => {
        const selected = this.selected();
        return selected ? resourceName(selected) : '';
    });
    protected readonly selectedCode = computed(() => {
        const selected = this.selected();
        return selected ? resourceCode(selected) : '';
    });
    protected readonly selectedCapacity = computed(() => {
        const selected = this.selected();
        return selected ? capacityLabel(selected) : null;
    });

    protected readonly periodEnd = computed(() => {
        const period = this.period();
        return period ? new Date(period.start.getTime() + period.durationMinutes * 60_000) : null;
    });
    protected readonly durationLabel = computed(() => formatDuration(this.period()?.durationMinutes ?? 0));
    protected readonly cutoffLabel = computed(() => formatDuration(this.building()?.policy.cancellationCutoffMinutes ?? 0));
    protected readonly attendanceRule = computed(() => {
        const policy = this.building()?.policy;
        if (!policy) return '';
        const days = (count: number) => `${count} ${count === 1 ? 'dia' : 'dias'}`;
        return (
            `Ao chegar, faça o check-in pelo QR Code do espaço, de ${formatDuration(policy.checkInOpensBeforeMinutes)} antes até ${formatDuration(policy.checkInClosesAfterMinutes)} depois do início. ` +
            `Sem check-in, o horário é liberado para outras pessoas e a reserva conta como não comparecimento; ${policy.noShowLimit} em ${days(policy.noShowWindowDays)} suspendem as novas reservas por ${days(policy.suspensionDays)}.`
        );
    });

    protected readonly confirmationOpen = signal(false);
    /**
     * Pedido mostrado no diálogo, fixado ao abrir: um conflito atualiza a planta por trás dele e desfaz
     * a escolha, mas o pedido recusado e o motivo da recusa precisam continuar à vista.
     */
    protected readonly review = signal<ReservationReview | null>(null);
    protected readonly notes = signal('');
    protected readonly submitting = signal(false);
    protected readonly submitError = signal<string | null>(null);
    protected readonly maxNotesLength = MAX_NOTES_LENGTH;

    constructor() {
        effect(() => {
            const buildingId = this.buildingId();
            if (buildingId) saveReserveSelection({ buildingId, floorId: this.floorId() });
        });
    }

    protected onDateSelected(value: Date | null): void {
        this.date.set(value ? calendarDateFromPicker(value) : null);
    }

    protected select(resource: MapResource): void {
        this.selectedId.set(resource.id);
    }

    protected openConfirmation(resource: ResourceAvailability): void {
        this.submitError.set(null);
        this.review.set({ resource, name: resourceName(resource), code: resourceCode(resource), capacity: capacityLabel(resource) });
        this.confirmationOpen.set(true);
    }

    protected confirm(): void {
        const resource = this.selected();
        const period = this.period();
        if (!resource || !period || this.submitting()) return;

        this.submitting.set(true);
        this.submitError.set(null);
        this.reservationService
            .create({ resourceType: resource.type, resourceId: resource.id, start: period.start.toISOString(), durationMinutes: period.durationMinutes, notes: this.notes().trim() || null })
            .pipe(finalize(() => this.submitting.set(false)))
            .subscribe({
                next: () => {
                    this.confirmationOpen.set(false);
                    this.notes.set('');
                    this.messages.add({
                        severity: 'success',
                        summary: 'Reserva solicitada',
                        detail: `${resourceName(resource)} ficou pendente até a análise do gestor. Acompanhe em Minhas reservas.`,
                        life: 6000
                    });
                    this.version.update((v) => v + 1);
                },
                error: (error: unknown) => {
                    this.submitError.set(apiErrorMessage(error));
                    if (apiErrorCode(error) === 'reservation.conflict') this.version.update((v) => v + 1);
                }
            });
    }

    protected explainUnavailable(resource: MapResource): void {
        const name = resourceName(resource);
        const blocked = this.availability().data?.resources.find((r) => r.id === resource.id)?.reason === 'Blocked';
        this.messages.add({
            severity: 'warn',
            summary: 'Indisponível neste horário',
            detail: blocked ? `Há um bloqueio para ${name} nesse período. Escolha outro horário ou outro recurso.` : `Já existe uma reserva para ${name} nesse período. Escolha outro horário ou outro recurso.`,
            life: 5000
        });
    }

    private loadAvailability(query: AvailabilityQuery): Observable<AvailabilityState> {
        return this.reservationService.availability(query.buildingId, query.floorId, query.start, query.durationMinutes).pipe(
            map((data): AvailabilityState => ({ loading: false, floorId: query.floorId, data, error: null })),
            catchError((error: unknown) => of<AvailabilityState>({ loading: false, floorId: query.floorId, data: null, error: apiErrorMessage(error) })),
            startWith<AvailabilityState>({ loading: true, floorId: query.floorId, data: null, error: null })
        );
    }
}

function keepOrSingle(options: readonly { id: string }[], previous: string | null | undefined): string | null {
    if (previous && options.some((option) => option.id === previous)) return previous;
    return options.length === 1 ? options[0].id : null;
}

function sameQuery(a: AvailabilityQuery | null, b: AvailabilityQuery | null): boolean {
    if (a === null || b === null) return a === b;
    return a.buildingId === b.buildingId && a.floorId === b.floorId && a.start.getTime() === b.start.getTime() && a.durationMinutes === b.durationMinutes && a.version === b.version;
}
