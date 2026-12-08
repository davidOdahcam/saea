import { Component, input } from '@angular/core';
import { ProgressSpinner } from 'primeng/progressspinner';

@Component({
    selector: 'app-loader',
    imports: [ProgressSpinner],
    template: `
        <div class="loader" [class.loader--inline]="inline()" role="status" aria-live="polite">
            <p-progress-spinner strokeWidth="4" [style]="{ width: size(), height: size() }" [ariaLabel]="label() || 'Carregando'" />
            @if (label()) {
                <span class="loader__label">{{ label() }}</span>
            }
        </div>
    `,
    styles: `
        .loader {
            display: flex;
            flex-direction: column;
            align-items: center;
            justify-content: center;
            gap: 0.6rem;
            padding: 1.5rem 0.75rem;
        }
        .loader--inline {
            flex-direction: row;
            padding: 0.5rem;
        }
        .loader__label {
            font-size: 0.85rem;
            color: var(--text-color-secondary);
        }
    `
})
export class Loader {
    readonly label = input('');
    readonly size = input('2.5rem');
    readonly inline = input(false);
}
