import { TestBed } from '@angular/core/testing';
import { MapResource } from './map-resource';
import { ResourceList } from './resource-list';

const RESOURCES: MapResource[] = [
    { id: 'd10', externalId: 'DESK-RDAF-00010', name: 'DESK-RDAF-00010', type: 'Desk', available: true },
    { id: 'd9', externalId: 'DESK-RDAF-00009', name: 'DESK-RDAF-00009', type: 'Desk', available: false },
    { id: 'r36', externalId: 'ROOM-BCP01S036', name: 'Cabine de estudo', type: 'Room', available: true, capacity: 6 },
    { id: 'r35', externalId: 'ROOM-BCP01S035', name: 'Cabine de estudo', type: 'Room', available: false, capacity: 4 }
];

async function renderList(resources: MapResource[] = RESOURCES) {
    TestBed.configureTestingModule({ imports: [ResourceList] });
    const fixture = TestBed.createComponent(ResourceList);
    fixture.componentRef.setInput('resources', resources);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const names = () => [...element.querySelectorAll('.resource-list__item')].map((item) => item.querySelector('.resource-list__name')!.textContent!.trim());
    const search = async (text: string) => {
        const input = element.querySelector<HTMLInputElement>('input[type="search"]')!;
        input.value = text;
        input.dispatchEvent(new Event('input'));
        await fixture.whenStable();
    };
    return { fixture, element, names, search };
}

describe('ResourceList', () => {
    it('lista salas antes de mesas, por nome e código em ordem natural', async () => {
        const { element, names } = await renderList();

        expect(names()).toEqual(['Cabine de estudo', 'Cabine de estudo', 'Mesa RDAF-00009', 'Mesa RDAF-00010']);
        expect(element.querySelector('.resource-list__code')!.textContent).toBe('BCP01S035');
        expect(element.querySelector('.resource-list__summary')!.textContent).toContain('2 de 4 disponíveis');
    });

    it('mostra a capacidade das salas, e não a das mesas', async () => {
        const { element } = await renderList();

        const capacities = [...element.querySelectorAll('.resource-list__item')].map((item) => item.querySelector('.resource-list__capacity')?.textContent?.trim() ?? null);
        expect(capacities).toEqual(['Até 4 pessoas', 'Até 6 pessoas', null, null]);
    });

    it('busca por nome ou código sem diferenciar maiúsculas nem acentos', async () => {
        const { names, search } = await renderList();

        await search('CABÍNE');
        expect(names()).toEqual(['Cabine de estudo', 'Cabine de estudo']);

        await search('rdaf-00010');
        expect(names()).toEqual(['Mesa RDAF-00010']);
    });

    it('mostra só os disponíveis quando o filtro está marcado', async () => {
        const { fixture, element, names } = await renderList();

        element.querySelector<HTMLInputElement>('p-checkbox input')!.click();
        await fixture.whenStable();

        expect(names()).toEqual(['Cabine de estudo', 'Mesa RDAF-00010']);
    });

    it('avisa quando nada corresponde à busca', async () => {
        const { element, search } = await renderList();

        await search('auditório');

        expect(element.textContent).toContain('Nenhum recurso encontrado.');
        expect(element.textContent).toContain('Ajuste a busca ou o filtro.');
    });

    it('explica a lista sem recursos com o texto recebido da tela', async () => {
        const { fixture, element } = await renderList([]);
        expect(element.textContent).toContain('Este andar não tem recursos reserváveis.');

        fixture.componentRef.setInput('emptyTitle', 'Nenhum andar escolhido.');
        fixture.componentRef.setInput('emptyDescription', 'Selecione um andar para ver as salas e mesas.');
        await fixture.whenStable();

        expect(element.textContent).toContain('Nenhum andar escolhido.');
        expect(element.textContent).toContain('Selecione um andar para ver as salas e mesas.');
    });

    it('emite a seleção conforme a situação e destaca o recurso selecionado', async () => {
        const { fixture, element } = await renderList();
        const selected = vi.fn();
        const unavailable = vi.fn();
        fixture.componentInstance.resourceSelected.subscribe(selected);
        fixture.componentInstance.unavailableSelected.subscribe(unavailable);
        const item = (id: string) => element.querySelector<HTMLButtonElement>(`[data-resource-id="${id}"]`)!;

        item('r36').click();
        item('d9').click();
        fixture.componentRef.setInput('selectedId', 'r36');
        await fixture.whenStable();

        expect(selected).toHaveBeenCalledWith(RESOURCES[2]);
        expect(unavailable).toHaveBeenCalledWith(RESOURCES[1]);
        expect(item('r36').classList).toContain('resource-list__item--selected');
        expect(item('r36').getAttribute('aria-pressed')).toBe('true');
        expect(item('d9').getAttribute('aria-disabled')).toBe('true');
    });
});
