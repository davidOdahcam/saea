import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from '@/app/core/auth/auth.service';
import { AuthenticatedUser, UserRole } from '@/app/core/auth/models/auth.model';
import { LayoutService } from '@/app/core/layout/layout.service';
import { AppLayout } from './app.layout';

@Component({ template: '' })
class BlankPage {}

describe('AppLayout', () => {
    const role = signal<UserRole | null>('Admin');
    const user = signal<AuthenticatedUser | null>({ id: '1', fullName: 'Davi Rocha', email: 'davi@saea.ufrrj.br', role: 'Admin' });

    function render(): { fixture: ComponentFixture<AppLayout>; element: HTMLElement; layout: LayoutService } {
        TestBed.configureTestingModule({
            imports: [AppLayout],
            providers: [provideRouter([{ path: '**', component: BlankPage }]), { provide: AuthService, useValue: { role, user, logout: vi.fn() } }]
        });
        const fixture = TestBed.createComponent(AppLayout);
        fixture.detectChanges();
        return { fixture, element: fixture.nativeElement as HTMLElement, layout: TestBed.inject(LayoutService) };
    }

    function openMobileMenu(fixture: ComponentFixture<AppLayout>, layout: LayoutService): void {
        vi.spyOn(layout, 'isDesktop').mockReturnValue(false);
        layout.onMenuToggle();
        fixture.detectChanges();
    }

    const desktopWidth = window.innerWidth;

    function resize(width: number): void {
        Object.defineProperty(window, 'innerWidth', { configurable: true, value: width });
        window.dispatchEvent(new Event('resize'));
    }

    beforeEach(() => role.set('Admin'));
    afterEach(() => {
        vi.restoreAllMocks();
        resize(desktopWidth);
        document.body.classList.remove('blocked-scroll');
    });

    it('mostra no menu os grupos e as telas do papel, com o link de cada uma', () => {
        const { element } = render();

        expect([...element.querySelectorAll('.layout-menuitem-root-text')].map((group) => group.textContent)).toEqual(['Operação', 'Administração']);
        expect([...element.querySelectorAll('.layout-menu a')].map((link) => [link.textContent?.trim(), link.getAttribute('href')])).toEqual([
            ['Pedidos pendentes', '/manager/approvals'],
            ['Reservas aprovadas', '/manager/reservations'],
            ['Bloqueios', '/manager/blocks'],
            ['QR Codes de check-in', '/manager/qr-codes'],
            ['Usuários', '/manager/users']
        ]);
    });

    it('não mostra a administração no menu do gestor', () => {
        role.set('Manager');
        const { element } = render();

        expect(element.textContent).not.toContain('Usuários');
    });

    it('no celular, abre o menu sobre a página e o fecha ao escolher uma tela', async () => {
        const { fixture, element, layout } = render();
        const wrapper = element.querySelector('.layout-wrapper')!;

        openMobileMenu(fixture, layout);
        expect(wrapper.classList).toContain('layout-mobile-active');
        expect(document.body.classList).toContain('blocked-scroll');

        element.querySelector<HTMLAnchorElement>('.layout-menu a')!.click();
        await fixture.whenStable();
        fixture.detectChanges();

        expect(wrapper.classList).not.toContain('layout-mobile-active');
        expect(document.body.classList).not.toContain('blocked-scroll');
    });

    it('fecha o menu aberto ao clicar fora dele', async () => {
        const { fixture, element, layout } = render();
        openMobileMenu(fixture, layout);
        await new Promise((resolve) => setTimeout(resolve));

        element.querySelector<HTMLElement>('.layout-sidebar')!.click();
        expect(layout.layoutState().mobileMenuActive).toBe(true);

        element.querySelector<HTMLElement>('.layout-main')!.click();
        expect(layout.layoutState().mobileMenuActive).toBe(false);
    });

    it('marca o topo, o menu, o conteúdo e o rodapé como regiões da página', () => {
        const { element } = render();

        expect(element.querySelector('header.layout-topbar')).not.toBeNull();
        expect(element.querySelector('nav#menu-principal')?.getAttribute('aria-label')).toBe('Menu principal');
        expect(element.querySelector('main#conteudo')).not.toBeNull();
        expect(element.querySelector('footer.layout-footer')).not.toBeNull();
        expect([...element.querySelectorAll('.layout-menu > li > ul')].map((group) => group.getAttribute('aria-label'))).toEqual(['Operação', 'Administração']);
    });

    it('marca no menu a tela atual', async () => {
        const { fixture, element } = render();

        await TestBed.inject(Router).navigateByUrl('/manager/blocks');
        fixture.detectChanges();

        expect([...element.querySelectorAll('.layout-menu a[aria-current="page"]')].map((link) => link.textContent?.trim())).toEqual(['Bloqueios']);
    });

    it('no celular, deixa o menu fechado fora do alcance do teclado e leva o foco a ele quando abre', async () => {
        const { fixture, element, layout } = render();
        const menu = element.querySelector('nav')!;
        const toggle = element.querySelector('.layout-menu-button')!;
        expect(menu.hasAttribute('inert')).toBe(false);
        expect(toggle.getAttribute('aria-expanded')).toBe('true');

        resize(400);
        fixture.detectChanges();
        expect(menu.hasAttribute('inert')).toBe(true);
        expect(toggle.getAttribute('aria-expanded')).toBe('false');

        layout.onMenuToggle();
        fixture.detectChanges();
        await new Promise((resolve) => setTimeout(resolve));

        expect(menu.hasAttribute('inert')).toBe(false);
        expect(toggle.getAttribute('aria-expanded')).toBe('true');
        expect(document.activeElement).toBe(element.querySelector('.layout-menu a'));
    });

    it('fecha o menu do celular com Esc e devolve o foco ao botão do menu', () => {
        const { fixture, element, layout } = render();
        openMobileMenu(fixture, layout);

        document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
        expect(layout.layoutState().mobileMenuActive).toBe(true);

        document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
        fixture.detectChanges();

        expect(layout.layoutState().mobileMenuActive).toBe(false);
        expect(document.activeElement).toBe(element.querySelector('.layout-menu-button'));
    });

    it('leva o foco ao conteúdo quando a pessoa troca de tela', async () => {
        const { fixture, element } = render();
        const link = element.querySelector<HTMLAnchorElement>('.layout-menu a')!;
        link.focus();

        link.click();
        await fixture.whenStable();

        expect(document.activeElement).toBe(element.querySelector('main'));
    });

    function skipLink(element: HTMLElement, key: string): HTMLAnchorElement {
        return element.querySelector<HTMLAnchorElement>(`.layout-skip-link[accesskey="${key}"]`)!;
    }

    it('abre a página com os atalhos do eMAG para o conteúdo, o menu e o rodapé', () => {
        const { element } = render();
        const links = [...element.querySelectorAll<HTMLAnchorElement>('.layout-skip-link')];

        expect(element.querySelector('.layout-wrapper')!.firstElementChild).toBe(element.querySelector('.layout-skip-links'));
        expect(links.map((link) => [link.accessKey, link.textContent, link.getAttribute('href')])).toEqual([
            ['1', 'Ir para o conteúdo [1]', '#conteudo'],
            ['2', 'Ir para o menu [2]', '#menu-principal'],
            ['4', 'Ir para o rodapé [4]', '#rodape']
        ]);
    });

    it('leva o foco ao conteúdo pelo atalho 1', () => {
        const { element } = render();

        skipLink(element, '1').click();

        expect(document.activeElement).toBe(element.querySelector('main'));
    });

    it('leva o foco ao primeiro item do menu pelo atalho 2', async () => {
        const { fixture, element } = render();

        skipLink(element, '2').click();
        await fixture.whenStable();

        expect(document.activeElement).toBe(element.querySelector('.layout-menu a'));
    });

    it('abre o menu recolhido antes de levar o foco a ele pelo atalho 2', async () => {
        const { fixture, element, layout } = render();
        layout.onMenuToggle();
        fixture.detectChanges();
        expect(layout.isMenuVisible()).toBe(false);

        skipLink(element, '2').click();
        await fixture.whenStable();

        expect(layout.isMenuVisible()).toBe(true);
        expect(document.activeElement).toBe(element.querySelector('.layout-menu a'));
    });

    it('leva o foco ao rodapé pelo atalho 4', () => {
        const { element } = render();

        skipLink(element, '4').click();

        expect(document.activeElement).toBe(element.querySelector('footer#rodape'));
    });

    it('mostra no rodapé o ano corrente e o link para a página de acessibilidade', () => {
        const { element } = render();
        const footer = element.querySelector('.layout-footer')!;

        expect(footer.textContent).toContain(`© ${new Date().getFullYear()} SAEA`);
        expect(footer.querySelector('a')?.getAttribute('href')).toBe('/accessibility');
    });
});
