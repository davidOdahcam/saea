import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Button, ButtonDirective, ButtonIcon, ButtonLabel } from 'primeng/button';
import { finalize } from 'rxjs';
import { apiErrorCode, apiErrorMessage } from '@/app/core/http/api-error';
import { ReservationStatusTag } from '@/app/features/reservations/components/reservation-status-tag/reservation-status-tag';
import { Reservation } from '@/app/features/reservations/models/reservation.model';
import { ReservationService } from '@/app/features/reservations/services/reservation.service';
import { reservationCode, reservationPlace, reservationTitle } from '@/app/features/reservations/utils/reservation-display';
import { Loader } from '@/app/shared/components/loader/loader';
import { Breadcrumb, PageHero } from '@/app/shared/components/page-hero/page-hero';

interface CheckInDone {
    reservation: Reservation;
    title: string;
    code: string;
    place: string;
}

interface Refusal {
    title: string;
    icon: string;
    tone: 'info' | 'warn' | 'error';
    message: string;
    retry: boolean;
}

const REFUSALS: Record<string, Omit<Refusal, 'message'>> = {
    'reservation.already_checked_in': { title: 'Check-in já registrado', icon: 'pi pi-check-circle', tone: 'info', retry: false },
    'checkin.not_open': { title: 'Ainda é cedo para o check-in', icon: 'pi pi-clock', tone: 'info', retry: true },
    'checkin.closed': { title: 'Check-in encerrado', icon: 'pi pi-times-circle', tone: 'warn', retry: false },
    'checkin.no_reservation': { title: 'Sem reserva neste horário', icon: 'pi pi-calendar-times', tone: 'warn', retry: false },
    'checkin.not_approved': { title: 'Aguardando aprovação', icon: 'pi pi-hourglass', tone: 'warn', retry: false },
    'checkin.code_not_found': { title: 'Espaço não identificado', icon: 'pi pi-question-circle', tone: 'warn', retry: false },
    'reservation.expired': { title: 'Reserva expirada', icon: 'pi pi-clock', tone: 'warn', retry: false }
};

const UNKNOWN_REFUSAL: Omit<Refusal, 'message'> = { title: 'Não foi possível fazer o check-in', icon: 'pi pi-exclamation-triangle', tone: 'error', retry: true };

@Component({
    selector: 'app-check-in-page',
    imports: [DatePipe, RouterLink, Button, ButtonDirective, ButtonIcon, ButtonLabel, Loader, PageHero, ReservationStatusTag],
    templateUrl: './check-in.page.html',
    styleUrl: './check-in.page.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class CheckInPage {
    private readonly reservationService = inject(ReservationService);
    private readonly destroyRef = inject(DestroyRef);
    private readonly code = inject(ActivatedRoute).snapshot.paramMap.get('code') ?? '';

    protected readonly breadcrumb: Breadcrumb[] = [{ label: 'Reservas' }, { label: 'Check-in' }];

    protected readonly loading = signal(true);
    protected readonly done = signal<CheckInDone | null>(null);
    protected readonly refusal = signal<Refusal | null>(null);

    constructor() {
        this.checkIn();
    }

    protected checkIn(): void {
        this.loading.set(true);
        this.refusal.set(null);
        this.reservationService
            .checkIn(this.code)
            .pipe(
                finalize(() => this.loading.set(false)),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe({
                next: (reservation) => this.done.set({ reservation, title: reservationTitle(reservation), code: reservationCode(reservation), place: reservationPlace(reservation) }),
                error: (error: unknown) => this.refusal.set({ ...(REFUSALS[apiErrorCode(error) ?? ''] ?? UNKNOWN_REFUSAL), message: apiErrorMessage(error) })
            });
    }
}
