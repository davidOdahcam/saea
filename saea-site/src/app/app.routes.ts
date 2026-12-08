import { Routes } from '@angular/router';
import { authGuard, homeRedirectGuard, roleGuard } from '@/app/core/auth/guards/auth.guards';
import { AppLayout } from '@/app/shared/components/app-layout/app.layout';
import { NotFoundPage } from '@/app/shared/pages/not-found/not-found.page';

export const routes: Routes = [
    { path: '', pathMatch: 'full', canMatch: [homeRedirectGuard], children: [] },
    { path: 'auth', loadChildren: () => import('@/app/features/auth/auth.routes') },
    {
        path: 'member',
        component: AppLayout,
        canMatch: [authGuard, roleGuard(['Member'])],
        loadChildren: () => import('@/app/routes/member.routes')
    },
    /** Endereços antigos da área do membro, que seguem nos QR Codes já impressos e nos e-mails já enviados. */
    { path: 'student', redirectTo: 'member' },
    {
        path: 'manager',
        component: AppLayout,
        canMatch: [authGuard, roleGuard(['Manager', 'Admin'])],
        loadChildren: () => import('@/app/routes/manager.routes')
    },
    {
        path: 'accessibility',
        title: 'Acessibilidade · SAEA',
        loadComponent: () => import('@/app/features/accessibility/pages/accessibility/accessibility.page').then((m) => m.AccessibilityPage)
    },
    { path: '**', component: NotFoundPage, title: 'Página não encontrada · SAEA' }
];
