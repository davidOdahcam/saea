import { HttpErrorResponse } from '@angular/common/http';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { MessageService } from 'primeng/api';
import { of, throwError } from 'rxjs';
import { AuthService } from '@/app/core/auth/auth.service';
import { ResetPasswordPage } from './reset-password.page';

@Component({ template: 'login' })
class LoginStub {}

describe('ResetPasswordPage', () => {
    const auth = { resetPassword: vi.fn() };
    let messages: MessageService;

    beforeEach(() => {
        auth.resetPassword.mockReset();
        TestBed.configureTestingModule({
            providers: [
                provideRouter([
                    { path: 'auth/reset-password', component: ResetPasswordPage },
                    { path: 'auth/login', component: LoginStub }
                ]),
                { provide: AuthService, useValue: auth },
                MessageService
            ]
        });
        messages = TestBed.inject(MessageService);
    });

    async function open(url = '/auth/reset-password#token=abc_123-XYZ'): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
        const harness = await RouterTestingHarness.create();
        await harness.navigateByUrl(url);
        return { harness, element: harness.routeNativeElement as HTMLElement };
    }

    async function submit(password: string, confirmation = password, url?: string): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
        const opened = await open(url);
        for (const [id, value] of [
            ['password', password],
            ['confirmPassword', confirmation]
        ]) {
            const input = opened.element.querySelector<HTMLInputElement>(`#${id}`)!;
            input.value = value;
            input.dispatchEvent(new Event('input'));
        }
        opened.element.querySelector('form')!.dispatchEvent(new Event('submit'));
        opened.harness.detectChanges();
        return opened;
    }

    it('cria a nova senha com o token do link e leva ao login com um aviso', async () => {
        auth.resetPassword.mockReturnValue(of(undefined));
        const add = vi.spyOn(messages, 'add');

        await submit('Nova@1234');
        await TestBed.inject(Router).navigated;

        expect(auth.resetPassword).toHaveBeenCalledWith({ token: 'abc_123-XYZ', password: 'Nova@1234' });
        expect(add).toHaveBeenCalledWith(expect.objectContaining({ severity: 'success', summary: 'Senha alterada', detail: 'Entre com a nova senha.' }));
        await vi.waitFor(() => expect(TestBed.inject(Router).url).toBe('/auth/login'));
    });

    it('não envia quando as senhas não conferem', async () => {
        const { element } = await submit('Nova@1234', 'Outra@1234');

        expect(auth.resetPassword).not.toHaveBeenCalled();
        expect(element.textContent).toContain('As senhas não conferem.');
    });

    it('exige senha com pelo menos 8 caracteres', async () => {
        const { element } = await submit('1234567');

        expect(auth.resetPassword).not.toHaveBeenCalled();
        expect(element.querySelector('#password-rule')?.textContent).toBe('A senha deve ter de 8 a 100 caracteres.');
        expect(element.querySelector('#password-rule')?.classList).toContain('form-error');
        expect(element.querySelector('#password')?.getAttribute('aria-invalid')).toBe('true');
        expect(element.querySelector('#password')?.getAttribute('aria-describedby')).toBe('password-rule');
    });

    it('oferece pedir outro link quando o link não vale mais', async () => {
        const detail = 'Este link de recuperação não vale mais: ele expirou, já foi usado ou foi trocado por um mais novo. Peça um novo link.';
        auth.resetPassword.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 422, error: { detail, code: 'auth.password_reset_invalid_link' } })));

        const { element } = await submit('Nova@1234');

        expect(element.textContent).toContain(detail);
        expect(element.querySelector('form a[href="/auth/forgot-password"]')?.textContent).toContain('Pedir um novo link');
    });

    it('mostra só a mensagem nos outros erros da API', async () => {
        auth.resetPassword.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 500, error: null })));

        const { element } = await submit('Nova@1234');

        expect(element.textContent).toContain('Ocorreu um erro no servidor.');
        expect(element.querySelector('form a[href="/auth/forgot-password"]')).toBeNull();
    });

    it('avisa quando o endereço chega sem o token', async () => {
        const { element } = await open('/auth/reset-password');

        expect(element.querySelector('form')).toBeNull();
        expect(element.textContent).toContain('Este link de recuperação está incompleto.');
        expect(element.querySelector('a[href="/auth/forgot-password"]')?.textContent).toContain('Pedir um novo link');
    });
});
