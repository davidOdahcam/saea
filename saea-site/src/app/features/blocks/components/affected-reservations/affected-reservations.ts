import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ManagedReservation } from '@/app/features/moderation/models/moderation.model';
import { ReservationStatusTag } from '@/app/features/reservations/components/reservation-status-tag/reservation-status-tag';
import { reservationCode, reservationPlace, reservationTitle } from '@/app/features/reservations/utils/reservation-display';

@Component({
    selector: 'app-affected-reservations',
    imports: [DatePipe, ReservationStatusTag],
    template: `
        <ul class="affected">
            @for (item of items(); track item.reservation.id) {
                <li class="affected__item">
                    <div class="affected__header">
                        <span class="affected__title"
                            >{{ item.title }} <span class="affected__muted">{{ item.code }}</span></span
                        >
                        <app-reservation-status-tag [status]="item.reservation.status" />
                    </div>
                    <span class="affected__muted">{{ item.place }}</span>
                    <span class="affected__muted"> {{ item.reservation.start | date: "EEE, dd/MM 'das' HH:mm" }} às {{ item.reservation.end | date: 'HH:mm' }} · {{ item.reservation.userName }} </span>
                </li>
            }
        </ul>
    `,
    styles: `
        .affected {
            display: flex;
            flex-direction: column;
            gap: 0.5rem;
            max-height: 20rem;
            margin: 0;
            padding: 0;
            overflow-y: auto;
            list-style: none;
        }
        .affected__item {
            display: flex;
            flex-direction: column;
            gap: 0.15rem;
            padding: 0.6rem 0.75rem;
            border: 1px solid var(--surface-border);
            border-radius: var(--content-border-radius, 0.5rem);
        }
        .affected__header {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 0.5rem;
        }
        .affected__title {
            font-weight: 600;
        }
        .affected__muted {
            color: var(--text-color-secondary);
            font-size: 0.85rem;
            font-weight: 400;
        }
    `,
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class AffectedReservations {
    readonly reservations = input<readonly ManagedReservation[]>([]);

    protected readonly items = computed(() => this.reservations().map((reservation) => ({ reservation, title: reservationTitle(reservation), code: reservationCode(reservation), place: reservationPlace(reservation) })));
}
