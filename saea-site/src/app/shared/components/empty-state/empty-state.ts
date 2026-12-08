import { Component, input } from '@angular/core';

@Component({
    selector: 'app-empty-state',
    template: `
        <div class="empty-state" [class.empty-state--compact]="compact()">
            @if (icon()) {
                <i class="empty-state__icon" [class]="icon()" aria-hidden="true"></i>
            }
            <p class="empty-state__title">{{ title() }}</p>
            @if (description()) {
                <p class="empty-state__description">{{ description() }}</p>
            }
            <div class="empty-state__actions">
                <ng-content />
            </div>
        </div>
    `,
    styles: `
        .empty-state {
            display: flex;
            flex-direction: column;
            align-items: center;
            justify-content: center;
            gap: 0.4rem;
            padding: 2.5rem 1rem;
            text-align: center;
            color: var(--text-color-secondary);
        }
        .empty-state--compact {
            padding: 1.25rem 0.75rem;
        }
        .empty-state__icon {
            font-size: 1.85rem;
            margin-bottom: 0.4rem;
            opacity: 0.7;
        }
        .empty-state__title {
            margin: 0;
            font-weight: 600;
            font-size: 1rem;
            color: var(--text-color);
        }
        .empty-state__description {
            margin: 0;
            font-size: 0.85rem;
            max-width: 32rem;
        }
        .empty-state__actions {
            display: flex;
            gap: 0.5rem;
            flex-wrap: wrap;
            justify-content: center;
            margin-top: 0.5rem;
        }
        .empty-state__actions:empty {
            display: none;
        }
    `
})
export class EmptyState {
    readonly title = input.required<string>();
    readonly description = input('');
    readonly icon = input('pi pi-inbox');
    readonly compact = input(false);
}
