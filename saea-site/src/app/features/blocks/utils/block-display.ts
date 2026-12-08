import { Block, BlockTargetType } from '@/app/features/blocks/models/block.model';
import { resourceCode, resourceName } from '@/app/shared/components/floor-map/map-resource';

export type BlockStatus = 'Active' | 'Scheduled' | 'Ended' | 'Expired';

export const BLOCK_STATUS: Record<BlockStatus, { label: string; severity: 'warn' | 'info' | 'secondary'; icon: string }> = {
    Active: { label: 'Em vigor', severity: 'warn', icon: 'pi pi-ban' },
    Scheduled: { label: 'Agendado', severity: 'info', icon: 'pi pi-calendar-clock' },
    Ended: { label: 'Encerrado', severity: 'secondary', icon: 'pi pi-stop-circle' },
    Expired: { label: 'Expirado', severity: 'secondary', icon: 'pi pi-clock' }
};

export const BLOCK_TARGET_LABELS: Record<BlockTargetType, string> = { Building: 'Edifício', Room: 'Sala', Desk: 'Mesa' };

export function blockStatus(block: Block, now: Date = new Date()): BlockStatus {
    if (block.active) return new Date(block.start).getTime() > now.getTime() ? 'Scheduled' : 'Active';
    return block.endedAt ? 'Ended' : 'Expired';
}

export function blockTargetName(block: Block): string {
    if (block.targetType === 'Building' || !block.targetExternalId) return block.targetName;
    return resourceName({ id: block.targetId, externalId: block.targetExternalId, name: block.targetName, type: block.targetType, available: true });
}

export function blockTargetPlace(block: Block): string {
    if (block.targetType === 'Building' || !block.targetExternalId) return 'Edifício inteiro';
    const code = resourceCode({ id: block.targetId, externalId: block.targetExternalId, name: block.targetName, type: block.targetType, available: true });
    return [code, block.roomName, block.floorName].filter(Boolean).join(' · ');
}
