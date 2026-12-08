import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { NotFoundPage } from '../pages/not-found/not-found.page';
import { EmptyState } from './empty-state/empty-state';
import { PageHero } from './page-hero/page-hero';

@Component({
    imports: [PageHero, EmptyState],
    template: `
        <app-page-hero title="Minhas reservas" description="Acompanhe suas reservas." icon="pi-list" [breadcrumb]="[{ label: 'Reservas', route: '/member' }, { label: 'Minhas reservas' }]">
            <button type="button">Nova reserva</button>
        </app-page-hero>
        <app-empty-state title="Nenhuma reserva" description="Você ainda não fez reservas." />
    `
})
class Host {}

describe('componentes compartilhados', () => {
    beforeEach(() => TestBed.configureTestingModule({ providers: [provideRouter([])] }));

    it('page-hero exibe título, descrição, trilha e ações', () => {
        const fixture = TestBed.createComponent(Host);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;

        expect(element.querySelector('h1')?.textContent).toBe('Minhas reservas');
        expect(element.querySelector('.page-hero__description')?.textContent).toBe('Acompanhe suas reservas.');
        expect(element.querySelector('.page-hero__trail-link')?.getAttribute('href')).toBe('/member');
        expect(element.querySelector('[aria-current="page"]')?.textContent).toBe('Minhas reservas');
        expect(element.querySelector('.page-hero__actions button')?.textContent).toBe('Nova reserva');
    });

    it('empty-state exibe título e descrição', () => {
        const fixture = TestBed.createComponent(Host);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;

        expect(element.querySelector('.empty-state__title')?.textContent).toBe('Nenhuma reserva');
        expect(element.querySelector('.empty-state__description')?.textContent).toBe('Você ainda não fez reservas.');
    });

    it('página 404 oferece o caminho de volta ao início', () => {
        const fixture = TestBed.createComponent(NotFoundPage);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;

        expect(element.querySelector('h1')?.textContent).toBe('Página não encontrada');
        expect(element.querySelector('a')?.getAttribute('href')).toBe('/');
    });
});
