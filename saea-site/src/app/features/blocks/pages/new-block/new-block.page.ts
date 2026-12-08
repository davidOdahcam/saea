import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, InjectionToken, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MessageService } from 'primeng/api';
import { Button, ButtonDirective, ButtonLabel } from 'primeng/button';
import { Checkbox } from 'primeng/checkbox';
import { DatePicker } from 'primeng/datepicker';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { SelectButton } from 'primeng/selectbutton';
import { Textarea } from 'primeng/textarea';
import { catchError, debounceTime, finalize, map, Observable, of, startWith, switchMap } from 'rxjs';
import { apiErrorMessage } from '@/app/core/http/api-error';
import { AffectedReservations } from '@/app/features/blocks/components/affected-reservations/affected-reservations';
import { AffectedReservationsResult, Block, BlockScope, BlockTargetType } from '@/app/features/blocks/models/block.model';
import { BlockService } from '@/app/features/blocks/services/block.service';
import { BLOCK_TARGET_LABELS } from '@/app/features/blocks/utils/block-display';
import { Building, Floor, FloorResources } from '@/app/features/buildings/models/building.model';
import { BuildingService } from '@/app/features/buildings/services/building.service';
import { ManagedReservation } from '@/app/features/moderation/models/moderation.model';
import { resourceCode, resourceName } from '@/app/shared/components/floor-map/map-resource';
import { Breadcrumb, PageHero } from '@/app/shared/components/page-hero/page-hero';
import { businessMinutesNow, businessToday, calendarDateFromPicker, CalendarDate, fromMinutes, toPickerDate, toUtc } from '@/app/shared/utils/business-time';

/** Mesmo limite da API. */
const MAX_REASON_LENGTH = 500;

const START_TIMES = Array.from({ length: 48 }, (_, i) => fromMinutes(i * 30));
const END_TIMES = [...START_TIMES.slice(1), '24:00'];

export const BLOCK_PREVIEW_DEBOUNCE_MS = new InjectionToken<number>('BLOCK_PREVIEW_DEBOUNCE_MS', { factory: () => 300 });

interface Option {
    label: string;
    value: string;
}

interface AffectedPreview {
    loading: boolean;
    items: ManagedReservation[];
    error: string | null;
}

const NO_PREVIEW: AffectedPreview = { loading: false, items: [], error: null };

@Component({
    selector: 'app-new-block-page',
    imports: [DatePipe, FormsModule, RouterLink, Button, ButtonDirective, ButtonLabel, Checkbox, DatePicker, Message, Select, SelectButton, Textarea, AffectedReservations, PageHero],
    templateUrl: './new-block.page.html',
    styleUrl: './new-block.page.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class NewBlockPage {
    private readonly buildingService = inject(BuildingService);
    private readonly blockService = inject(BlockService);
    private readonly messages = inject(MessageService);
    private readonly router = inject(Router);
    private readonly destroyRef = inject(DestroyRef);
    private readonly previewDebounceMs = inject(BLOCK_PREVIEW_DEBOUNCE_MS);

    protected readonly breadcrumb: Breadcrumb[] = [{ label: 'Operação' }, { label: 'Bloqueios', route: '/manager/blocks' }, { label: 'Novo bloqueio' }];
    protected readonly maxReasonLength = MAX_REASON_LENGTH;
    protected readonly typeOptions = (['Building', 'Room', 'Desk'] as BlockTargetType[]).map((value) => ({ label: BLOCK_TARGET_LABELS[value], value }));
    protected readonly startTimes = START_TIMES;
    protected readonly endTimes = END_TIMES;
    protected readonly minDate = toPickerDate(businessToday());

    protected readonly targetType = signal<BlockTargetType>('Room');

    protected readonly buildings = toSignal(this.buildingService.listManaged().pipe(catchError(() => of<Building[]>([]))), { initialValue: [] });
    protected readonly buildingId = linkedSignal<Building[], string | null>({ source: this.buildings, computation: (list, previous) => keepOrSingle(list, previous?.value) });
    protected readonly building = computed(() => this.buildings().find((b) => b.id === this.buildingId()) ?? null);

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
    protected readonly floorId = linkedSignal<Floor[], string | null>({ source: this.floors, computation: (list, previous) => keepOrSingle(list, previous?.value) });
    protected readonly floor = computed(() => this.floors().find((f) => f.id === this.floorId()) ?? null);

    private readonly resources = toSignal(
        toObservable(computed(() => ({ buildingId: this.buildingId(), floorId: this.floorId() }))).pipe(
            switchMap(({ buildingId, floorId }) => (buildingId && floorId ? this.buildingService.getFloorResources(buildingId, floorId).pipe(catchError(() => of<FloorResources | null>(null))) : of<FloorResources | null>(null)))
        ),
        { initialValue: null }
    );

    protected readonly roomOptions = computed<Option[]>(() =>
        (this.resources()?.rooms ?? [])
            .filter((room) => room.isReservable || room.desks.some((desk) => desk.isReservable))
            .map((room) => ({ label: `${room.name} (${resourceCode({ id: room.id, externalId: room.externalId, name: room.name, type: 'Room', available: true })})`, value: room.id }))
    );

    protected readonly deskGroups = computed(() =>
        (this.resources()?.rooms ?? [])
            .map((room) => ({
                label: room.name,
                items: room.desks.filter((desk) => desk.isReservable).map((desk) => ({ label: resourceName({ id: desk.id, externalId: desk.externalId, name: desk.name, type: 'Desk', available: true }), value: desk.id }))
            }))
            .filter((group) => group.items.length > 0)
    );

    protected readonly resourceId = linkedSignal<string[], string | null>({
        source: computed(() => (this.targetType() === 'Room' ? this.roomOptions().map((o) => o.value) : this.deskGroups().flatMap((g) => g.items.map((i) => i.value)))),
        computation: (ids, previous) => (previous?.value && ids.includes(previous.value) ? previous.value : null)
    });

    protected readonly targetId = computed(() => (this.targetType() === 'Building' ? this.buildingId() : this.resourceId()));
    protected readonly targetLabel = computed(() => {
        const type = this.targetType();
        if (type === 'Building') return this.building()?.name ?? null;
        const options = type === 'Room' ? this.roomOptions() : this.deskGroups().flatMap((g) => g.items);
        return options.find((o) => o.value === this.resourceId())?.label ?? null;
    });

    protected readonly startDate = signal<Date | null>(this.minDate);
    protected readonly startTime = signal<string>(fromMinutes(Math.min(Math.ceil((businessMinutesNow() + 1) / 30) * 30, 23 * 60 + 30)));
    protected readonly endDate = signal<Date | null>(this.minDate);
    protected readonly endTime = signal<string>('24:00');

    protected readonly period = computed(() => {
        const startDate = this.startDate();
        const endDate = this.endDate();
        if (!startDate || !endDate) return null;
        return { start: toUtc(day(startDate), this.startTime()), end: toUtc(day(endDate), this.endTime()) };
    });
    protected readonly periodError = computed(() => {
        const period = this.period();
        if (!period) return null;
        if (period.end <= period.start) return 'O fim do bloqueio deve ser posterior ao início.';
        if (period.end.getTime() <= Date.now()) return 'O bloqueio precisa terminar no futuro.';
        return null;
    });

    private readonly scope = computed<BlockScope | null>(
        () => {
            const targetId = this.targetId();
            const period = this.period();
            if (!targetId || !period || this.periodError()) return null;
            return { targetType: this.targetType(), targetId, start: period.start.toISOString(), end: period.end.toISOString() };
        },
        { equal: (a, b) => JSON.stringify(a) === JSON.stringify(b) }
    );

    protected readonly affected = toSignal(
        toObservable(this.scope).pipe(
            debounceTime(this.previewDebounceMs),
            switchMap((scope) => (scope ? this.loadPreview(scope) : of(NO_PREVIEW)))
        ),
        { initialValue: NO_PREVIEW }
    );

    protected readonly resolveAffected = signal(true);

    protected readonly reason = signal('');
    protected readonly submitting = signal(false);
    protected readonly submitError = signal<string | null>(null);

    protected readonly canSubmit = computed(() => !!this.targetId() && !!this.period() && !this.periodError() && this.reason().trim().length > 0 && !this.submitting());

    protected submit(): void {
        const targetId = this.targetId();
        const period = this.period();
        if (!targetId || !period || !this.canSubmit()) return;

        this.submitting.set(true);
        this.submitError.set(null);
        const resolve = this.resolveAffected() && this.affected().items.length > 0;
        this.blockService
            .create({ targetType: this.targetType(), targetId, start: period.start.toISOString(), end: period.end.toISOString(), reason: this.reason().trim() })
            .pipe(
                switchMap((block) => (resolve ? this.resolve(block) : of({ block, result: null, resolveError: null }))),
                finalize(() => this.submitting.set(false)),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe({
                next: ({ block, result, resolveError }) => {
                    const target = this.targetLabel() ?? block.targetName;
                    const handled = result ? ` ${plural(result.revoked, 'reserva revogada', 'reservas revogadas')} e ${plural(result.rejected, 'pedido rejeitado', 'pedidos rejeitados')}.` : '';
                    this.messages.add({ severity: 'success', summary: 'Bloqueio criado', detail: `${target} não aceitará reservas no período.${handled}`, life: 6000 });
                    if (resolveError) this.messages.add({ severity: 'warn', summary: 'Reservas afetadas não tratadas', detail: `${resolveError} Trate-as pela lista de bloqueios.`, life: 8000 });
                    void this.router.navigateByUrl('/manager/blocks');
                },
                error: (error: unknown) => this.submitError.set(apiErrorMessage(error))
            });
    }

    private loadPreview(scope: BlockScope): Observable<AffectedPreview> {
        return this.blockService.preview(scope).pipe(
            map((items): AffectedPreview => ({ loading: false, items, error: null })),
            catchError((error: unknown) => of<AffectedPreview>({ loading: false, items: [], error: apiErrorMessage(error) })),
            startWith<AffectedPreview>({ loading: true, items: [], error: null })
        );
    }

    /** Uma falha aqui não desfaz o bloqueio criado. */
    private resolve(block: Block): Observable<{ block: Block; result: AffectedReservationsResult | null; resolveError: string | null }> {
        return this.blockService.resolveAffected(block.id).pipe(
            map((result) => ({ block, result, resolveError: null })),
            catchError((error: unknown) => of({ block, result: null, resolveError: apiErrorMessage(error) }))
        );
    }
}

function plural(count: number, singular: string, pluralForm: string): string {
    return `${count} ${count === 1 ? singular : pluralForm}`;
}

function day(date: Date): CalendarDate {
    return calendarDateFromPicker(date);
}

function keepOrSingle(options: readonly { id: string }[], previous: string | null | undefined): string | null {
    if (previous && options.some((option) => option.id === previous)) return previous;
    return options.length === 1 ? options[0].id : null;
}
