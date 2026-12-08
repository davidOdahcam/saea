import { Routes } from '@angular/router';
import { guestGuard } from '@/app/core/auth/guards/auth.guards';

export default [
    { path: '', pathMatch: 'full', redirectTo: 'login' },
    {
        path: 'login',
        canMatch: [guestGuard],
        title: 'Entrar · SAEA',
        loadComponent: () => import('./pages/login/login.page').then((m) => m.LoginPage)
    },
    {
        path: 'register',
        canMatch: [guestGuard],
        title: 'Criar conta · SAEA',
        loadComponent: () => import('./pages/register/register.page').then((m) => m.RegisterPage)
    },
    {
        path: 'forgot-password',
        canMatch: [guestGuard],
        title: 'Recuperar senha · SAEA',
        loadComponent: () => import('./pages/forgot-password/forgot-password.page').then((m) => m.ForgotPasswordPage)
    },
    {
        path: 'reset-password',
        title: 'Criar nova senha · SAEA',
        loadComponent: () => import('./pages/reset-password/reset-password.page').then((m) => m.ResetPasswordPage)
    },
    {
        path: 'access',
        title: 'Acesso negado · SAEA',
        loadComponent: () => import('./pages/access-denied/access-denied.page').then((m) => m.AccessDeniedPage)
    }
] satisfies Routes;
