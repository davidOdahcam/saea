export type UserRole = 'Member' | 'Manager' | 'Admin';

export const ROLE_LABELS: Record<UserRole, string> = {
    Member: 'Membro',
    Manager: 'Gestor',
    Admin: 'Administrador'
};

export interface AuthenticatedUser {
    id: string;
    fullName: string;
    email: string;
    role: UserRole;
}

export interface LoginRequest {
    email: string;
    password: string;
}

export interface RegisterRequest {
    fullName: string;
    email: string;
    password: string;
}

export interface ForgotPasswordRequest {
    email: string;
}

export interface NewPasswordRequest {
    token: string;
    password: string;
}

export interface Session {
    token: string;
    expiresAtUtc: string;
    user: AuthenticatedUser;
}
