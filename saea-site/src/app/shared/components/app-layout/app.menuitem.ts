import { Component, inject, input } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { MenuItem } from 'primeng/api';
import { Ripple } from 'primeng/ripple';
import { LayoutService } from '@/app/core/layout/layout.service';

@Component({
    // eslint-disable-next-line @angular-eslint/component-selector -- usado como atributo de <li> para manter a semântica de lista do template Sakai
    selector: '[app-menuitem]',
    imports: [RouterLink, RouterLinkActive, Ripple],
    template: `
        @if (root()) {
            <div class="layout-menuitem-root-text" aria-hidden="true">{{ item().label }}</div>
            <ul [attr.aria-label]="item().label">
                @for (child of item().items ?? []; track child.label) {
                    <li app-menuitem [item]="child"></li>
                }
            </ul>
        } @else {
            <a [routerLink]="item().routerLink" routerLinkActive="active-route" ariaCurrentWhenActive="page" [routerLinkActiveOptions]="{ exact: true }" (click)="layoutService.closeMenu()" pRipple>
                <i [class]="item().icon" class="layout-menuitem-icon" aria-hidden="true"></i>
                <span class="layout-menuitem-text">{{ item().label }}</span>
            </a>
        }
    `,
    host: { '[class.layout-root-menuitem]': 'root()' }
})
export class AppMenuitem {
    protected readonly layoutService = inject(LayoutService);

    readonly item = input.required<MenuItem>();
    readonly root = input(false);
}
