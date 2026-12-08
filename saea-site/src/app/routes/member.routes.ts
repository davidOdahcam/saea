import { Routes } from '@angular/router';

export default [
    { path: '', pathMatch: 'full', redirectTo: 'reserve' },
    {
        path: 'reserve',
        title: 'Nova reserva · SAEA',
        loadComponent: () => import('@/app/features/reservations/pages/reserve/reserve.page').then((m) => m.ReservePage)
    },
    {
        path: 'reservations',
        title: 'Minhas reservas · SAEA',
        loadComponent: () => import('@/app/features/reservations/pages/my-reservations/my-reservations.page').then((m) => m.MyReservationsPage)
    },
    {
        path: 'checkin/:code',
        title: 'Check-in · SAEA',
        loadComponent: () => import('@/app/features/check-in/pages/check-in/check-in.page').then((m) => m.CheckInPage)
    }
] satisfies Routes;
