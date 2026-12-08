import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthCard } from './auth-card';

describe('AuthCard', () => {
    beforeEach(() => TestBed.configureTestingModule({ imports: [AuthCard], providers: [provideRouter([])] }));

    it('leva à página de acessibilidade', () => {
        const fixture = TestBed.createComponent(AuthCard);
        fixture.componentRef.setInput('title', 'Entrar');
        fixture.detectChanges();

        expect((fixture.nativeElement as HTMLElement).querySelector('a.auth-card__accessibility')?.getAttribute('href')).toBe('/accessibility');
    });

    it('mostra a assinatura da UFRRJ acima do título e do nome do sistema', () => {
        const fixture = TestBed.createComponent(AuthCard);
        fixture.componentRef.setInput('title', 'Entrar');
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;

        expect(element.querySelector('app-ufrrj-logo img')?.getAttribute('alt')).toBe('Universidade Federal Rural do Rio de Janeiro (UFRRJ)');
        expect(element.querySelector('h1')?.textContent).toBe('Entrar');
        expect(element.querySelector('h1 + p')?.textContent).toBe('Sistema de Alocação de Espaço Acadêmico');
    });
});
