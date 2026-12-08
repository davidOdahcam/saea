import { computed, effect, Injectable, signal } from '@angular/core';
import { StorageKeys } from '@/app/core/layout/storage-keys';

export type MenuMode = 'static' | 'overlay';

export interface LayoutConfig {
    darkTheme: boolean;
    menuMode: MenuMode;
}

interface LayoutState {
    staticMenuDesktopInactive: boolean;
    overlayMenuActive: boolean;
    mobileMenuActive: boolean;
}

@Injectable({ providedIn: 'root' })
export class LayoutService {
    readonly layoutConfig = signal<LayoutConfig>({ darkTheme: this.restoreTheme(), menuMode: 'static' });

    readonly layoutState = signal<LayoutState>({
        staticMenuDesktopInactive: false,
        overlayMenuActive: false,
        mobileMenuActive: false
    });

    readonly isDarkTheme = computed(() => this.layoutConfig().darkTheme);
    readonly isOverlay = computed(() => this.layoutConfig().menuMode === 'overlay');
    readonly isSidebarActive = computed(() => this.layoutState().overlayMenuActive || this.layoutState().mobileMenuActive);

    private readonly viewportWidth = signal(window.innerWidth);

    /** Fora de vista, o menu sai do alcance do teclado e dos leitores de tela. */
    readonly isMenuVisible = computed(() => {
        this.viewportWidth();
        const state = this.layoutState();
        if (!this.isDesktop()) return state.mobileMenuActive;
        return this.isOverlay() ? state.overlayMenuActive : !state.staticMenuDesktopInactive;
    });

    private appliedDarkTheme = this.isDarkTheme();

    constructor() {
        this.applyDarkMode(this.appliedDarkTheme);
        window.addEventListener('resize', () => this.viewportWidth.set(window.innerWidth));

        effect(() => {
            const dark = this.isDarkTheme();
            if (dark === this.appliedDarkTheme) return;

            this.appliedDarkTheme = dark;
            this.persistTheme(dark);
            this.transition(() => this.applyDarkMode(dark));
        });
    }

    setDarkTheme(dark: boolean): void {
        this.layoutConfig.update((config) => ({ ...config, darkTheme: dark }));
    }

    onMenuToggle(): void {
        if (this.isOverlay()) {
            this.layoutState.update((state) => ({ ...state, overlayMenuActive: !state.overlayMenuActive }));
        }

        if (this.isDesktop()) {
            this.layoutState.update((state) => ({ ...state, staticMenuDesktopInactive: !state.staticMenuDesktopInactive }));
        } else {
            this.layoutState.update((state) => ({ ...state, mobileMenuActive: !state.mobileMenuActive }));
        }
    }

    closeMenu(): void {
        this.layoutState.update((state) => ({ ...state, overlayMenuActive: false, mobileMenuActive: false }));
    }

    isDesktop(): boolean {
        return window.innerWidth > 991;
    }

    private restoreTheme(): boolean {
        try {
            const saved = localStorage.getItem(StorageKeys.theme);
            if (saved === 'dark' || saved === 'light') return saved === 'dark';
        } catch {
            // localStorage indisponível (ex.: modo privado): usa a preferência do sistema.
        }
        return typeof window.matchMedia === 'function' && window.matchMedia('(prefers-color-scheme: dark)').matches;
    }

    private persistTheme(dark: boolean): void {
        try {
            localStorage.setItem(StorageKeys.theme, dark ? 'dark' : 'light');
        } catch {
            // Sem persistência: o tema volta à preferência do sistema na próxima visita.
        }
    }

    private applyDarkMode(dark: boolean): void {
        document.documentElement.classList.toggle('app-dark', dark);
    }

    private transition(change: () => void): void {
        if ('startViewTransition' in document) {
            document.startViewTransition(change);
        } else {
            change();
        }
    }
}
