import { capacityLabel, describeResource, MapResource, resourceCode, resourceName } from './map-resource';

describe('map-resource', () => {
    const desk: MapResource = { id: 'd1', externalId: 'DESK-RDAF-00040', name: 'DESK-RDAF-00040', type: 'Desk', available: true };
    const room: MapResource = { id: 'r1', externalId: 'ROOM-BCP01S035', name: 'Cabine de estudo', type: 'Room', available: false };

    it('mostra o código sem o prefixo do identificador externo', () => {
        expect(resourceCode(room)).toBe('BCP01S035');
        expect(resourceCode(desk)).toBe('RDAF-00040');
    });

    it('nomeia pelo tipo e código o recurso cujo nome é o próprio identificador', () => {
        expect(resourceName(desk)).toBe('Mesa RDAF-00040');
        expect(resourceName(room)).toBe('Cabine de estudo');
    });

    it('descreve o recurso sem repetir o código', () => {
        expect(describeResource(desk)).toBe('Mesa RDAF-00040: disponível');
        expect(describeResource(room)).toBe('Cabine de estudo (BCP01S035): indisponível');
    });

    it('mostra a capacidade da sala e a inclui na descrição', () => {
        expect(capacityLabel({ ...room, capacity: 4 })).toBe('Até 4 pessoas');
        expect(capacityLabel({ ...room, capacity: 1 })).toBe('Até 1 pessoa');
        expect(describeResource({ ...room, capacity: 4 })).toBe('Cabine de estudo (BCP01S035), até 4 pessoas: indisponível');
    });

    it('não mostra capacidade nas mesas nem nas salas sem capacidade informada', () => {
        expect(capacityLabel(desk)).toBeNull();
        expect(capacityLabel({ ...room, capacity: null })).toBeNull();
        expect(capacityLabel({ ...room, capacity: 0 })).toBeNull();
    });
});
