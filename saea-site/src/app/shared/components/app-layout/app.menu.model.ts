import { MenuItem } from 'primeng/api';
import { UserRole } from '@/app/core/auth/models/auth.model';

const memberMenu: MenuItem[] = [
    {
        label: 'Reservas',
        items: [
            { label: 'Nova reserva', icon: 'pi pi-fw pi-calendar-plus', routerLink: ['/member/reserve'] },
            { label: 'Minhas reservas', icon: 'pi pi-fw pi-list', routerLink: ['/member/reservations'] }
        ]
    }
];

const managerMenu: MenuItem[] = [
    {
        label: 'Operação',
        items: [
            { label: 'Pedidos pendentes', icon: 'pi pi-fw pi-inbox', routerLink: ['/manager/approvals'] },
            { label: 'Reservas aprovadas', icon: 'pi pi-fw pi-calendar', routerLink: ['/manager/reservations'] },
            { label: 'Bloqueios', icon: 'pi pi-fw pi-ban', routerLink: ['/manager/blocks'] },
            { label: 'QR Codes de check-in', icon: 'pi pi-fw pi-qrcode', routerLink: ['/manager/qr-codes'] }
        ]
    }
];

const adminMenu: MenuItem[] = [
    ...managerMenu,
    {
        label: 'Administração',
        items: [{ label: 'Usuários', icon: 'pi pi-fw pi-users', routerLink: ['/manager/users'] }]
    }
];

export function menuFor(role: UserRole | null): MenuItem[] {
    switch (role) {
        case 'Member':
            return memberMenu;
        case 'Manager':
            return managerMenu;
        case 'Admin':
            return adminMenu;
        default:
            return [];
    }
}
