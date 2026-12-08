import { Building, Floor } from '@/app/features/buildings/models/building.model';
import { AttendanceStanding, Reservation } from '@/app/features/reservations/models/reservation.model';

export const MONDAY_9H = new Date('2026-11-02T12:00:00Z');

export const LIBRARY: Building = {
    id: 'p1',
    code: 'BCP',
    name: 'Biblioteca Central',
    policy: {
        slotMinutes: 30,
        minAdvanceMinutes: 5,
        maxAdvanceDays: 30,
        minDurationMinutes: 30,
        maxDurationMinutes: 120,
        maxActivePerUser: 2,
        cancellationCutoffMinutes: 120,
        checkInOpensBeforeMinutes: 15,
        checkInClosesAfterMinutes: 15,
        noShowLimit: 3,
        noShowWindowDays: 30,
        suspensionDays: 7
    },
    operatingHours: [...[1, 2, 3, 4, 5].map((dayOfWeek) => ({ dayOfWeek, opensAt: '08:00', closesAt: '20:00' })), { dayOfWeek: 6, opensAt: '08:00', closesAt: '17:00' }]
};

export const GROUND_FLOOR: Floor = { id: 'f1', code: 'BCP01', name: 'Pavimento 1', level: 1, svgKey: 'bcp01' };
export const FIRST_FLOOR: Floor = { id: 'f2', code: 'BCP02', name: 'Pavimento 2', level: 2, svgKey: 'bcp02' };

/** Reserva de mesa pendente na terça, 3/11, das 10:00 às 11:00 (Brasília). */
export function reservation(overrides: Partial<Reservation> = {}): Reservation {
    return {
        id: 'res-1',
        resourceType: 'Desk',
        resourceId: 'd5',
        resourceExternalId: 'DESK-RDAF-00005',
        resourceName: 'DESK-RDAF-00005',
        roomName: 'Acervo/Leitura',
        floorName: 'Pavimento 1',
        buildingId: 'p1',
        buildingCode: 'BCP',
        buildingName: 'Biblioteca Central',
        start: '2026-11-03T13:00:00Z',
        end: '2026-11-03T14:00:00Z',
        status: 'Pending',
        notes: null,
        decisionReason: null,
        decidedAt: null,
        createdAt: '2026-11-02T12:00:00Z',
        canCancel: true,
        checkedInAt: null,
        checkInOpensAt: '2026-11-03T12:45:00Z',
        checkInClosesAt: '2026-11-03T13:15:00Z',
        ...overrides
    };
}

export function standing(overrides: Partial<AttendanceStanding> = {}): AttendanceStanding {
    return { recentNoShows: 0, noShowLimit: 3, noShowWindowDays: 30, suspensionDays: 7, suspendedUntil: null, ...overrides };
}
