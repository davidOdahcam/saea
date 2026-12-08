import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LayoutService } from '@/app/core/layout/layout.service';
import { UfrrjLogo } from './ufrrj-logo';

describe('UfrrjLogo', () => {
    const isDarkTheme = signal(false);

    beforeEach(() => {
        isDarkTheme.set(false);
        TestBed.configureTestingModule({ imports: [UfrrjLogo], providers: [{ provide: LayoutService, useValue: { isDarkTheme } }] });
    });

    function image(fixture: { nativeElement: unknown }): HTMLImageElement {
        return (fixture.nativeElement as HTMLElement).querySelector('img')!;
    }

    it('usa a versão colorida no tema claro, com o nome da universidade como texto alternativo', () => {
        const fixture = TestBed.createComponent(UfrrjLogo);
        fixture.detectChanges();

        expect(image(fixture).getAttribute('src')).toBe('brand/ufrrj-logo.svg');
        expect(image(fixture).alt).toBe('Universidade Federal Rural do Rio de Janeiro (UFRRJ)');
        expect(image(fixture).style.height).toBe('3rem');
    });

    it('troca para a versão negativa quando o tema escuro é ligado', () => {
        const fixture = TestBed.createComponent(UfrrjLogo);
        fixture.detectChanges();

        isDarkTheme.set(true);
        fixture.detectChanges();

        expect(image(fixture).getAttribute('src')).toBe('brand/ufrrj-logo-negative.svg');
    });

    it('aceita outra altura e outro texto alternativo', () => {
        const fixture = TestBed.createComponent(UfrrjLogo);
        fixture.componentRef.setInput('height', '4.5rem');
        fixture.componentRef.setInput('alt', 'UFRRJ');
        fixture.detectChanges();

        expect(image(fixture).style.height).toBe('4.5rem');
        expect(image(fixture).alt).toBe('UFRRJ');
    });
});
