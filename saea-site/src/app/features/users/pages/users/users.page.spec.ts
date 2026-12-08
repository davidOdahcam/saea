import { DATE_PIPE_DEFAULT_OPTIONS, registerLocaleData } from '@angular/common';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID, WritableSignal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { ConfirmationService, MessageService } from 'primeng/api';
import { signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { AuthService } from '@/app/core/auth/auth.service';
import { UserRole } from '@/app/core/auth/models/auth.model';
import { Building } from '@/app/features/buildings/models/building.model';
import { BuildingService } from '@/app/features/buildings/services/building.service';
import { UserDialog } from '@/app/features/users/components/user-dialog/user-dialog';
import { UserListQuery } from '@/app/features/users/models/user.model';
import { UserService } from '@/app/features/users/services/user.service';
import { LIBRARY } from '@/app/features/reservations/testing/reservation-fixtures';
import { managedUser } from '@/app/features/users/testing/user-fixtures';
import { BUSINESS_TIMEZONE_OFFSET } from '@/app/shared/utils/business-time';
import { USER_SEARCH_DEBOUNCE_MS, UsersPage } from './users.page';

registerLocaleData(localePt, 'pt-BR');

const ANNEX: Building = { ...LIBRARY, id: 'p2', code: 'ANX', name: 'Anexo da Biblioteca' };

const USERS = [
    managedUser(),
    managedUser({ id: 'u2', fullName: 'Carla Dias', email: 'carla@saea.ufrrj.br', role: 'Manager', buildingId: LIBRARY.id }),
    managedUser({ id: 'u3', fullName: 'Davi Rocha', email: 'davi@saea.ufrrj.br', role: 'Admin', isActive: false })
];

export async function renderUsers(service: Record<string, unknown> = {}, buildings: Building[] = [LIBRARY, ANNEX]) {
    const userService = {
        list: vi.fn((query: UserListQuery) => of({ items: USERS, total: 45, page: query.page, pageSize: query.pageSize })),
        ...service
    };
    TestBed.configureTestingModule({
        imports: [UsersPage],
        providers: [
            MessageService,
            { provide: UserService, useValue: userService },
            { provide: BuildingService, useValue: { list: () => of(buildings) } },
            { provide: AuthService, useValue: { user: signal({ id: 'u3', fullName: 'Davi Rocha', email: 'davi@saea.ufrrj.br', role: 'Admin' }) } },
            { provide: USER_SEARCH_DEBOUNCE_MS, useValue: 0 },
            { provide: LOCALE_ID, useValue: 'pt-BR' },
            { provide: DATE_PIPE_DEFAULT_OPTIONS, useValue: { timezone: BUSINESS_TIMEZONE_OFFSET } }
        ]
    });
    const fixture = TestBed.createComponent(UsersPage);
    const settle = async () => {
        await fixture.whenStable();
        await new Promise((resolve) => setTimeout(resolve));
        await fixture.whenStable();
    };
    await settle();
    const element = fixture.nativeElement as HTMLElement;
    const page = fixture.componentInstance as unknown as { search: { set(v: string): void }; role: { set(v: string | null): void }; active: { set(v: boolean | null): void }; page: { set(v: number): void } };
    const rows = () => [...element.querySelectorAll('tbody tr')].map((row) => row.textContent!.replace(/\s+/g, ' ').trim());
    return { fixture, element, page, userService, rows, settle };
}

describe('UsersPage', () => {
    it('lista os usuários com papel, situação e data de cadastro', async () => {
        const { userService, rows } = await renderUsers();

        expect(userService.list).toHaveBeenCalledWith({ q: '', role: null, active: null, page: 1, pageSize: 20, version: 0 });
        expect(rows()[0]).toContain('Ana Souza');
        expect(rows()[0]).toContain('ana@saea.ufrrj.br');
        expect(rows()[0]).toContain('Membro');
        expect(rows()[0]).toContain('Ativo');
        expect(rows()[0]).toContain('01/10/2026');
        expect(rows()[1]).toContain('Gestor');
        expect(rows()[1]).toContain('Biblioteca Central');
        expect(rows()[2]).toContain('Administrador');
        expect(rows()[2]).toContain('Inativo');
    });

    it('busca pelo texto digitado e volta à primeira página', async () => {
        const { page, userService, settle } = await renderUsers();
        page.page.set(2);
        await settle();

        page.search.set('  carla ');
        await settle();

        expect(userService.list).toHaveBeenLastCalledWith(expect.objectContaining({ q: 'carla', page: 1 }));
    });

    it('filtra por papel e por situação', async () => {
        const { page, userService, settle } = await renderUsers();

        page.role.set('Manager');
        page.active.set(false);
        await settle();

        expect(userService.list).toHaveBeenLastCalledWith(expect.objectContaining({ role: 'Manager', active: false, page: 1 }));
    });

    it('mostra o total para a paginação', async () => {
        const { element } = await renderUsers();

        expect(element.textContent).toContain('1–20 de 45');
    });
});

describe('UsersPage: ações', () => {
    const button = (label: string) => [...document.body.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.getAttribute('aria-label') === label || b.textContent?.trim() === label)!;
    const dialogButton = (label: string) => [...document.body.querySelectorAll<HTMLButtonElement>('.p-dialog button')].find((b) => b.textContent?.trim() === label)!;
    const fill = (selector: string, value: string) => {
        const input = document.body.querySelector<HTMLInputElement>(selector)!;
        input.value = value;
        input.dispatchEvent(new Event('input'));
    };
    /** Papel e edifício escolhidos no diálogo (as listas do PrimeNG abrem fora do componente). */
    const dialogOf = (fixture: ComponentFixture<unknown>) => fixture.debugElement.query(By.directive(UserDialog)).componentInstance as { role: WritableSignal<UserRole>; buildingId: WritableSignal<string | null> };

    it('cadastra um usuário, validando os campos antes de enviar', async () => {
        const create = vi.fn(() => of(managedUser({ id: 'u9', fullName: 'Elisa Prado', email: 'elisa@saea.ufrrj.br', role: 'Manager' })));
        const { fixture, userService } = await renderUsers({ create });
        const add = vi.spyOn(TestBed.inject(MessageService), 'add');

        button('Novo usuário').click();
        await fixture.whenStable();
        dialogButton('Cadastrar').click();
        await fixture.whenStable();
        expect(document.querySelector('.p-dialog')!.textContent).toContain('Informe o nome completo');
        expect(create).not.toHaveBeenCalled();

        fill('#user-name', 'Elisa Prado');
        fill('#user-email', 'elisa@saea.ufrrj.br');
        fill('#user-password', 'Senha@123');
        await fixture.whenStable();
        dialogButton('Cadastrar').click();
        await fixture.whenStable();

        expect(create).toHaveBeenCalledWith({ fullName: 'Elisa Prado', email: 'elisa@saea.ufrrj.br', password: 'Senha@123', role: 'Member', buildingId: null });
        expect(add).toHaveBeenCalledWith(expect.objectContaining({ summary: 'Usuário cadastrado' }));
        expect(userService.list).toHaveBeenCalledTimes(2);
    });

    it('cadastra um gestor só depois de escolher o edifício em que ele vai atuar', async () => {
        const create = vi.fn(() => of(managedUser({ id: 'u9', fullName: 'Elisa Prado', role: 'Manager', buildingId: ANNEX.id })));
        const { fixture } = await renderUsers({ create });

        button('Novo usuário').click();
        await fixture.whenStable();
        fill('#user-name', 'Elisa Prado');
        fill('#user-email', 'elisa@saea.ufrrj.br');
        fill('#user-password', 'Senha@123');
        dialogOf(fixture).role.set('Manager');
        await fixture.whenStable();
        expect(document.querySelector('.p-dialog')!.textContent).toContain('Edifício');

        dialogButton('Cadastrar').click();
        await fixture.whenStable();
        expect(document.querySelector('.p-dialog')!.textContent).toContain('Escolha o edifício em que o gestor vai atuar.');
        expect(create).not.toHaveBeenCalled();

        dialogOf(fixture).buildingId.set(ANNEX.id);
        await fixture.whenStable();
        dialogButton('Cadastrar').click();
        await fixture.whenStable();

        expect(create).toHaveBeenCalledWith({ fullName: 'Elisa Prado', email: 'elisa@saea.ufrrj.br', password: 'Senha@123', role: 'Manager', buildingId: ANNEX.id });
    });

    it('com um único edifício, o gestor novo já vem com ele escolhido', async () => {
        const create = vi.fn(() => of(managedUser({ id: 'u9', role: 'Manager', buildingId: LIBRARY.id })));
        const { fixture } = await renderUsers({ create }, [LIBRARY]);

        button('Novo usuário').click();
        await fixture.whenStable();
        fill('#user-name', 'Elisa Prado');
        fill('#user-email', 'elisa@saea.ufrrj.br');
        fill('#user-password', 'Senha@123');
        dialogOf(fixture).role.set('Manager');
        await fixture.whenStable();
        dialogButton('Cadastrar').click();
        await fixture.whenStable();

        expect(create).toHaveBeenCalledWith(expect.objectContaining({ role: 'Manager', buildingId: LIBRARY.id }));
    });

    it('ao editar um gestor, traz o edifício dele e o tira se ele deixar de ser gestor', async () => {
        const update = vi.fn(() => of(managedUser({ id: 'u2', fullName: 'Carla Dias', role: 'Member' })));
        const { fixture } = await renderUsers({ update });

        button('Editar Carla Dias').click();
        await fixture.whenStable();
        expect(dialogOf(fixture).buildingId()).toBe(LIBRARY.id);

        dialogOf(fixture).role.set('Member');
        await fixture.whenStable();
        expect(document.querySelector('#user-building')).toBeNull();
        dialogButton('Salvar').click();
        await fixture.whenStable();

        expect(update).toHaveBeenCalledWith('u2', { fullName: 'Carla Dias', role: 'Member', buildingId: null });
    });

    it('mostra no diálogo o motivo de uma recusa da API', async () => {
        const conflict = new HttpErrorResponse({ status: 409, error: { detail: 'Já existe uma conta com este e-mail.' } });
        const { fixture } = await renderUsers({ create: vi.fn(() => throwError(() => conflict)) });

        button('Novo usuário').click();
        await fixture.whenStable();
        fill('#user-name', 'Ana Souza');
        fill('#user-email', 'ana@saea.ufrrj.br');
        fill('#user-password', 'Senha@123');
        await fixture.whenStable();
        dialogButton('Cadastrar').click();
        await fixture.whenStable();

        expect(document.querySelector('.p-dialog')!.textContent).toContain('Já existe uma conta com este e-mail.');
    });

    it('na própria conta, não deixa mudar o papel nem inativar', async () => {
        const { fixture, element } = await renderUsers();

        expect(element.querySelector('button[aria-label="Inativar Davi Rocha"]')).toBeNull();
        button('Editar Davi Rocha').click();
        await fixture.whenStable();

        expect(document.querySelector('.p-dialog')!.textContent).toContain('Você não pode mudar o seu próprio papel.');
    });

    it('inativa outra pessoa depois de confirmar', async () => {
        const deactivate = vi.fn(() => of(managedUser({ isActive: false })));
        const { fixture, userService } = await renderUsers({ deactivate });
        const confirm = vi.spyOn(fixture.debugElement.injector.get(ConfirmationService), 'confirm');

        button('Inativar Ana Souza').click();
        confirm.mock.calls[0][0].accept!();
        await fixture.whenStable();

        expect(deactivate).toHaveBeenCalledWith('u1');
        expect(userService.list).toHaveBeenCalledTimes(2);
    });

    it('redefine a senha só quando as duas digitações conferem', async () => {
        const resetPassword = vi.fn(() => of(undefined));
        const { fixture } = await renderUsers({ resetPassword });

        button('Redefinir a senha de Ana Souza').click();
        await fixture.whenStable();
        fill('#new-password', 'NovaSenha@2026');
        fill('#confirm-password', 'Outra@2026');
        await fixture.whenStable();
        dialogButton('Redefinir').click();
        await fixture.whenStable();
        expect(document.querySelector('#password-dialog-error')?.textContent).toBe('As senhas não conferem.');
        const confirmation = document.querySelector('#confirm-password')!;
        expect(confirmation.getAttribute('aria-invalid')).toBe('true');
        expect(confirmation.getAttribute('aria-describedby')).toBe('password-dialog-error');
        expect(document.querySelector('#new-password')?.hasAttribute('aria-invalid')).toBe(false);
        expect(document.activeElement).toBe(confirmation);

        fill('#confirm-password', 'NovaSenha@2026');
        await fixture.whenStable();
        dialogButton('Redefinir').click();
        await fixture.whenStable();

        expect(resetPassword).toHaveBeenCalledWith('u1', 'NovaSenha@2026');
    });
});
