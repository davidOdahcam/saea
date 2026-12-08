import { NgClass } from '@angular/common';
import { afterNextRender, Component, computed, effect, ElementRef, inject, Injector, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, NavigationStart, Router, RouterOutlet } from '@angular/router';
import { AuthService } from '@/app/core/auth/auth.service';
import { LayoutService } from '@/app/core/layout/layout.service';
import { AppFooter } from './app.footer';
import { AppSidebar } from './app.sidebar';
import { AppTopbar } from './app.topbar';

@Component({
    selector: 'app-layout',
    imports: [NgClass, RouterOutlet, AppTopbar, AppSidebar, AppFooter],
    template: `
        <div class="layout-wrapper" [ngClass]="containerClass()">
            <!-- Atalhos do eMAG: Alt+1, Alt+2 e Alt+4 (no Firefox, Alt+Shift+número). Não há busca geral, por isso não há o 3. -->
            <div class="layout-skip-links">
                <a class="layout-skip-link" href="#conteudo" accesskey="1" (click)="skipToContent($event)">Ir para o conteúdo [1]</a>
                <a class="layout-skip-link" href="#menu-principal" accesskey="2" (click)="skipToMenu($event)">Ir para o menu [2]</a>
                <a class="layout-skip-link" href="#rodape" accesskey="4" (click)="skipToFooter($event)">Ir para o rodapé [4]</a>
            </div>
            <app-topbar />
            <app-sidebar [role]="auth.role()" />
            <div class="layout-main-container">
                <main #main id="conteudo" class="layout-main" tabindex="-1">
                    <router-outlet />
                </main>
                <app-footer />
            </div>
            <div class="layout-mask"></div>
        </div>
    `
})
export class AppLayout {
    protected readonly auth = inject(AuthService);
    private readonly layoutService = inject(LayoutService);
    private readonly main = viewChild.required<ElementRef<HTMLElement>>('main');
    private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
    private readonly injector = inject(Injector);

    protected readonly containerClass = computed(() => {
        const config = this.layoutService.layoutConfig();
        const state = this.layoutService.layoutState();
        return {
            'layout-overlay': config.menuMode === 'overlay',
            'layout-static': config.menuMode === 'static',
            'layout-static-inactive': state.staticMenuDesktopInactive && config.menuMode === 'static',
            'layout-overlay-active': state.overlayMenuActive,
            'layout-mobile-active': state.mobileMenuActive
        };
    });

    constructor() {
        effect(() => document.body.classList.toggle('blocked-scroll', this.layoutService.layoutState().mobileMenuActive));

        // Ao trocar de tela, o foco vai para o conteúdo novo, e quem usa leitor de tela percebe a
        // mudança em vez de continuar no link do menu. A navegação que criou o layout fica de fora.
        let navigating = false;
        inject(Router)
            .events.pipe(takeUntilDestroyed())
            .subscribe((event) => {
                if (event instanceof NavigationStart) navigating = true;
                if (event instanceof NavigationEnd && navigating) {
                    navigating = false;
                    this.main().nativeElement.focus({ preventScroll: true });
                }
            });
    }

    /** O href com # levaria à raiz, por causa do base href. */
    protected skipToContent(event: Event): void {
        event.preventDefault();
        this.main().nativeElement.focus();
    }

    protected skipToMenu(event: Event): void {
        event.preventDefault();
        if (!this.layoutService.isMenuVisible()) this.layoutService.onMenuToggle();
        afterNextRender(() => this.host.nativeElement.querySelector<HTMLElement>('#menu-principal .layout-menu a')?.focus(), { injector: this.injector });
    }

    protected skipToFooter(event: Event): void {
        event.preventDefault();
        this.host.nativeElement.querySelector<HTMLElement>('#rodape')?.focus();
    }
}
