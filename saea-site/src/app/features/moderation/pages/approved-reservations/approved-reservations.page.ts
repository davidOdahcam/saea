import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { DatePicker } from 'primeng/datepicker';
import { Dialog } from 'primeng/dialog';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { TableModule } from 'primeng/table';
import { Textarea } from 'primeng/textarea';
import { finalize } from 'rxjs';
import { apiErrorMessage } from '@/app/core/http/api-error';
import { ManagedReservation } from '@/app/features/moderation/models/moderation.model';
import { ModerationService } from '@/app/features/moderation/services/moderation.service';
import { ReservationStatusTag } from '@/app/features/reservations/components/reservation-status-tag/reservation-status-tag';
import { reservationCode, reservationPlace, reservationTitle } from '@/app/features/reservations/utils/reservation-display';
import { EmptyState } from '@/app/shared/components/empty-state/empty-state';
import { Loader } from '@/app/shared/components/loader/loader';
import { Breadcrumb, PageHero } from '@/app/shared/components/page-hero/page-hero';
import { addDays, businessTimeOf, calendarDateFromPicker, toUtc } from '@/app/shared/utils/business-time';
import { foldText } from '@/app/shared/utils/text';

/** Mesmo limite da API. */
const MAX_REASON_LENGTH = 500;

interface ApprovedItem {
    reservation: ManagedReservation;
    title: string;
    code: string;
    place: string;
    attendance: string | null;
    search: string;
}

function describeAttendance(reservation: ManagedReservation, now: number): string | null {
    switch (reservation.status) {
        case 'InProgress':
            return reservation.checkedInAt ? `Check-in às ${businessTimeOf(reservation.checkedInAt)}` : null;
        case 'NoShow':
            return 'Sem check-in: o horário foi liberado para outras reservas.';
        case 'Approved':
            return new Date(reservation.start).getTime() <= now ? 'Começou; aguardando o check-in' : null;
        default:
            return null;
    }
}

@Component({
    selector: 'app-approved-reservations-page',
    imports: [DatePipe, FormsModule, Button, DatePicker, Dialog, IconField, InputIcon, InputText, Message, TableModule, Textarea, EmptyState, Loader, PageHero, ReservationStatusTag],
    templateUrl: './approved-reservations.page.html',
    styleUrl: './approved-reservations.page.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class ApprovedReservationsPage {
    private readonly moderation = inject(ModerationService);
    private readonly messages = inject(MessageService);
    private readonly destroyRef = inject(DestroyRef);

    protected readonly breadcrumb: Breadcrumb[] = [{ label: 'Operação' }, { label: 'Reservas aprovadas' }];
    protected readonly maxReasonLength = MAX_REASON_LENGTH;

    protected readonly reservations = signal<ManagedReservation[] | null>(null);
    protected readonly query = signal('');
    protected readonly range = signal<Date[] | null>(null);

    protected readonly revoking = signal<ApprovedItem | null>(null);
    protected readonly reason = signal('');
    protected readonly revokeError = signal<string | null>(null);
    protected readonly submitting = signal(false);

    private readonly items = computed<ApprovedItem[]>(() => {
        const now = Date.now();
        return (this.reservations() ?? []).map((reservation) => {
            const title = reservationTitle(reservation);
            const code = reservationCode(reservation);
            const place = reservationPlace(reservation);
            return {
                reservation,
                title,
                code,
                place,
                attendance: describeAttendance(reservation, now),
                search: foldText([title, code, place, reservation.buildingCode, reservation.userName, reservation.userEmail].join(' '))
            };
        });
    });

    protected readonly filtered = computed(() => {
        const query = foldText(this.query().trim());
        return this.items().filter((item) => item.search.includes(query));
    });

    constructor() {
        this.load();
    }

    protected onRangeChange(range: Date[] | null): void {
        this.range.set(range);
        const complete = range?.length === 2 && range[0] && range[1];
        if (!range || range.every((day) => !day) || complete) this.load();
    }

    protected load(): void {
        const [first, last] = this.range() ?? [];
        const from = first ? toUtc(calendarDateFromPicker(first), '00:00') : null;
        const to = first && last ? toUtc(addDays(calendarDateFromPicker(last), 1), '00:00') : null;

        this.reservations.set(null);
        this.moderation
            .approved(from, to)
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
                next: (reservations) => this.reservations.set(reservations),
                error: () => this.reservations.set([])
            });
    }

    protected askRevoke(item: ApprovedItem): void {
        this.reason.set('');
        this.revokeError.set(null);
        this.revoking.set(item);
    }

    protected closeRevoke(): void {
        if (!this.submitting()) this.revoking.set(null);
    }

    protected confirmRevoke(): void {
        const item = this.revoking();
        const reason = this.reason().trim();
        if (!item) return;
        if (!reason) {
            this.revokeError.set('Informe o motivo da revogação.');
            return;
        }

        this.submitting.set(true);
        this.revokeError.set(null);
        this.moderation
            .revoke(item.reservation.id, reason)
            .pipe(
                finalize(() => this.submitting.set(false)),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe({
                next: () => {
                    this.revoking.set(null);
                    this.reservations.update((list) => list?.filter((r) => r.id !== item.reservation.id) ?? null);
                    this.messages.add({
                        severity: 'success',
                        summary: 'Reserva revogada',
                        detail: `${item.reservation.userName} verá o motivo, e o horário ficou livre.`,
                        life: 5000
                    });
                },
                error: (error: unknown) => this.revokeError.set(apiErrorMessage(error))
            });
    }
}
