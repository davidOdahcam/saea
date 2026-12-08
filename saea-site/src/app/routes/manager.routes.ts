import { Routes } from '@angular/router';
import { roleGuard } from '@/app/core/auth/guards/auth.guards';

export default [
    { path: '', pathMatch: 'full', redirectTo: 'approvals' },
    {
        path: 'approvals',
        title: 'Pedidos pendentes · SAEA',
        loadComponent: () => import('@/app/features/moderation/pages/approvals/approvals.page').then((m) => m.ApprovalsPage)
    },
    {
        path: 'reservations',
        title: 'Reservas aprovadas · SAEA',
        loadComponent: () => import('@/app/features/moderation/pages/approved-reservations/approved-reservations.page').then((m) => m.ApprovedReservationsPage)
    },
    {
        path: 'blocks',
        title: 'Bloqueios · SAEA',
        loadComponent: () => import('@/app/features/blocks/pages/blocks/blocks.page').then((m) => m.BlocksPage)
    },
    {
        path: 'blocks/new',
        title: 'Novo bloqueio · SAEA',
        loadComponent: () => import('@/app/features/blocks/pages/new-block/new-block.page').then((m) => m.NewBlockPage)
    },
    {
        path: 'qr-codes',
        title: 'QR Codes de check-in · SAEA',
        loadComponent: () => import('@/app/features/check-in/pages/qr-codes/qr-codes.page').then((m) => m.QrCodesPage)
    },
    {
        path: 'users',
        canMatch: [roleGuard(['Admin'])],
        title: 'Usuários · SAEA',
        loadComponent: () => import('@/app/features/users/pages/users/users.page').then((m) => m.UsersPage)
    }
] satisfies Routes;
