import { TestBed } from '@angular/core/testing';
import { ReservationStatus } from '@/app/features/reservations/models/reservation.model';
import { ReservationStatusTag } from './reservation-status-tag';

describe('ReservationStatusTag', () => {
    async function render(status: ReservationStatus) {
        TestBed.configureTestingModule({ imports: [ReservationStatusTag] });
        const fixture = TestBed.createComponent(ReservationStatusTag);
        fixture.componentRef.setInput('status', status);
        await fixture.whenStable();
        return fixture.nativeElement as HTMLElement;
    }

    it.each([
        ['Pending', 'Pendente', 'p-tag-warn', 'pi-hourglass'],
        ['Approved', 'Aprovada', 'p-tag-success', 'pi-check-circle'],
        ['Rejected', 'Rejeitada', 'p-tag-danger', 'pi-times-circle'],
        ['Cancelled', 'Cancelada', 'p-tag-secondary', 'pi-ban'],
        ['Revoked', 'Revogada', 'p-tag-danger', 'pi-undo'],
        ['Expired', 'Expirada', 'p-tag-secondary', 'pi-clock']
    ] as const)('mostra %s como "%s", com cor e ícone próprios', async (status, label, severityClass, icon) => {
        const element = await render(status);

        expect(element.textContent?.trim()).toBe(label);
        expect(element.querySelector('.p-tag')!.classList).toContain(severityClass);
        expect(element.querySelector(`.${icon}`)).not.toBeNull();
    });
});
