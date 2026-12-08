import { ReservationStatus, ResourceType } from '@/app/features/reservations/models/reservation.model';

export interface ManagedReservation {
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
    userId: string;
    userName: string;
    userEmail: string;
    checkedInAt: string | null;
}
