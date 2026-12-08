import { menuFor } from './app.menu.model';

function labels(role: Parameters<typeof menuFor>[0]): string[] {
    return menuFor(role).flatMap((group) => (group.items ?? []).map((item) => item.label ?? ''));
}

describe('menuFor', () => {
    it('mostra ao membro apenas as telas de reserva', () => {
        expect(labels('Member')).toEqual(['Nova reserva', 'Minhas reservas']);
    });

    it('mostra ao gestor as telas de operação, sem a administração', () => {
        expect(labels('Manager')).toEqual(['Pedidos pendentes', 'Reservas aprovadas', 'Bloqueios', 'QR Codes de check-in']);
    });

    it('mostra ao administrador as telas do gestor e a gestão de usuários', () => {
        expect(labels('Admin')).toEqual(['Pedidos pendentes', 'Reservas aprovadas', 'Bloqueios', 'QR Codes de check-in', 'Usuários']);
    });

    it('não mostra itens sem usuário autenticado', () => {
        expect(menuFor(null)).toEqual([]);
    });
});
