import { Component, computed, input } from '@angular/core';
import { UserRole } from '@/app/core/auth/models/auth.model';
import { AppMenuitem } from './app.menuitem';
import { menuFor } from './app.menu.model';

@Component({
    selector: 'app-menu',
    imports: [AppMenuitem],
    template: `
        <ul class="layout-menu">
            @for (item of model(); track item.label) {
                <li app-menuitem [item]="item" [root]="true"></li>
            }
        </ul>
    `
})
export class AppMenu {
    readonly role = input<UserRole | null>(null);

    protected readonly model = computed(() => menuFor(this.role()));
}
