import { UserRole } from '@/app/core/auth/models/auth.model';

export interface ManagedUser {
    id: string;
    fullName: string;
    email: string;
    role: UserRole;
    buildingId: string | null;
    isActive: boolean;
    createdAt: string;
    updatedAt: string | null;
}

export interface UserListQuery {
    q?: string | null;
    role?: UserRole | null;
    active?: boolean | null;
    page: number;
    pageSize: number;
}

export interface PagedResponse<T> {
    items: T[];
    total: number;
    page: number;
    pageSize: number;
}

export interface CreateUserRequest {
    fullName: string;
    email: string;
    password: string;
    role: UserRole;
    buildingId: string | null;
}

export interface UpdateUserRequest {
    fullName: string;
    role: UserRole;
    buildingId: string | null;
}
