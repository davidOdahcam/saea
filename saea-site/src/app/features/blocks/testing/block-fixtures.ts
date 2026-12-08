import { Block } from '@/app/features/blocks/models/block.model';

/** Sala de leitura bloqueada na terça, 3/11, das 8h às 18h (Brasília). */
export function block(overrides: Partial<Block> = {}): Block {
    return {
        id: 'b1',
        targetType: 'Room',
        targetId: 'r34',
        targetName: 'Acervo/Leitura',
        targetExternalId: 'ROOM-BCP01S034',
        roomName: null,
        floorName: 'Pavimento 1',
        buildingId: 'p1',
        buildingCode: 'BCP',
        buildingName: 'Biblioteca Central',
        start: '2026-11-03T11:00:00Z',
        end: '2026-11-03T21:00:00Z',
        endedAt: null,
        reason: 'Inventário do acervo',
        active: true,
        createdAt: '2026-11-02T12:00:00Z',
        createdByName: 'Gestora da Biblioteca',
        ...overrides
    };
}
