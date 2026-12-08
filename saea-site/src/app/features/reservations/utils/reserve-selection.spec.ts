import { StorageKeys } from '@/app/core/layout/storage-keys';
import { readReserveSelection, saveReserveSelection } from './reserve-selection';

describe('reserve-selection', () => {
    beforeEach(() => localStorage.clear());
    afterEach(() => vi.restoreAllMocks());

    it('guarda e lê a última escolha de edifício e andar', () => {
        saveReserveSelection({ buildingId: 'p1', floorId: 'f2' });

        expect(readReserveSelection()).toEqual({ buildingId: 'p1', floorId: 'f2' });
    });

    it('começa vazia sem escolha guardada', () => {
        expect(readReserveSelection()).toEqual({ buildingId: null, floorId: null });
    });

    it('descarta conteúdo inválido', () => {
        localStorage.setItem(StorageKeys.reserveSelection, '{ não é json');
        expect(readReserveSelection()).toEqual({ buildingId: null, floorId: null });

        localStorage.setItem(StorageKeys.reserveSelection, JSON.stringify({ buildingId: 42, floorId: 'f1' }));
        expect(readReserveSelection()).toEqual({ buildingId: null, floorId: 'f1' });
    });

    it('funciona sem armazenamento disponível, apenas sem lembrar a escolha', () => {
        vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
            throw new DOMException('Cota excedida', 'QuotaExceededError');
        });
        vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
            throw new DOMException('Acesso negado', 'SecurityError');
        });

        expect(() => saveReserveSelection({ buildingId: 'p1', floorId: 'f1' })).not.toThrow();
        expect(readReserveSelection()).toEqual({ buildingId: null, floorId: null });
    });
});
