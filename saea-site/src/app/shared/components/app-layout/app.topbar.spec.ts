import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from '@/app/core/auth/auth.service';
import { AuthenticatedUser, UserRole } from '@/app/core/auth/models/auth.model';
import { AppTopbar } from './app.topbar';

describe('AppTopbar', () => {
    const user = signal<AuthenticatedUser | null>({ id: '1', fullName: 'Ana Maria Lima', email: 'ana@saea.ufrrj.br', role: 'Manager' });
    const auth = { user, role: signal<UserRole | null>('Manager'), logout: vi.fn() };

    beforeEach(() => TestBed.configureTestingModule({ imports: [AppTopbar], providers: [provideRouter([]), { provide: AuthService, useValue: auth }] }));

    it('mostra as iniciais, o nome e o papel do usuário', () => {
        const fixture = TestBed.createComponent(AppTopbar);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;

        expect(element.querySelector('.user-avatar')?.textContent).toBe('AL');
        expect(element.querySelector('.topbar-user__name')?.textContent).toBe('Ana Maria Lima');
        expect(element.querySelector('.topbar-user__role')?.textContent).toBe('Gestor');
    });

    it('leva à página inicial pela assinatura da UFRRJ e pelo nome do sistema', () => {
        const fixture = TestBed.createComponent(AppTopbar);
        fixture.detectChanges();
        const link = (fixture.nativeElement as HTMLElement).querySelector<HTMLAnchorElement>('a.layout-topbar-logo')!;

        expect(link.getAttribute('href')).toBe('/');
        expect(link.querySelector('img')?.alt).toBe('UFRRJ');
        expect(link.textContent?.trim()).toBe('SAEA');
    });

    it('dá ao botão da conta o nome e o papel que ele mostra, e não as iniciais', () => {
        const fixture = TestBed.createComponent(AppTopbar);
        fixture.detectChanges();
        const button = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('.topbar-user')!;

        expect(button.hasAttribute('aria-label')).toBe(false);
        expect(button.querySelector('.user-avatar')?.getAttribute('aria-hidden')).toBe('true');
        expect(button.querySelector('.topbar-user__text')?.textContent?.trim()).toBe('Ana Maria Lima, Gestor');
        expect(button.getAttribute('aria-haspopup')).toBe('dialog');
        expect(button.getAttribute('aria-expanded')).toBe('false');
    });

    it('indica quando o painel da conta está aberto e devolve o foco ao botão quando ele fecha', () => {
        const fixture = TestBed.createComponent(AppTopbar);
        fixture.detectChanges();
        const button = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('.topbar-user')!;
        const popover = fixture.debugElement.query((node) => node.name === 'p-popover');

        popover.triggerEventHandler('onShow');
        fixture.detectChanges();
        expect(button.getAttribute('aria-expanded')).toBe('true');

        (document.activeElement as HTMLElement | null)?.blur();
        popover.triggerEventHandler('onHide');
        fixture.detectChanges();

        expect(button.getAttribute('aria-expanded')).toBe('false');
        expect(document.activeElement).toBe(button);
    });

    it('não tira o foco que já foi levado a outro elemento quando o painel da conta fecha', () => {
        const fixture = TestBed.createComponent(AppTopbar);
        fixture.detectChanges();
        const popover = fixture.debugElement.query((node) => node.name === 'p-popover');
        const theme = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('.layout-topbar-action:not(.layout-menu-button)')!;

        theme.focus();
        popover.triggerEventHandler('onHide');

        expect(document.activeElement).toBe(theme);
    });

    it('não mostra o menu do usuário sem sessão', () => {
        user.set(null);
        const fixture = TestBed.createComponent(AppTopbar);
        fixture.detectChanges();

        expect((fixture.nativeElement as HTMLElement).querySelector('.topbar-user')).toBeNull();
        user.set({ id: '1', fullName: 'Ana Maria Lima', email: 'ana@saea.ufrrj.br', role: 'Manager' });
    });
});
