import { ManagedReservation } from '@/app/features/moderation/models/moderation.model';

/** Pedido pendente de mesa na terça, 3/11, das 10:00 às 11:00 (Brasília). */
export function managedReservation(overrides: Partial<ManagedReservation> = {}): ManagedReservation {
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
        userId: 'u1',
        userName: 'Ana Souza',
        userEmail: 'ana@saea.ufrrj.br',
        checkedInAt: null,
        ...overrides
    };
}
