import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Tag } from 'primeng/tag';
import { RESERVATION_STATUS } from '@/app/features/reservations/models/reservation-status';
import { ReservationStatus } from '@/app/features/reservations/models/reservation.model';

@Component({
    selector: 'app-reservation-status-tag',
    imports: [Tag],
    template: `<p-tag [value]="config().label" [severity]="config().severity" [icon]="config().icon" [rounded]="true" />`,
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class ReservationStatusTag {
    readonly status = input.required<ReservationStatus>();

    protected readonly config = computed(() => RESERVATION_STATUS[this.status()]);
}
