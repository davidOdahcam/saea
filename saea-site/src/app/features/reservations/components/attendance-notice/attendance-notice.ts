import { formatDate } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, LOCALE_ID } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Message } from 'primeng/message';
import { catchError, of } from 'rxjs';
import { AttendanceStanding } from '@/app/features/reservations/models/reservation.model';
import { ReservationService } from '@/app/features/reservations/services/reservation.service';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';

interface Notice {
    severity: 'error' | 'warn';
    icon: string;
    text: string;
}

const plural = (count: number, singular: string, pluralForm: string) => `${count} ${count === 1 ? singular : pluralForm}`;
const noShows = (count: number) => plural(count, 'não comparecimento', 'não comparecimentos');
const days = (count: number) => plural(count, 'dia', 'dias');

@Component({
    selector: 'app-attendance-notice',
    imports: [Message],
    template: `
        @if (notice(); as notice) {
            <p-message [severity]="notice.severity" [icon]="notice.icon" styleClass="mb-6">{{ notice.text }}</p-message>
        }
    `,
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class AttendanceNotice {
    private readonly locale = inject(LOCALE_ID);

    private readonly standing = toSignal(
        inject(ReservationService)
            .standing()
            .pipe(catchError(() => of(null))),
        { initialValue: null }
    );

    protected readonly notice = computed(() => {
        const standing = this.standing();
        return standing ? this.describe(standing) : null;
    });

    private describe(standing: AttendanceStanding): Notice | null {
        const { recentNoShows, noShowLimit, noShowWindowDays, suspensionDays, suspendedUntil } = standing;
        const recent = `${noShows(recentNoShows)} nos últimos ${days(noShowWindowDays)}`;

        if (suspendedUntil) {
            const until = formatDate(suspendedUntil, "dd/MM 'às' HH:mm", this.locale, BUSINESS_TIMEZONE_OFFSET);
            return { severity: 'error', icon: 'pi pi-ban', text: `Suas novas reservas estão suspensas até ${until}, por ${recent}. As reservas que você já tem continuam valendo.` };
        }
        if (recentNoShows >= noShowLimit) {
            return {
                severity: 'warn',
                icon: 'pi pi-exclamation-triangle',
                text: `Você tem ${recent}. Enquanto houver ${noShowLimit} ou mais nesse período, cada novo não comparecimento suspende as novas reservas por ${days(suspensionDays)}.`
            };
        }
        if (recentNoShows > 0) {
            return {
                severity: 'warn',
                icon: 'pi pi-exclamation-triangle',
                text: `Você tem ${recent}. Com ${noShowLimit}, as novas reservas ficam suspensas por ${days(suspensionDays)}. Ao chegar, faça o check-in pelo QR Code do espaço.`
            };
        }
        return null;
    }
}
