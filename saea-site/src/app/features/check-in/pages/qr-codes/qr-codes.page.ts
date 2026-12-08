import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Button } from 'primeng/button';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { Select } from 'primeng/select';
import QRCode from 'qrcode';
import { catchError, from, of, startWith, switchMap } from 'rxjs';
import { Building, CheckInCode, Floor } from '@/app/features/buildings/models/building.model';
import { BuildingService } from '@/app/features/buildings/services/building.service';
import { EmptyState } from '@/app/shared/components/empty-state/empty-state';
import { resourceCode, resourceName } from '@/app/shared/components/floor-map/map-resource';
import { Loader } from '@/app/shared/components/loader/loader';
import { Breadcrumb, PageHero } from '@/app/shared/components/page-hero/page-hero';
import { foldText } from '@/app/shared/utils/text';

type TypeFilter = 'all' | CheckInCode['type'];

interface QrCard {
    id: string;
    type: CheckInCode['type'];
    title: string;
    code: string;
    roomName: string;
    image: string;
    search: string;
}

@Component({
    selector: 'app-qr-codes-page',
    imports: [FormsModule, Button, IconField, InputIcon, InputText, Select, EmptyState, Loader, PageHero],
    templateUrl: './qr-codes.page.html',
    styleUrl: './qr-codes.page.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class QrCodesPage {
    private readonly buildingService = inject(BuildingService);
    private readonly document = inject(DOCUMENT);

    protected readonly breadcrumb: Breadcrumb[] = [{ label: 'Operação' }, { label: 'QR Codes de check-in' }];
    protected readonly typeOptions: { label: string; value: TypeFilter }[] = [
        { label: 'Salas e mesas', value: 'all' },
        { label: 'Salas', value: 'Room' },
        { label: 'Mesas', value: 'Desk' }
    ];

    protected readonly buildings = toSignal(this.buildingService.listManaged().pipe(catchError(() => of<Building[]>([]))), { initialValue: null });
    protected readonly buildingId = linkedSignal<Building[] | null, string | null>({
        source: this.buildings,
        computation: (buildings, previous) => keepOrFirst(buildings ?? [], previous?.value)
    });
    protected readonly building = computed(() => this.buildings()?.find((b) => b.id === this.buildingId()) ?? null);

    protected readonly floors = toSignal(
        toObservable(this.buildingId).pipe(
            switchMap((id) =>
                id
                    ? this.buildingService.listFloors(id).pipe(
                          startWith<Floor[]>([]),
                          catchError(() => of<Floor[]>([]))
                      )
                    : of<Floor[]>([])
            )
        ),
        { initialValue: [] }
    );
    protected readonly floorId = linkedSignal<Floor[], string | null>({
        source: this.floors,
        computation: (floors, previous) => keepOrFirst(floors, previous?.value)
    });
    protected readonly floor = computed(() => this.floors().find((f) => f.id === this.floorId()) ?? null);
    protected readonly heading = computed(() => [this.building()?.name, this.floor()?.name].filter(Boolean).join(' · ') || 'QR Codes');

    private readonly target = computed(
        () => {
            const buildingId = this.buildingId();
            const floor = this.floor();
            return buildingId && floor ? { buildingId, floorId: floor.id } : null;
        },
        { equal: (a, b) => a?.buildingId === b?.buildingId && a?.floorId === b?.floorId }
    );

    protected readonly cards = toSignal(
        toObservable(this.target).pipe(
            switchMap((target) =>
                target
                    ? this.buildingService.checkInCodes(target.buildingId, target.floorId).pipe(
                          switchMap((codes) => from(Promise.all(codes.map((code) => this.toCard(code))))),
                          catchError(() => of<QrCard[]>([])),
                          startWith<QrCard[] | null>(null)
                      )
                    : of<QrCard[] | null>(null)
            )
        ),
        { initialValue: null }
    );

    protected readonly query = signal('');
    protected readonly type = signal<TypeFilter>('all');

    protected readonly filtered = computed(() => {
        const query = foldText(this.query().trim());
        const type = this.type();
        return (this.cards() ?? []).filter((card) => (type === 'all' || card.type === type) && card.search.includes(query));
    });

    protected print(): void {
        this.document.defaultView?.print();
    }

    private async toCard(code: CheckInCode): Promise<QrCard> {
        const resource = { id: code.id, externalId: code.externalId, name: code.name, type: code.type, available: true };
        const title = resourceName(resource);
        const shortCode = resourceCode(resource);
        const url = new URL(`member/checkin/${code.code}`, this.document.baseURI).href;
        const svg = await QRCode.toString(url, { type: 'svg', margin: 1, errorCorrectionLevel: 'M' });
        return {
            id: code.id,
            type: code.type,
            title,
            code: shortCode,
            roomName: code.roomName,
            image: `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`,
            search: foldText([title, shortCode, code.roomName].join(' '))
        };
    }
}

function keepOrFirst(options: readonly { id: string }[], previous: string | null | undefined): string | null {
    return previous && options.some((option) => option.id === previous) ? previous : (options[0]?.id ?? null);
}
