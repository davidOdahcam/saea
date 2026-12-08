import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { interval, map } from 'rxjs';
import { ReservationStatusTag } from '@/app/features/reservations/components/reservation-status-tag/reservation-status-tag';
import { Reservation } from '@/app/features/reservations/models/reservation.model';
import { checkInHint, describeTimeUntil, nextReservation, reservationCode, reservationPlace, reservationTitle } from '@/app/features/reservations/utils/reservation-display';

@Component({
    selector: 'app-next-reservation',
    imports: [DatePipe, ReservationStatusTag],
    template: `
        @if (view(); as next) {
            <section class="next-reservation" aria-labelledby="next-reservation-title">
                <span class="next-reservation__icon" aria-hidden="true"><i class="pi pi-clock"></i></span>
                <div class="next-reservation__body">
                    <div class="next-reservation__header">
                        <h2 id="next-reservation-title" class="next-reservation__eyebrow">Próxima reserva</h2>
                        <app-reservation-status-tag [status]="next.reservation.status" />
                    </div>
                    <p class="next-reservation__title">
                        {{ next.title }} <span class="next-reservation__code">{{ next.code }}</span>
                    </p>
                    <p class="next-reservation__line">{{ next.place }}</p>
                    <p class="next-reservation__line">{{ next.reservation.start | date: "EEEE, d 'de' MMMM" }}, das {{ next.reservation.start | date: 'HH:mm' }} às {{ next.reservation.end | date: 'HH:mm' }}</p>
                    <p class="next-reservation__countdown">{{ next.countdown }}</p>
                    @if (next.reservation.status === 'Pending') {
                        <p class="next-reservation__line">Aguardando a análise do gestor.</p>
                    }
                    @if (next.checkIn; as hint) {
                        <p class="next-reservation__line next-reservation__check-in" [class.next-reservation__check-in--open]="hint.open">
                            <i [class]="hint.icon" aria-hidden="true"></i>
                            {{ hint.text }}
                        </p>
                    }
                </div>
            </section>
        }
    `,
    styles: `
        .next-reservation {
            display: flex;
            gap: 1rem;
            margin-bottom: 2rem;
            padding: 1.25rem 1.5rem;
            border: 1px solid var(--p-primary-200);
            border-radius: var(--content-border-radius, 0.5rem);
            background: color-mix(in srgb, var(--p-primary-500) 8%, var(--surface-card));
        }
        .next-reservation__icon {
            display: flex;
            flex-shrink: 0;
            align-items: center;
            justify-content: center;
            width: 2.75rem;
            height: 2.75rem;
            border-radius: 50%;
            background: var(--p-primary-color);
            color: var(--p-primary-contrast-color);
            font-size: 1.25rem;
        }
        .next-reservation__body {
            display: flex;
            flex: 1;
            flex-direction: column;
            gap: 0.3rem;
            min-width: 0;
        }
        .next-reservation__header {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 0.5rem;
        }
        .next-reservation__eyebrow {
            margin: 0;
            color: var(--p-primary-color);
            font-size: 0.8rem;
            font-weight: 700;
            letter-spacing: 0.04em;
            text-transform: uppercase;
        }
        .next-reservation__title {
            margin: 0;
            font-size: 1.2rem;
            font-weight: 600;
        }
        .next-reservation__code,
        .next-reservation__line {
            color: var(--p-surface-600);
        }
        :host-context(.app-dark) .next-reservation__code,
        :host-context(.app-dark) .next-reservation__line {
            color: var(--text-color-secondary);
        }
        .next-reservation__code {
            font-size: 0.9rem;
            font-weight: 400;
        }
        .next-reservation__line {
            margin: 0;
        }
        .next-reservation__countdown {
            margin: 0.25rem 0 0;
            font-size: 1.05rem;
            font-weight: 600;
        }
        .next-reservation__check-in {
            display: flex;
            align-items: baseline;
            gap: 0.5rem;
        }
        .next-reservation__line.next-reservation__check-in--open,
        :host-context(.app-dark) .next-reservation__line.next-reservation__check-in--open {
            color: var(--p-primary-color);
            font-weight: 600;
        }
    `,
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class NextReservation {
    readonly reservations = input<readonly Reservation[]>([]);

    private readonly now = toSignal(interval(30_000).pipe(map(() => new Date())), { initialValue: new Date() });

    protected readonly view = computed(() => {
        const now = this.now();
        const reservation = nextReservation(this.reservations(), now);
        if (!reservation) return null;

        const start = new Date(reservation.start).getTime();
        const countdown = start > now.getTime() ? `Começa em ${describeTimeUntil(start - now.getTime())}` : `Termina em ${describeTimeUntil(new Date(reservation.end).getTime() - now.getTime())}`;
        return { reservation, countdown, checkIn: checkInHint(reservation, now), title: reservationTitle(reservation), code: reservationCode(reservation), place: reservationPlace(reservation) };
    });
}
