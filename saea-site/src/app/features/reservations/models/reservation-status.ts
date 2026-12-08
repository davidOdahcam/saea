import { ReservationStatus } from './reservation.model';

type TagSeverity = 'success' | 'secondary' | 'info' | 'warn' | 'danger' | 'contrast';

/** O ícone evita que a situação dependa só da cor. */
export const RESERVATION_STATUS: Record<ReservationStatus, { label: string; severity: TagSeverity; icon: string }> = {
    Pending: { label: 'Pendente', severity: 'warn', icon: 'pi pi-hourglass' },
    Approved: { label: 'Aprovada', severity: 'success', icon: 'pi pi-check-circle' },
    Rejected: { label: 'Rejeitada', severity: 'danger', icon: 'pi pi-times-circle' },
    Cancelled: { label: 'Cancelada', severity: 'secondary', icon: 'pi pi-ban' },
    Revoked: { label: 'Revogada', severity: 'danger', icon: 'pi pi-undo' },
    Expired: { label: 'Expirada', severity: 'secondary', icon: 'pi pi-clock' },
    InProgress: { label: 'Em andamento', severity: 'info', icon: 'pi pi-play-circle' },
    Completed: { label: 'Concluída', severity: 'secondary', icon: 'pi pi-check' },
    NoShow: { label: 'Não compareceu', severity: 'danger', icon: 'pi pi-user-minus' }
};

export const RESERVATION_STATUSES: ReservationStatus[] = ['Pending', 'Approved', 'InProgress', 'Completed', 'NoShow', 'Rejected', 'Cancelled', 'Revoked', 'Expired'];
