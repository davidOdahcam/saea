import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from 'primeng/button';
import { Popover } from 'primeng/popover';
import { AuthService } from '@/app/core/auth/auth.service';
import { ROLE_LABELS } from '@/app/core/auth/models/auth.model';
import { LayoutService } from '@/app/core/layout/layout.service';
import { UfrrjLogo } from '@/app/shared/components/ufrrj-logo/ufrrj-logo';

@Component({
    selector: 'app-topbar',
    imports: [RouterLink, Button, Popover, UfrrjLogo],
    template: `
        <header class="layout-topbar">
            <div class="layout-topbar-logo-container">
                <button type="button" class="layout-menu-button layout-topbar-action" (click)="layoutService.onMenuToggle()" aria-label="Menu principal" aria-controls="menu-principal" [attr.aria-expanded]="layoutService.isMenuVisible()">
                    <i class="pi pi-bars" aria-hidden="true"></i>
                </button>
                <!-- No celular só cabe a assinatura; o nome do sistema continua disponível para leitores de tela. -->
                <a class="layout-topbar-logo" routerLink="/">
                    <app-ufrrj-logo alt="UFRRJ" />
                    <span class="layout-topbar-logo-divider hidden sm:block" aria-hidden="true"></span>
                    <span class="sr-only sm:not-sr-only">SAEA</span>
                </a>
            </div>

            <div class="layout-topbar-actions">
                <button type="button" class="layout-topbar-action" (click)="toggleTheme()" [attr.aria-label]="themeLabel()" [title]="themeLabel()">
                    <i [class]="layoutService.isDarkTheme() ? 'pi pi-sun' : 'pi pi-moon'" aria-hidden="true"></i>
                </button>

                @if (auth.user(); as user) {
                    <!-- O nome acessível é o texto do botão (nome e papel), que no celular fica só para leitores de tela. -->
                    <button #userButton type="button" class="topbar-user" (click)="userMenu.toggle($event)" aria-haspopup="dialog" [attr.aria-expanded]="userMenuOpen()">
                        <span class="user-avatar" aria-hidden="true">{{ initials() }}</span>
                        <span class="topbar-user__text sr-only md:not-sr-only">
                            <span class="topbar-user__name">{{ user.fullName }}</span
                            ><span class="sr-only">, </span>
                            <span class="topbar-user__role">{{ roleLabel() }}</span>
                        </span>
                    </button>

                    <p-popover #userMenu appendTo="body" styleClass="user-popover" ariaLabel="Conta do usuário" (onShow)="userMenuOpen.set(true)" (onHide)="onUserMenuHide(userButton)">
                        <div class="user-popover__header">
                            <span class="user-avatar user-avatar--large" aria-hidden="true">{{ initials() }}</span>
                            <div class="user-popover__identity">
                                <strong>{{ user.fullName }}</strong>
                                <span class="user-popover__email">{{ user.email }}</span>
                                <span class="user-popover__role"><i class="pi pi-shield" aria-hidden="true"></i> {{ roleLabel() }}</span>
                            </div>
                        </div>
                        <div class="user-popover__footer">
                            <p-button label="Sair" icon="pi pi-sign-out" severity="danger" [outlined]="true" styleClass="w-full" (onClick)="logout(userMenu)" />
                        </div>
                    </p-popover>
                }
            </div>
        </header>
    `,
    styles: `
        .layout-topbar-logo-divider {
            width: 1px;
            height: 2rem;
            background: var(--surface-border);
        }
        .topbar-user {
            display: inline-flex;
            align-items: center;
            gap: 0.55rem;
            padding: 0.25rem 0.75rem 0.25rem 0.25rem;
            border: 0;
            border-radius: 999px;
            background: transparent;
            color: var(--text-color);
            cursor: pointer;
            transition: background-color var(--element-transition-duration);
        }
        .topbar-user:hover,
        .topbar-user:focus-visible {
            background: var(--surface-hover);
        }
        .topbar-user:focus-visible {
            outline: var(--focus-ring-width) var(--focus-ring-style) var(--focus-ring-color);
            outline-offset: var(--focus-ring-offset);
        }
        .topbar-user__text {
            display: flex;
            flex-direction: column;
            align-items: flex-start;
            line-height: 1.15;
        }
        .topbar-user__name {
            font-size: 0.85rem;
            font-weight: 600;
            max-width: 12rem;
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
        }
        .topbar-user__role {
            font-size: 0.7rem;
            color: var(--text-color-secondary);
            text-transform: uppercase;
            letter-spacing: 0.04em;
        }
    `
})
export class AppTopbar {
    protected readonly layoutService = inject(LayoutService);
    protected readonly auth = inject(AuthService);

    protected readonly userMenuOpen = signal(false);

    protected readonly themeLabel = computed(() => (this.layoutService.isDarkTheme() ? 'Usar tema claro' : 'Usar tema escuro'));
    protected readonly roleLabel = computed(() => {
        const role = this.auth.role();
        return role ? ROLE_LABELS[role] : '';
    });

    protected readonly initials = computed(() => {
        const parts = (this.auth.user()?.fullName ?? '').trim().split(/\s+/).filter(Boolean);
        if (parts.length === 0) return '?';
        const first = parts[0][0];
        const last = parts.length > 1 ? parts[parts.length - 1][0] : '';
        return (first + last).toUpperCase();
    });

    protected toggleTheme(): void {
        this.layoutService.setDarkTheme(!this.layoutService.isDarkTheme());
    }

    /** Devolve o foco ao botão que abriu o painel, inclusive quando ele fecha com Esc. */
    protected onUserMenuHide(button: HTMLButtonElement): void {
        this.userMenuOpen.set(false);
        const active = document.activeElement;
        if (!active || active === document.body || active.closest('.user-popover')) button.focus();
    }

    protected logout(menu: Popover): void {
        menu.hide();
        this.auth.logout();
    }
}
