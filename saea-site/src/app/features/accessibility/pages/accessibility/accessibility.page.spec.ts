import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AccessibilityPage } from './accessibility.page';

describe('AccessibilityPage', () => {
    function render(): HTMLElement {
        TestBed.configureTestingModule({ imports: [AccessibilityPage], providers: [provideRouter([])] });
        const fixture = TestBed.createComponent(AccessibilityPage);
        fixture.detectChanges();
        return fixture.nativeElement as HTMLElement;
    }

    it('apresenta os recursos em seções com título', () => {
        const element = render();

        expect(element.querySelector('main h1')?.textContent).toBe('Acessibilidade');
        expect([...element.querySelectorAll('h2')].map((heading) => heading.textContent)).toEqual(['Atalhos de teclado', 'Planta do andar', 'Libras', 'Leitores de tela', 'Aparência', 'Encontrou uma barreira?']);
    });

    it('lista os atalhos do eMAG e as teclas da planta em tabelas', () => {
        const element = render();
        const [page, map] = [...element.querySelectorAll('table')];
        const keys = (table: Element) => [...table.querySelectorAll('tbody kbd')].map((key) => key.textContent);

        expect(keys(page)).toEqual(['Alt + 1', 'Alt + 2', 'Alt + 4', 'Esc']);
        expect(keys(map)).toEqual(['Tab', 'Enter ou Espaço', '+ e −', 'Setas', '0']);
        expect(page.querySelector('caption')?.textContent?.trim()).toBe('Atalhos das páginas internas');
    });

    it('aponta para o VLibras numa nova aba, avisando quem usa leitor de tela', () => {
        const link = render().querySelector<HTMLAnchorElement>('a[href="https://vlibras.gov.br"]')!;

        expect(link.target).toBe('_blank');
        expect(link.rel).toBe('noopener');
        expect(link.textContent).toContain('(abre em nova aba)');
    });

    it('leva de volta ao sistema', () => {
        expect(render().querySelector('a.accessibility__back')?.getAttribute('href')).toBe('/');
    });
});
