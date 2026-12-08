import { ManagedUser } from '@/app/features/users/models/user.model';

export function managedUser(overrides: Partial<ManagedUser> = {}): ManagedUser {
    return {
        id: 'u1',
        fullName: 'Ana Souza',
        email: 'ana@saea.ufrrj.br',
        role: 'Member',
        buildingId: null,
        isActive: true,
        createdAt: '2026-10-01T12:00:00Z',
        updatedAt: null,
        ...overrides
    };
}
