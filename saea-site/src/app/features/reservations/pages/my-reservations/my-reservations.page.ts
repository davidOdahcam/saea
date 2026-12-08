import { DatePipe, formatDate } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, LOCALE_ID, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { Button, ButtonDirective, ButtonIcon, ButtonLabel } from 'primeng/button';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { Select } from 'primeng/select';
import { catchError, finalize, interval, map, of } from 'rxjs';
import { ConfirmDialogRole } from '@/app/core/a11y/confirm-dialog-role';
import { Building } from '@/app/features/buildings/models/building.model';
import { BuildingService } from '@/app/features/buildings/services/building.service';
import { AttendanceNotice } from '@/app/features/reservations/components/attendance-notice/attendance-notice';
import { NextReservation } from '@/app/features/reservations/components/next-reservation/next-reservation';
import { ReservationStatusTag } from '@/app/features/reservations/components/reservation-status-tag/reservation-status-tag';
import { RESERVATION_STATUS, RESERVATION_STATUSES } from '@/app/features/reservations/models/reservation-status';
import { Reservation, ReservationStatus } from '@/app/features/reservations/models/reservation.model';
import { ReservationService } from '@/app/features/reservations/services/reservation.service';
import { checkInHint, reservationCode, reservationPlace, reservationTitle } from '@/app/features/reservations/utils/reservation-display';
import { formatDuration } from '@/app/features/reservations/utils/reservation-schedule';
import { EmptyState } from '@/app/shared/components/empty-state/empty-state';
import { Loader } from '@/app/shared/components/loader/loader';
import { Breadcrumb, PageHero } from '@/app/shared/components/page-hero/page-hero';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';
import { foldText } from '@/app/shared/utils/text';

type StatusFilter = ReservationStatus | 'all';

@Component({
    selector: 'app-my-reservations-page',
    imports: [
        DatePipe,
        FormsModule,
        RouterLink,
        Button,
        ButtonDirective,
        ButtonIcon,
        ButtonLabel,
        ConfirmDialog,
        ConfirmDialogRole,
        IconField,
        InputIcon,
        InputText,
        Select,
        AttendanceNotice,
        EmptyState,
        Loader,
        NextReservation,
        PageHero,
        ReservationStatusTag
    ],
    providers: [ConfirmationService],
    templateUrl: './my-reservations.page.html',
    styleUrl: './my-reservations.page.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class MyReservationsPage {
    private readonly reservationService = inject(ReservationService);
    private readonly confirmation = inject(ConfirmationService);
    private readonly messages = inject(MessageService);
    private readonly locale = inject(LOCALE_ID);
    private readonly destroyRef = inject(DestroyRef);

    protected readonly breadcrumb: Breadcrumb[] = [{ label: 'Reservas' }, { label: 'Minhas reservas' }];
    protected readonly statusOptions: { label: string; value: StatusFilter }[] = [{ label: 'Todas as situações', value: 'all' }, ...RESERVATION_STATUSES.map((status) => ({ label: RESERVATION_STATUS[status].label, value: status }))];

    protected readonly reservations = signal<Reservation[] | null>(null);
    protected readonly query = signal('');
    protected readonly status = signal<StatusFilter>('all');
    protected readonly cancellingId = signal<string | null>(null);

    /** Para saber o prazo de cancelamento de cada reserva. */
    private readonly buildings = toSignal(
        inject(BuildingService)
            .list()
            .pipe(catchError(() => of<Building[]>([]))),
        { initialValue: [] }
    );

    /** Para as orientações de check-in acompanharem a hora. */
    private readonly now = toSignal(interval(30_000).pipe(map(() => new Date())), { initialValue: new Date() });

    private readonly items = computed(() => {
        const now = this.now();
        return (this.reservations() ?? []).map((reservation) => {
            const title = reservationTitle(reservation);
            const code = reservationCode(reservation);
            const place = reservationPlace(reservation);
            const cutoffMinutes = this.buildings().find((b) => b.id === reservation.buildingId)?.policy.cancellationCutoffMinutes;
            return {
                reservation,
                title,
                code,
                place,
                cutoff: cutoffMinutes === undefined ? null : formatDuration(cutoffMinutes),
                pastDeadline: reservation.status === 'Approved' && !reservation.canCancel && new Date(reservation.start).getTime() > now.getTime(),
                checkIn: checkInHint(reservation, now),
                search: foldText([title, code, place, reservation.buildingCode].join(' '))
            };
        });
    });

    protected readonly filtered = computed(() => {
        const query = foldText(this.query().trim());
        const status = this.status();
        return this.items().filter((item) => (status === 'all' || item.reservation.status === status) && item.search.includes(query));
    });

    constructor() {
        this.load();
    }

    protected askCancel(item: { reservation: Reservation; title: string; cutoff: string | null }): void {
        const { reservation, title, cutoff } = item;
        const when = `${this.format(reservation.start, "EEEE, d 'de' MMMM")}, das ${this.format(reservation.start, 'HH:mm')} às ${this.format(reservation.end, 'HH:mm')}`;
        const deadline = reservation.status === 'Approved' && cutoff ? ` Reservas aprovadas só podem ser canceladas até ${cutoff} antes do início.` : '';

        this.confirmation.confirm({
            header: 'Cancelar reserva',
            message: `Cancelar a reserva de ${title} em ${when}?${deadline} Esta ação não pode ser desfeita.`,
            icon: 'pi pi-exclamation-triangle',
            acceptLabel: 'Cancelar reserva',
            rejectLabel: 'Manter',
            acceptButtonProps: { severity: 'danger' },
            rejectButtonProps: { severity: 'secondary', text: true },
            accept: () => this.cancel(reservation)
        });
    }

    private cancel(reservation: Reservation): void {
        this.cancellingId.set(reservation.id);
        this.reservationService
            .cancel(reservation.id)
            .pipe(
                finalize(() => this.cancellingId.set(null)),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe({
                next: (updated) => {
                    this.reservations.update((list) => list?.map((r) => (r.id === updated.id ? updated : r)) ?? null);
                    this.messages.add({ severity: 'success', summary: 'Reserva cancelada', detail: `${reservationTitle(updated)} foi cancelada, e o horário ficou livre.`, life: 5000 });
                },
                error: () => this.load()
            });
    }

    private format(value: string, pattern: string): string {
        return formatDate(value, pattern, this.locale, BUSINESS_TIMEZONE_OFFSET);
    }

    private load(): void {
        this.reservationService
            .mine()
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
                next: (reservations) => this.reservations.set(reservations),
                error: () => this.reservations.set([])
            });
    }
}
