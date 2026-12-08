import { Component, effect, ElementRef, inject, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { UserRole } from '@/app/core/auth/models/auth.model';
import { LayoutService } from '@/app/core/layout/layout.service';
import { AppMenu } from './app.menu';

@Component({
    selector: 'app-sidebar',
    imports: [AppMenu],
    template: `
        <nav id="menu-principal" class="layout-sidebar" aria-label="Menu principal" tabindex="-1" [attr.inert]="layoutService.isMenuVisible() ? null : ''">
            <app-menu [role]="role()" />
        </nav>
    `
})
export class AppSidebar {
    readonly role = input<UserRole | null>(null);

    protected readonly layoutService = inject(LayoutService);
    private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);

    constructor() {
        inject(Router)
            .events.pipe(
                filter((event) => event instanceof NavigationEnd),
                takeUntilDestroyed()
            )
            .subscribe(() => this.layoutService.closeMenu());

        effect((onCleanup) => {
            if (!this.layoutService.isSidebarActive()) return;

            const listener = (event: MouseEvent) => {
                if (this.isOutside(event)) this.layoutService.closeMenu();
            };
            const escape = (event: KeyboardEvent) => {
                if (event.key !== 'Escape') return;
                this.layoutService.closeMenu();
                this.toggleButton()?.focus();
            };
            // O menu aberto sobre a página recebe o foco, para quem usa teclado ou leitor de tela.
            const timer = setTimeout(() => {
                document.addEventListener('click', listener);
                this.element.nativeElement.querySelector<HTMLElement>('.layout-menu a')?.focus();
            });
            document.addEventListener('keydown', escape);
            onCleanup(() => {
                clearTimeout(timer);
                document.removeEventListener('click', listener);
                document.removeEventListener('keydown', escape);
            });
        });
    }

    private toggleButton(): HTMLElement | null {
        return document.querySelector<HTMLElement>('.layout-menu-button');
    }

    private isOutside(event: MouseEvent): boolean {
        const target = event.target as Node;
        const toggle = this.toggleButton();
        return !this.element.nativeElement.contains(target) && !toggle?.contains(target);
    }
}
