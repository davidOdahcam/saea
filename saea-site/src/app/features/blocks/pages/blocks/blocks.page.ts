import { DatePipe, formatDate } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, LOCALE_ID, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { Button, ButtonDirective, ButtonIcon, ButtonLabel } from 'primeng/button';
import { Checkbox } from 'primeng/checkbox';
import { Dialog } from 'primeng/dialog';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { finalize } from 'rxjs';
import { ConfirmDialogRole } from '@/app/core/a11y/confirm-dialog-role';
import { AffectedReservations } from '@/app/features/blocks/components/affected-reservations/affected-reservations';
import { Block } from '@/app/features/blocks/models/block.model';
import { BlockService } from '@/app/features/blocks/services/block.service';
import { ManagedReservation } from '@/app/features/moderation/models/moderation.model';
import { apiErrorMessage } from '@/app/core/http/api-error';
import { BLOCK_STATUS, BLOCK_TARGET_LABELS, blockStatus, BlockStatus, blockTargetName, blockTargetPlace } from '@/app/features/blocks/utils/block-display';
import { EmptyState } from '@/app/shared/components/empty-state/empty-state';
import { Loader } from '@/app/shared/components/loader/loader';
import { Breadcrumb, PageHero } from '@/app/shared/components/page-hero/page-hero';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';
import { foldText } from '@/app/shared/utils/text';

export interface BlockItem {
    block: Block;
    name: string;
    place: string;
    typeLabel: string;
    status: BlockStatus;
    statusView: (typeof BLOCK_STATUS)[BlockStatus];
    endedBeforeStart: boolean;
    search: string;
}

@Component({
    selector: 'app-blocks-page',
    imports: [
        DatePipe,
        FormsModule,
        RouterLink,
        Button,
        ButtonDirective,
        ButtonIcon,
        ButtonLabel,
        Checkbox,
        ConfirmDialog,
        ConfirmDialogRole,
        Dialog,
        IconField,
        InputIcon,
        InputText,
        TableModule,
        Tag,
        AffectedReservations,
        EmptyState,
        Loader,
        PageHero
    ],
    providers: [ConfirmationService],
    templateUrl: './blocks.page.html',
    styleUrl: './blocks.page.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class BlocksPage {
    private readonly blockService = inject(BlockService);
    private readonly confirmation = inject(ConfirmationService);
    private readonly messages = inject(MessageService);
    private readonly locale = inject(LOCALE_ID);
    private readonly destroyRef = inject(DestroyRef);

    protected readonly breadcrumb: Breadcrumb[] = [{ label: 'Operação' }, { label: 'Bloqueios' }];

    protected readonly blocks = signal<Block[] | null>(null);
    protected readonly query = signal('');
    protected readonly includeExpired = signal(false);
    protected readonly endingId = signal<string | null>(null);

    protected readonly affectedOf = signal<BlockItem | null>(null);
    protected readonly affected = signal<ManagedReservation[] | null>(null);
    protected readonly resolving = signal(false);

    private readonly items = computed<BlockItem[]>(() => {
        const now = new Date();
        return (this.blocks() ?? []).map((block) => {
            const name = blockTargetName(block);
            const place = blockTargetPlace(block);
            const status = blockStatus(block, now);
            return {
                block,
                name,
                place,
                typeLabel: BLOCK_TARGET_LABELS[block.targetType],
                status,
                statusView: BLOCK_STATUS[status],
                endedBeforeStart: !!block.endedAt && new Date(block.end).getTime() <= new Date(block.start).getTime(),
                search: foldText([name, place, block.buildingName, block.buildingCode, block.reason, block.createdByName].join(' '))
            };
        });
    });

    protected readonly filtered = computed(() => {
        const query = foldText(this.query().trim());
        return this.items().filter((item) => item.search.includes(query));
    });

    constructor() {
        this.load();
    }

    protected onIncludeExpiredChange(value: boolean): void {
        this.includeExpired.set(value);
        this.load();
    }

    protected askEnd(item: BlockItem): void {
        const scheduled = item.status === 'Scheduled';
        const until = formatDate(item.block.end, "dd/MM/yyyy 'às' HH:mm", this.locale, BUSINESS_TIMEZONE_OFFSET);
        this.confirmation.confirm({
            header: 'Encerrar bloqueio',
            message: scheduled ? `O bloqueio de ${item.name} ainda não começou e deixará de valer. Continuar?` : `Encerrar agora o bloqueio de ${item.name}, previsto até ${until}? O recurso volta a aceitar reservas.`,
            icon: 'pi pi-exclamation-triangle',
            acceptLabel: 'Encerrar bloqueio',
            rejectLabel: 'Manter',
            acceptButtonProps: { severity: 'danger' },
            rejectButtonProps: { severity: 'secondary', text: true },
            accept: () => this.end(item)
        });
    }

    private end(item: BlockItem): void {
        this.endingId.set(item.block.id);
        this.blockService
            .end(item.block.id)
            .pipe(
                finalize(() => this.endingId.set(null)),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe({
                next: (ended) => {
                    this.blocks.update((list) => list?.map((b) => (b.id === ended.id ? ended : b)) ?? null);
                    this.messages.add({ severity: 'success', summary: 'Bloqueio encerrado', detail: `${item.name} volta a aceitar reservas.`, life: 5000 });
                },
                error: () => this.load()
            });
    }

    protected showAffected(item: BlockItem): void {
        this.affectedOf.set(item);
        this.affected.set(null);
        this.blockService
            .affected(item.block.id)
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
                next: (reservations) => this.affected.set(reservations),
                error: () => this.affectedOf.set(null)
            });
    }

    protected resolveAffected(): void {
        const item = this.affectedOf();
        if (!item) return;
        this.resolving.set(true);
        this.blockService
            .resolveAffected(item.block.id)
            .pipe(
                finalize(() => this.resolving.set(false)),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe({
                next: ({ revoked, rejected }) => {
                    this.affected.set([]);
                    this.messages.add({ severity: 'success', summary: 'Reservas tratadas', detail: `${revoked} revogada(s) e ${rejected} rejeitada(s), com o motivo do bloqueio.`, life: 5000 });
                },
                error: (error: unknown) => this.messages.add({ severity: 'error', summary: 'Não foi possível tratar as reservas', detail: apiErrorMessage(error), life: 6000 })
            });
    }

    protected load(): void {
        this.blocks.set(null);
        this.blockService
            .list(this.includeExpired())
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
                next: (blocks) => this.blocks.set(blocks),
                error: () => this.blocks.set([])
            });
    }
}
