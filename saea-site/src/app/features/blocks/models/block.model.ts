export type BlockTargetType = 'Building' | 'Room' | 'Desk';

/** "end" é o fim efetivo: o previsto ou o do encerramento antecipado ("endedAt"). */
export interface Block {
    id: string;
    targetType: BlockTargetType;
    targetId: string;
    targetName: string;
    targetExternalId: string | null;
    roomName: string | null;
    floorName: string | null;
    buildingId: string;
    buildingCode: string;
    buildingName: string;
    start: string;
    end: string;
    endedAt: string | null;
    reason: string;
    active: boolean;
    createdAt: string;
    createdByName: string;
}

export interface BlockScope {
    targetType: BlockTargetType;
    targetId: string;
    start: string;
    end: string;
}

export interface CreateBlockRequest extends BlockScope {
    reason: string;
}

export interface AffectedReservationsResult {
    revoked: number;
    rejected: number;
}
