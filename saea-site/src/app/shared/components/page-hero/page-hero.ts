import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

export interface Breadcrumb {
    label: string;
    route?: string;
}

@Component({
    selector: 'app-page-hero',
    imports: [RouterLink],
    template: `
        <section class="page-hero" [class.page-hero--compact]="compact()">
            @if (breadcrumb().length > 0) {
                <nav class="page-hero__trail" aria-label="Navegação estrutural">
                    <i class="pi pi-home page-hero__trail-home" aria-hidden="true"></i>
                    @for (item of breadcrumb(); track item.label; let last = $last) {
                        <i class="pi pi-angle-right page-hero__trail-separator" aria-hidden="true"></i>
                        @if (item.route && !last) {
                            <a [routerLink]="item.route" class="page-hero__trail-link">{{ item.label }}</a>
                        } @else {
                            <span class="page-hero__trail-current" [attr.aria-current]="last ? 'page' : null">{{ item.label }}</span>
                        }
                    }
                </nav>
            }

            <div class="page-hero__body">
                @if (icon()) {
                    <span class="page-hero__icon" aria-hidden="true">
                        <i [class]="'pi ' + icon()"></i>
                    </span>
                }
                <div class="page-hero__text">
                    <h1 class="page-hero__title">{{ title() }}</h1>
                    @if (description()) {
                        <p class="page-hero__description">{{ description() }}</p>
                    }
                </div>
                <div class="page-hero__actions">
                    <ng-content />
                </div>
            </div>
        </section>
    `,
    styles: `
        .page-hero {
            position: relative;
            background: var(--surface-card);
            border: 1px solid var(--surface-border);
            border-radius: 0.875rem;
            padding: 1.35rem 1.5rem 1.2rem;
            margin-bottom: 1.25rem;
            display: flex;
            flex-direction: column;
            gap: 0.7rem;
            overflow: hidden;
        }
        .page-hero::before {
            content: '';
            position: absolute;
            inset: 0 0 auto 0;
            height: 3px;
            background: linear-gradient(90deg, var(--primary-color), color-mix(in srgb, var(--primary-color), transparent 60%));
        }
        .page-hero--compact {
            padding: 0.9rem 1.25rem;
            gap: 0.4rem;
            margin-bottom: 1rem;
        }
        .page-hero--compact .page-hero__title {
            font-size: 1.25rem;
        }
        .page-hero__trail {
            display: flex;
            align-items: center;
            gap: 0.3rem;
            flex-wrap: wrap;
            font-size: 0.78rem;
            color: var(--text-color-secondary);
        }
        .page-hero__trail-home {
            font-size: 0.75rem;
            opacity: 0.7;
        }
        .page-hero__trail-separator {
            font-size: 0.65rem;
            opacity: 0.45;
        }
        .page-hero__trail-link {
            color: var(--primary-color);
            text-decoration: none;
        }
        .page-hero__trail-link:hover {
            text-decoration: underline;
        }
        .page-hero__trail-current {
            font-weight: 500;
            color: var(--text-color);
        }
        .page-hero__body {
            display: flex;
            align-items: center;
            gap: 1rem;
            flex-wrap: wrap;
        }
        .page-hero__icon {
            flex-shrink: 0;
            width: 2.75rem;
            height: 2.75rem;
            border-radius: 0.75rem;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            background: color-mix(in srgb, var(--primary-color), transparent 88%);
            color: var(--primary-color);
            font-size: 1.2rem;
        }
        .page-hero__text {
            display: flex;
            flex-direction: column;
            gap: 0.2rem;
            flex: 1 1 14rem;
            min-width: 0;
        }
        .page-hero__title {
            font-size: 1.55rem;
            font-weight: 700;
            margin: 0;
            line-height: 1.2;
            color: var(--text-color);
        }
        .page-hero__description {
            margin: 0;
            color: var(--text-color-secondary);
            font-size: 0.9rem;
            line-height: 1.4;
        }
        .page-hero__actions {
            display: flex;
            gap: 0.5rem;
            flex-wrap: wrap;
            align-items: center;
            margin-left: auto;
        }
        .page-hero__actions:empty {
            display: none;
        }
        @media (max-width: 575.98px) {
            .page-hero {
                padding: 1.1rem 1.1rem 1rem;
            }
            .page-hero__body {
                align-items: flex-start;
                gap: 0.75rem;
            }
            .page-hero__icon {
                width: 2.25rem;
                height: 2.25rem;
                font-size: 1rem;
            }
            .page-hero__title {
                font-size: 1.3rem;
            }
            .page-hero__actions {
                margin-left: 0;
            }
        }
    `
})
export class PageHero {
    readonly title = input.required<string>();
    readonly description = input<string | null>(null);
    /** Classe do PrimeIcons sem o prefixo "pi" (ex.: "pi-calendar"). */
    readonly icon = input('');
    readonly breadcrumb = input<Breadcrumb[]>([]);
    readonly compact = input(false);
}
