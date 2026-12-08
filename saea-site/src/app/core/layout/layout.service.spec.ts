import { TestBed } from '@angular/core/testing';
import { StorageKeys } from './storage-keys';
import { LayoutService } from './layout.service';

describe('LayoutService', () => {
    beforeEach(() => {
        localStorage.clear();
        document.documentElement.classList.remove('app-dark');
    });

    it('restaura o tema escuro salvo', () => {
        localStorage.setItem(StorageKeys.theme, 'dark');

        const service = TestBed.inject(LayoutService);

        expect(service.isDarkTheme()).toBe(true);
        expect(document.documentElement.classList.contains('app-dark')).toBe(true);
    });

    it('aplica e salva a troca de tema', () => {
        const service = TestBed.inject(LayoutService);

        service.setDarkTheme(true);
        TestBed.tick();

        expect(document.documentElement.classList.contains('app-dark')).toBe(true);
        expect(localStorage.getItem(StorageKeys.theme)).toBe('dark');
    });

    it('fecha os menus sobreposto e de celular', () => {
        const service = TestBed.inject(LayoutService);
        service.layoutState.update((state) => ({ ...state, overlayMenuActive: true, mobileMenuActive: true }));

        service.closeMenu();

        expect(service.isSidebarActive()).toBe(false);
    });
});
