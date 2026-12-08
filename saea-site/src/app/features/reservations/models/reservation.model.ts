export type ResourceType = 'Room' | 'Desk';

/**
 * A API calcula as situações que dependem do tempo: "Expired" (pendente cujo início passou),
 * "InProgress" e "Completed" (aprovada com check-in, antes e depois do término) e "NoShow" (aprovada
 * sem check-in até o fim da tolerância).
 */
export type ReservationStatus = 'Pending' | 'Approved' | 'Rejected' | 'Cancelled' | 'Revoked' | 'Expired' | 'InProgress' | 'Completed' | 'NoShow';

export interface ResourceAvailability {
    id: string;
    type: ResourceType;
    externalId: string;
    name: string;
    /** A própria sala, ou a sala da mesa. */
    roomId: string;
    roomName: string;
    capacity: number | null;
    available: boolean;
    reason?: 'Reserved' | 'Blocked' | null;
}

export interface FloorAvailability {
    floorId: string;
    start: string;
    end: string;
    resources: ResourceAvailability[];
}

export interface CreateReservationRequest {
    resourceType: ResourceType;
    resourceId: string;
    start: string;
    durationMinutes: number;
    notes: string | null;
}

export interface Reservation {
    id: string;
    resourceType: ResourceType;
    resourceId: string;
    resourceExternalId: string;
    resourceName: string;
    roomName: string;
    floorName: string;
    buildingId: string;
    buildingCode: string;
    buildingName: string;
    start: string;
    end: string;
    status: ReservationStatus;
    notes: string | null;
    decisionReason: string | null;
    decidedAt: string | null;
    createdAt: string;
    canCancel: boolean;
    checkedInAt: string | null;
    checkInOpensAt: string;
    checkInClosesAt: string;
}

export interface AttendanceStanding {
    recentNoShows: number;
    noShowLimit: number;
    noShowWindowDays: number;
    suspensionDays: number;
    suspendedUntil: string | null;
}
