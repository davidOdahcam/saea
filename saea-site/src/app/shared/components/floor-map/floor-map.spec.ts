import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FloorMap } from './floor-map';
import { MapResource } from './map-resource';

/** Planta mínima com uma sala reservável (com uma mesa) e uma sala de leitura com duas mesas. */
export const SAMPLE_PLAN = `
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">
    <g data-component="ROOM" data-identification="BCP01S035">
        <rect class="floor" data-name="FLOOR" x="0" y="0" width="40" height="40"/>
        <g data-component="DESK" data-identification="RDAF-00040"><rect data-name="TABLE" x="5" y="5" width="10" height="10"/></g>
    </g>
    <g data-component="ROOM" data-identification="BCP01S034">
        <rect class="floor" data-name="FLOOR" x="50" y="0" width="50" height="50"/>
        <g data-component="DESK" data-identification="RDAF-00005"><rect data-name="TABLE" x="55" y="5" width="10" height="10"/></g>
        <g data-component="DESK" data-identification="RDAF-00006"><rect data-name="TABLE" x="70" y="5" width="10" height="10"/></g>
    </g>
</svg>`;

describe('FloorMap', () => {
    beforeEach(() => TestBed.configureTestingModule({ imports: [FloorMap], providers: [provideHttpClient(), provideHttpClientTesting()] }));

    it('renderiza o SVG informado', () => {
        const fixture = TestBed.createComponent(FloorMap);
        fixture.componentRef.setInput('svgMarkup', SAMPLE_PLAN);
        fixture.detectChanges();

        const element = fixture.nativeElement as HTMLElement;
        expect(element.querySelectorAll('[data-component="ROOM"]')).toHaveLength(2);
    });

    it('carrega a planta publicada pela svgKey', () => {
        const fixture = TestBed.createComponent(FloorMap);
        fixture.componentRef.setInput('svgKey', 'bcp01');
        fixture.detectChanges();

        TestBed.inject(HttpTestingController).expectOne('/floors/bcp01.svg').flush(SAMPLE_PLAN);
        fixture.detectChanges();

        expect((fixture.nativeElement as HTMLElement).querySelector('svg')).not.toBeNull();
    });

    it('avisa quando a planta não pode ser carregada', () => {
        const fixture = TestBed.createComponent(FloorMap);
        fixture.componentRef.setInput('svgKey', 'inexistente');
        fixture.detectChanges();

        TestBed.inject(HttpTestingController).expectOne('/floors/inexistente.svg').flush('', { status: 404, statusText: 'Not Found' });
        fixture.detectChanges();

        expect((fixture.nativeElement as HTMLElement).textContent).toContain('Não foi possível carregar a planta deste andar.');
    });

    it('orienta a escolher um andar quando não há planta', () => {
        const fixture = TestBed.createComponent(FloorMap);
        fixture.detectChanges();

        expect((fixture.nativeElement as HTMLElement).textContent).toContain('Selecione um andar para ver a planta.');
    });
});

describe('FloorMap: situação dos recursos', () => {
    beforeEach(() => TestBed.configureTestingModule({ imports: [FloorMap], providers: [provideHttpClient(), provideHttpClientTesting()] }));

    it('indica a situação de cada recurso e deixa neutros os elementos fora da lista', async () => {
        const fixture = TestBed.createComponent(FloorMap);
        fixture.componentRef.setInput('svgMarkup', SAMPLE_PLAN);
        fixture.componentRef.setInput('resources', [
            { id: 'r1', externalId: 'ROOM-BCP01S035', name: 'Cabine de estudo', type: 'Room', available: true },
            { id: 'd1', externalId: 'DESK-RDAF-00005', name: 'Mesa 5', type: 'Desk', available: false }
        ]);
        await fixture.whenStable();
        const element = fixture.nativeElement as HTMLElement;

        const cabin = element.querySelector('[data-identification="BCP01S035"]')!;
        expect(cabin.classList).toContain('map-resource--available');
        expect(cabin.getAttribute('role')).toBe('button');
        expect(cabin.getAttribute('aria-label')).toBe('Cabine de estudo (BCP01S035): disponível');

        const busyDesk = element.querySelector('[data-identification="RDAF-00005"]')!;
        expect(busyDesk.classList).toContain('map-resource--unavailable');

        const unlisted = element.querySelector('[data-identification="RDAF-00006"]')!;
        expect(unlisted.classList).not.toContain('map-resource--available');
        expect(unlisted.classList).not.toContain('map-resource--unavailable');
        expect(unlisted.hasAttribute('role')).toBe(false);
    });

    it('atualiza a situação quando os recursos mudam', async () => {
        const fixture = TestBed.createComponent(FloorMap);
        fixture.componentRef.setInput('svgMarkup', SAMPLE_PLAN);
        fixture.componentRef.setInput('resources', [{ id: 'd1', externalId: 'DESK-RDAF-00005', name: 'Mesa 5', type: 'Desk', available: true }]);
        await fixture.whenStable();

        fixture.componentRef.setInput('resources', [{ id: 'd1', externalId: 'DESK-RDAF-00005', name: 'Mesa 5', type: 'Desk', available: false }]);
        await fixture.whenStable();

        const desk = (fixture.nativeElement as HTMLElement).querySelector('[data-identification="RDAF-00005"]')!;
        expect(desk.classList).toContain('map-resource--unavailable');
        expect(desk.classList).not.toContain('map-resource--available');
    });
});

const SAMPLE_RESOURCES: MapResource[] = [
    { id: 'r1', externalId: 'ROOM-BCP01S035', name: 'Cabine de estudo', type: 'Room', available: true, capacity: 4 },
    { id: 'd5', externalId: 'DESK-RDAF-00005', name: 'Mesa 5', type: 'Desk', available: false },
    { id: 'd6', externalId: 'DESK-RDAF-00006', name: 'Mesa 6', type: 'Desk', available: true }
];

async function renderMap(resources: MapResource[] = SAMPLE_RESOURCES) {
    TestBed.configureTestingModule({ imports: [FloorMap], providers: [provideHttpClient(), provideHttpClientTesting()] });
    const fixture = TestBed.createComponent(FloorMap);
    fixture.componentRef.setInput('svgMarkup', SAMPLE_PLAN);
    fixture.componentRef.setInput('resources', resources);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
}

describe('FloorMap: seleção', () => {
    const resources = SAMPLE_RESOURCES;

    async function setup() {
        const rendered = await renderMap();
        const selected = vi.fn();
        const unavailable = vi.fn();
        rendered.fixture.componentInstance.resourceSelected.subscribe(selected);
        rendered.fixture.componentInstance.unavailableSelected.subscribe(unavailable);
        return { ...rendered, selected, unavailable };
    }

    it('seleciona o recurso disponível clicado', async () => {
        const { element, selected } = await setup();

        element.querySelector<SVGElement>('[data-identification="RDAF-00006"] rect')!.dispatchEvent(new MouseEvent('click', { bubbles: true }));

        expect(selected).toHaveBeenCalledWith(resources[2]);
    });

    it('seleciona a sala ao clicar numa mesa sem recurso próprio dentro dela', async () => {
        const { element, selected } = await setup();

        element.querySelector<SVGElement>('[data-identification="RDAF-00040"] rect')!.dispatchEvent(new MouseEvent('click', { bubbles: true }));

        expect(selected).toHaveBeenCalledWith(resources[0]);
    });

    it('informa a escolha de um recurso indisponível sem selecioná-lo', async () => {
        const { element, selected, unavailable } = await setup();

        element.querySelector<SVGElement>('[data-identification="RDAF-00005"] rect')!.dispatchEvent(new MouseEvent('click', { bubbles: true }));

        expect(unavailable).toHaveBeenCalledWith(resources[1]);
        expect(selected).not.toHaveBeenCalled();
    });

    it('permite selecionar pelo teclado e coloca só os disponíveis na tabulação', async () => {
        const { element, selected } = await setup();
        const desk = element.querySelector<SVGElement>('[data-identification="RDAF-00006"]')!;

        desk.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));

        expect(selected).toHaveBeenCalledWith(resources[2]);
        expect(desk.getAttribute('tabindex')).toBe('0');
        expect(element.querySelector('[data-identification="RDAF-00005"]')!.hasAttribute('tabindex')).toBe(false);
    });

    it('destaca o recurso selecionado', async () => {
        const { fixture, element } = await setup();

        fixture.componentRef.setInput('selectedId', 'd6');
        await fixture.whenStable();

        const desk = element.querySelector('[data-identification="RDAF-00006"]')!;
        expect(desk.classList).toContain('map-resource--selected');
        expect(desk.getAttribute('aria-pressed')).toBe('true');
    });
});

describe('FloorMap: dica de contexto', () => {
    const tooltipOf = (element: HTMLElement) => element.querySelector<HTMLElement>('.floor-map__tooltip');

    it('mostra nome, código e situação do recurso sob o ponteiro', async () => {
        const { fixture, element } = await renderMap();

        element.querySelector('[data-identification="RDAF-00005"] rect')!.dispatchEvent(new MouseEvent('pointerover', { bubbles: true }));
        await fixture.whenStable();

        const tooltip = tooltipOf(element)!;
        expect(tooltip.textContent).toContain('Mesa 5');
        expect(tooltip.querySelector('.floor-map__tooltip-code')!.textContent).toBe('RDAF-00005');
        expect(tooltip.textContent).toContain('Indisponível');
        expect(tooltip.querySelector('.floor-map__tooltip-capacity')).toBeNull();
    });

    it('mostra a capacidade da sala sob o ponteiro', async () => {
        const { fixture, element } = await renderMap();

        element.querySelector('[data-identification="BCP01S035"] rect')!.dispatchEvent(new MouseEvent('pointerover', { bubbles: true }));
        await fixture.whenStable();

        expect(tooltipOf(element)!.querySelector('.floor-map__tooltip-capacity')!.textContent!.trim()).toBe('Até 4 pessoas');
        expect(element.querySelector('[data-identification="BCP01S035"]')!.getAttribute('aria-label')).toBe('Cabine de estudo (BCP01S035), até 4 pessoas: disponível');
    });

    it('usa o tipo e o código como nome da mesa sem nome próprio', async () => {
        const { fixture, element } = await renderMap([{ id: 'd6', externalId: 'DESK-RDAF-00006', name: 'DESK-RDAF-00006', type: 'Desk', available: true }]);

        element.querySelector('[data-identification="RDAF-00006"] rect')!.dispatchEvent(new MouseEvent('pointerover', { bubbles: true }));
        await fixture.whenStable();

        expect(tooltipOf(element)!.querySelector('.floor-map__tooltip-name')!.textContent).toBe('Mesa RDAF-00006');
        expect(tooltipOf(element)!.querySelector('.floor-map__tooltip-code')).toBeNull();
    });

    it('mostra a dica ao focar o recurso e a esconde ao sair dele', async () => {
        const { fixture, element } = await renderMap();
        const desk = element.querySelector('[data-identification="RDAF-00006"]')!;

        desk.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));
        await fixture.whenStable();
        expect(tooltipOf(element)!.textContent).toContain('Mesa 6');

        desk.dispatchEvent(new FocusEvent('focusout', { bubbles: true }));
        await fixture.whenStable();
        expect(tooltipOf(element)).toBeNull();
    });

    it('fecha a dica com Esc, sem mover o ponteiro nem o foco', async () => {
        const { fixture, element } = await renderMap();
        element.querySelector('[data-identification="RDAF-00005"] rect')!.dispatchEvent(new MouseEvent('pointerover', { bubbles: true }));
        await fixture.whenStable();

        document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab' }));
        await fixture.whenStable();
        expect(tooltipOf(element)).not.toBeNull();

        document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
        await fixture.whenStable();
        expect(tooltipOf(element)).toBeNull();
    });

    it('esconde a dica quando o ponteiro deixa a planta ou para sobre área sem recurso', async () => {
        const { fixture, element } = await renderMap();
        const stage = element.querySelector('.floor-map__stage')!;
        const hoverDesk = () => element.querySelector('[data-identification="RDAF-00006"] rect')!.dispatchEvent(new MouseEvent('pointerover', { bubbles: true }));

        hoverDesk();
        await fixture.whenStable();
        stage.dispatchEvent(new MouseEvent('pointerleave'));
        await fixture.whenStable();
        expect(tooltipOf(element)).toBeNull();

        hoverDesk();
        await fixture.whenStable();
        element.querySelector('[data-identification="BCP01S034"] .floor')!.dispatchEvent(new MouseEvent('pointerover', { bubbles: true }));
        await fixture.whenStable();
        expect(tooltipOf(element)).toBeNull();
    });
});

describe('FloorMap: zoom e navegação', () => {
    /** Área de 400 x 300 px: o jsdom não calcula layout, então as medidas são simuladas. */
    async function renderSized() {
        const rendered = await renderMap();
        const container = rendered.element.querySelector<HTMLElement>('.floor-map')!;
        vi.spyOn(container, 'getBoundingClientRect').mockReturnValue(new DOMRect(0, 0, 400, 300));
        const stage = rendered.element.querySelector<HTMLElement>('.floor-map__stage')!;
        const press = async (key: string) => {
            container.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true }));
            await rendered.fixture.whenStable();
        };
        return { ...rendered, container, stage, press };
    }

    const button = (element: HTMLElement, label: string) => element.querySelector<HTMLButtonElement>(`button[aria-label="${label}"]`)!;

    it('amplia, reduz e restaura pelos botões', async () => {
        const { fixture, element, stage } = await renderSized();
        expect(button(element, 'Reduzir').disabled).toBe(true);

        button(element, 'Ampliar').click();
        await fixture.whenStable();
        expect(stage.style.transform).toBe('translate(-100px, -75px) scale(1.5)');
        expect(button(element, 'Reduzir').disabled).toBe(false);

        button(element, 'Voltar ao tamanho original').click();
        await fixture.whenStable();
        expect(stage.style.transform).toBe('translate(0px, 0px) scale(1)');
    });

    it('amplia pela roda mantendo parado o ponto sob o ponteiro', async () => {
        const { fixture, stage } = await renderSized();

        const wheel = new WheelEvent('wheel', { deltaY: -100, clientX: 100, clientY: 100, bubbles: true, cancelable: true });
        stage.dispatchEvent(wheel);
        await fixture.whenStable();

        const scale = Math.exp(0.2);
        expect(wheel.defaultPrevented).toBe(true);
        expect(stage.style.transform).toBe(`translate(${100 - 100 * scale}px, ${100 - 100 * scale}px) scale(${scale})`);
    });

    it('deixa a roda rolar a página quando o zoom já está no limite', async () => {
        const { stage } = await renderSized();

        const wheel = new WheelEvent('wheel', { deltaY: 100, bubbles: true, cancelable: true });
        stage.dispatchEvent(wheel);

        expect(wheel.defaultPrevented).toBe(false);
    });

    it('controla o zoom pelo teclado e move a planta ampliada pelas setas', async () => {
        const { stage, press } = await renderSized();

        await press('+');
        expect(stage.style.transform).toBe('translate(-100px, -75px) scale(1.5)');

        await press('ArrowLeft');
        expect(stage.style.transform).toBe('translate(-60px, -75px) scale(1.5)');

        await press('ArrowLeft');
        await press('ArrowLeft');
        expect(stage.style.transform).toBe('translate(0px, -75px) scale(1.5)');

        await press('0');
        expect(stage.style.transform).toBe('translate(0px, 0px) scale(1)');
    });

    it('arrasta a planta ampliada sem selecionar o recurso sob o ponteiro', async () => {
        const { fixture, element, stage, press } = await renderSized();
        const selected = vi.fn();
        fixture.componentInstance.resourceSelected.subscribe(selected);
        const desk = element.querySelector('[data-identification="RDAF-00006"] rect')!;
        await press('+');

        desk.dispatchEvent(new MouseEvent('pointerdown', { button: 0, clientX: 100, clientY: 100, bubbles: true }));
        desk.dispatchEvent(new MouseEvent('pointermove', { clientX: 130, clientY: 120, bubbles: true }));
        desk.dispatchEvent(new MouseEvent('pointerup', { clientX: 130, clientY: 120, bubbles: true }));
        desk.dispatchEvent(new MouseEvent('click', { bubbles: true }));
        await fixture.whenStable();

        expect(stage.style.transform).toBe('translate(-70px, -55px) scale(1.5)');
        expect(selected).not.toHaveBeenCalled();

        desk.dispatchEvent(new MouseEvent('pointerdown', { button: 0, clientX: 100, clientY: 100, bubbles: true }));
        desk.dispatchEvent(new MouseEvent('pointerup', { clientX: 101, clientY: 100, bubbles: true }));
        desk.dispatchEvent(new MouseEvent('click', { bubbles: true }));
        expect(selected).toHaveBeenCalledOnce();
    });

    /** Evento de um dedo na tela (o jsdom não cria PointerEvent com pointerId e pointerType). */
    const finger = (type: string, pointerId: number, clientX: number, clientY: number) => {
        const event = new MouseEvent(type, { clientX, clientY, bubbles: true });
        Object.defineProperties(event, { pointerId: { value: pointerId }, pointerType: { value: 'touch' } });
        return event;
    };

    it('amplia com dois dedos mantendo parado o ponto entre eles, sem selecionar o recurso', async () => {
        const { fixture, element, stage } = await renderSized();
        const selected = vi.fn();
        fixture.componentInstance.resourceSelected.subscribe(selected);
        const desk = element.querySelector('[data-identification="RDAF-00006"] rect')!;

        desk.dispatchEvent(finger('pointerdown', 1, 180, 150));
        desk.dispatchEvent(finger('pointerdown', 2, 220, 150));
        desk.dispatchEvent(finger('pointermove', 1, 160, 150));
        desk.dispatchEvent(finger('pointermove', 2, 240, 150));
        await fixture.whenStable();

        expect(stage.style.transform).toBe('translate(-200px, -150px) scale(2)');

        desk.dispatchEvent(finger('pointerup', 1, 160, 150));
        desk.dispatchEvent(finger('pointerup', 2, 240, 150));
        desk.dispatchEvent(new MouseEvent('click', { bubbles: true }));
        expect(selected).not.toHaveBeenCalled();
    });

    it('não reduz a planta abaixo do tamanho original ao aproximar os dedos', async () => {
        const { fixture, stage } = await renderSized();

        stage.dispatchEvent(finger('pointerdown', 1, 100, 100));
        stage.dispatchEvent(finger('pointerdown', 2, 300, 100));
        stage.dispatchEvent(finger('pointermove', 2, 150, 100));
        await fixture.whenStable();

        expect(stage.style.transform).toBe('translate(0px, 0px) scale(1)');
    });
});

describe('FloorMap: legenda e marcas além da cor', () => {
    it('insere na planta a hachura usada pelos indisponíveis', async () => {
        const { element } = await renderMap();

        expect(element.querySelector('svg > defs > pattern#saea-map-hatch')).not.toBeNull();
        expect(element.querySelectorAll('[data-component="ROOM"]')).toHaveLength(2);
    });

    it('explica os estados na legenda', async () => {
        const { element } = await renderMap();

        const items = [...element.querySelectorAll('.floor-map__legend li')].map((item) => item.textContent?.trim());
        expect(items).toEqual(['Disponível', 'Indisponível', 'Selecionado', 'Não reservável']);
    });
});
