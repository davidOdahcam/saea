import { TestBed } from '@angular/core/testing';
import { VLIBRAS_SCRIPT_ID, VLIBRAS_URL, VLibrasLoader } from './vlibras';

type VLibrasWindow = Window & { VLibras?: { Widget?: unknown } };

describe('VLibrasLoader', () => {
    const script = () => document.getElementById(VLIBRAS_SCRIPT_ID) as HTMLScriptElement | null;

    afterEach(() => {
        script()?.remove();
        delete (window as VLibrasWindow).VLibras;
    });

    it('carrega o script oficial do VLibras de forma assíncrona', () => {
        TestBed.inject(VLibrasLoader).start();

        expect(script()?.src).toBe(`${VLIBRAS_URL}/vlibras-plugin.js`);
        expect(script()?.async).toBe(true);
    });

    it('não carrega o script duas vezes', () => {
        const loader = TestBed.inject(VLibrasLoader);
        loader.start();
        loader.start();

        expect(document.querySelectorAll(`#${VLIBRAS_SCRIPT_ID}`)).toHaveLength(1);
    });

    it('inicia o widget com o endereço do VLibras quando o script chega', () => {
        const Widget = vi.fn();
        (window as VLibrasWindow).VLibras = { Widget };
        TestBed.inject(VLibrasLoader).start();

        script()?.dispatchEvent(new Event('load'));

        expect(Widget).toHaveBeenCalledWith(VLIBRAS_URL);
    });

    it('espera a página terminar de carregar para não atrasá-la', () => {
        const readyState = vi.spyOn(document, 'readyState', 'get').mockReturnValue('interactive');
        TestBed.inject(VLibrasLoader).start();
        expect(script()).toBeNull();

        readyState.mockReturnValue('complete');
        window.dispatchEvent(new Event('load'));

        expect(script()?.src).toBe(`${VLIBRAS_URL}/vlibras-plugin.js`);
        readyState.mockRestore();
    });

    it('não quebra o site se o script chegar sem o widget', () => {
        TestBed.inject(VLibrasLoader).start();

        expect(() => script()?.dispatchEvent(new Event('load'))).not.toThrow();
    });
});
