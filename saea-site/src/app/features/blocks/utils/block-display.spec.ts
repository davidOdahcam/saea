import { block } from '@/app/features/blocks/testing/block-fixtures';
import { blockStatus, blockTargetName, blockTargetPlace } from './block-display';

describe('block-display', () => {
    const now = new Date('2026-11-02T12:00:00Z');

    it('distingue bloqueio agendado, em vigor, encerrado e expirado', () => {
        expect(blockStatus(block(), now)).toBe('Scheduled');
        expect(blockStatus(block({ start: '2026-11-02T11:00:00Z' }), now)).toBe('Active');
        expect(blockStatus(block({ active: false, endedAt: '2026-11-02T11:30:00Z' }), now)).toBe('Ended');
        expect(blockStatus(block({ active: false }), now)).toBe('Expired');
    });

    it('nomeia o alvo como na planta e diz onde ele fica', () => {
        const desk = block({ targetType: 'Desk', targetName: 'DESK-RDAF-00005', targetExternalId: 'DESK-RDAF-00005', roomName: 'Acervo/Leitura' });
        const building = block({ targetType: 'Building', targetName: 'Biblioteca Central', targetExternalId: null, floorName: null });

        expect([blockTargetName(desk), blockTargetPlace(desk)]).toEqual(['Mesa RDAF-00005', 'RDAF-00005 · Acervo/Leitura · Pavimento 1']);
        expect([blockTargetName(block()), blockTargetPlace(block())]).toEqual(['Acervo/Leitura', 'BCP01S034 · Pavimento 1']);
        expect([blockTargetName(building), blockTargetPlace(building)]).toEqual(['Biblioteca Central', 'Edifício inteiro']);
    });
});
