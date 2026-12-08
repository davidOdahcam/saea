import { Reservation } from '@/app/features/reservations/models/reservation.model';
import { MapResource, resourceCode, resourceName } from '@/app/shared/components/floor-map/map-resource';
import { businessTimeOf } from '@/app/shared/utils/business-time';

export type ReservedResource = Pick<Reservation, 'resourceId' | 'resourceExternalId' | 'resourceName' | 'resourceType' | 'roomName' | 'floorName' | 'buildingName'>;

function asResource(reservation: ReservedResource): MapResource {
    return { id: reservation.resourceId, externalId: reservation.resourceExternalId, name: reservation.resourceName, type: reservation.resourceType, available: true };
}

export function reservationTitle(reservation: ReservedResource): string {
    return resourceName(asResource(reservation));
}

export function reservationCode(reservation: ReservedResource): string {
    return resourceCode(asResource(reservation));
}

export function reservationPlace(reservation: ReservedResource): string {
    const parts = reservation.resourceType === 'Desk' ? [reservation.roomName, reservation.floorName, reservation.buildingName] : [reservation.floorName, reservation.buildingName];
    return parts.join(' · ');
}

const plural = (count: number, word: string) => `${count} ${word}${count === 1 ? '' : 's'}`;

/**
 * Por extenso, nas duas maiores unidades: "3 dias e 4 horas", "2 horas e 15 minutos", "45 minutos"
 * ou "menos de 1 minuto".
 */
export function describeTimeUntil(milliseconds: number): string {
    const totalMinutes = Math.floor(milliseconds / 60_000);
    if (totalMinutes < 1) return 'menos de 1 minuto';

    const days = Math.floor(totalMinutes / 1440);
    const hours = Math.floor((totalMinutes % 1440) / 60);
    const minutes = totalMinutes % 60;
    if (days > 0) return hours > 0 ? `${plural(days, 'dia')} e ${plural(hours, 'hora')}` : plural(days, 'dia');
    if (hours > 0) return minutes > 0 ? `${plural(hours, 'hora')} e ${plural(minutes, 'minuto')}` : plural(hours, 'hora');
    return plural(minutes, 'minuto');
}

const CURRENT_STATUSES: readonly Reservation['status'][] = ['Pending', 'Approved', 'InProgress'];

export function nextReservation(reservations: readonly Reservation[], now: Date): Reservation | null {
    const upcoming = reservations.filter((r) => CURRENT_STATUSES.includes(r.status) && new Date(r.end).getTime() > now.getTime()).sort((a, b) => new Date(a.start).getTime() - new Date(b.start).getTime());
    return upcoming[0] ?? null;
}

export interface CheckInHint {
    text: string;
    icon: string;
    open: boolean;
}

export function checkInHint(reservation: Reservation, now: Date): CheckInHint | null {
    const closes = businessTimeOf(reservation.checkInClosesAt);
    switch (reservation.status) {
        case 'Approved':
            if (now.getTime() < new Date(reservation.checkInOpensAt).getTime()) {
                return { text: `Ao chegar, faça o check-in pelo QR Code do espaço, das ${businessTimeOf(reservation.checkInOpensAt)} às ${closes}.`, icon: 'pi pi-qrcode', open: false };
            }
            if (now.getTime() >= new Date(reservation.checkInClosesAt).getTime()) {
                return { text: `O prazo do check-in terminou às ${closes}.`, icon: 'pi pi-clock', open: false };
            }
            return { text: `Check-in aberto: leia o QR Code do espaço até ${closes}.`, icon: 'pi pi-qrcode', open: true };
        case 'InProgress':
        case 'Completed':
            return reservation.checkedInAt ? { text: `Check-in feito às ${businessTimeOf(reservation.checkedInAt)}.`, icon: 'pi pi-check-circle', open: false } : null;
        case 'NoShow':
            return { text: `Como não houve check-in até ${closes}, a reserva conta como não comparecimento, e o horário foi liberado.`, icon: 'pi pi-user-minus', open: false };
        default:
            return null;
    }
}
