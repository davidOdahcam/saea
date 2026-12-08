import { StorageKeys } from '@/app/core/layout/storage-keys';

export interface ReserveSelection {
    buildingId: string | null;
    floorId: string | null;
}

const EMPTY: ReserveSelection = { buildingId: null, floorId: null };

export function readReserveSelection(): ReserveSelection {
    try {
        const saved = JSON.parse(localStorage.getItem(StorageKeys.reserveSelection) ?? 'null') as Partial<ReserveSelection> | null;
        return {
            buildingId: typeof saved?.buildingId === 'string' ? saved.buildingId : null,
            floorId: typeof saved?.floorId === 'string' ? saved.floorId : null
        };
    } catch {
        return EMPTY;
    }
}

export function saveReserveSelection(selection: ReserveSelection): void {
    try {
        localStorage.setItem(StorageKeys.reserveSelection, JSON.stringify(selection));
    } catch {
        // Sem persistência: a escolha só não é lembrada na próxima visita.
    }
}
