import { afterRenderEffect, ChangeDetectionStrategy, Component, computed, ElementRef, input, output, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Checkbox } from 'primeng/checkbox';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { Tag } from 'primeng/tag';
import { EmptyState } from '@/app/shared/components/empty-state/empty-state';
import { foldText } from '@/app/shared/utils/text';
import { capacityLabel, MapResource, MapResourceType, resourceCode, resourceName } from './map-resource';

const TYPE_ORDER: Record<MapResourceType, number> = { Room: 0, Desk: 1 };
const collator = new Intl.Collator('pt-BR', { numeric: true, sensitivity: 'base' });

let nextId = 0;

@Component({
    selector: 'app-resource-list',
    imports: [FormsModule, Checkbox, IconField, InputIcon, InputText, Tag, EmptyState],
    templateUrl: './resource-list.html',
    styleUrl: './resource-list.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class ResourceList {
    readonly resources = input<readonly MapResource[]>([]);
    readonly selectedId = input<string | null>(null);
    readonly emptyTitle = input('Nenhum recurso encontrado.');
    readonly emptyDescription = input('Este andar não tem recursos reserváveis.');

    readonly resourceSelected = output<MapResource>();
    readonly unavailableSelected = output<MapResource>();

    protected readonly filterId = `resource-list-available-${nextId++}`;
    protected readonly query = signal('');
    protected readonly onlyAvailable = signal(false);
    protected readonly availableCount = computed(() => this.resources().filter((resource) => resource.available).length);

    private readonly entries = computed(() =>
        this.resources()
            .map((resource) => {
                const name = resourceName(resource);
                const code = resourceCode(resource);
                return { resource, name, code, showCode: !name.endsWith(code), capacity: capacityLabel(resource), search: foldText(`${name} ${code}`) };
            })
            .sort((a, b) => TYPE_ORDER[a.resource.type] - TYPE_ORDER[b.resource.type] || collator.compare(a.name, b.name) || collator.compare(a.code, b.code))
    );

    protected readonly items = computed(() => {
        const query = foldText(this.query().trim());
        return this.entries().filter((entry) => (!this.onlyAvailable() || entry.resource.available) && entry.search.includes(query));
    });

    private readonly list = viewChild<ElementRef<HTMLElement>>('list');

    constructor() {
        afterRenderEffect(() => {
            const id = this.selectedId();
            const list = this.list()?.nativeElement;
            const item = id ? list?.querySelector<HTMLElement>(`[data-resource-id="${id}"]`) : null;
            if (!list || !item) return;

            if (item.offsetTop < list.scrollTop) list.scrollTop = item.offsetTop;
            else if (item.offsetTop + item.offsetHeight > list.scrollTop + list.clientHeight) list.scrollTop = item.offsetTop + item.offsetHeight - list.clientHeight;
        });
    }

    protected choose(resource: MapResource): void {
        if (resource.available) this.resourceSelected.emit(resource);
        else this.unavailableSelected.emit(resource);
    }
}
