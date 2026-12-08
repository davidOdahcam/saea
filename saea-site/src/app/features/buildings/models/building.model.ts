/** Horários em HH:mm no horário de Brasília. */
export interface OperatingHours {
    dayOfWeek: number;
    opensAt: string;
    closesAt: string;
}

export interface ReservationPolicy {
    slotMinutes: number;
    minAdvanceMinutes: number;
    maxAdvanceDays: number;
    minDurationMinutes: number;
    maxDurationMinutes: number;
    maxActivePerUser: number;
    cancellationCutoffMinutes: number;
    checkInOpensBeforeMinutes: number;
    checkInClosesAfterMinutes: number;
    noShowLimit: number;
    noShowWindowDays: number;
    suspensionDays: number;
}

export interface Building {
    id: string;
    code: string;
    name: string;
    policy: ReservationPolicy;
    operatingHours: OperatingHours[];
}

export interface Floor {
    id: string;
    code: string;
    name: string;
    level: number;
    svgKey: string | null;
}

export interface DeskResource {
    id: string;
    externalId: string;
    name: string;
    isReservable: boolean;
}

export interface RoomResource {
    id: string;
    externalId: string;
    name: string;
    isReservable: boolean;
    capacity: number | null;
    desks: DeskResource[];
}

export interface FloorResources {
    floorId: string;
    rooms: RoomResource[];
}

export interface CheckInCode {
    id: string;
    type: 'Room' | 'Desk';
    externalId: string;
    name: string;
    /** A própria sala, ou a sala da mesa. */
    roomName: string;
    code: string;
}
