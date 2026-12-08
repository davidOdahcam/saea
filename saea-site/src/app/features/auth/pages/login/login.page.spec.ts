import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '@/app/core/auth/auth.service';
import { safeReturnUrl } from '@/app/features/auth/safe-return-url';
import { LoginPage } from './login.page';

describe('LoginPage', () => {
    const auth = { login: vi.fn(), homePath: vi.fn(() => '/member') };

    beforeEach(() => {
        auth.login.mockReset();
        TestBed.configureTestingModule({
            imports: [LoginPage],
            providers: [provideRouter([]), { provide: AuthService, useValue: auth }]
        });
    });

    function fill(email: string, password: string): HTMLElement {
        const fixture = TestBed.createComponent(LoginPage);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;
        const emailInput = element.querySelector<HTMLInputElement>('#email')!;
        const passwordInput = element.querySelector<HTMLInputElement>('#password')!;
        emailInput.value = email;
        emailInput.dispatchEvent(new Event('input'));
        passwordInput.value = password;
        passwordInput.dispatchEvent(new Event('input'));
        element.querySelector('form')!.dispatchEvent(new Event('submit'));
        fixture.detectChanges();
        return element;
    }

    it('autentica e leva à página inicial do papel', () => {
        auth.login.mockReturnValue(of({}));
        const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

        fill('ana@saea.ufrrj.br', 'Senha@123');

        expect(auth.login).toHaveBeenCalledWith({ email: 'ana@saea.ufrrj.br', password: 'Senha@123' });
        expect(navigate).toHaveBeenCalledWith('/member');
    });

    it('liga os erros aos campos e leva o foco ao primeiro campo com erro', async () => {
        const fixture = TestBed.createComponent(LoginPage);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;
        const email = element.querySelector<HTMLInputElement>('#email')!;
        email.value = 'ana@saea.ufrrj.br';
        email.dispatchEvent(new Event('input'));

        element.querySelector('form')!.dispatchEvent(new Event('submit'));
        await fixture.whenStable();

        const password = element.querySelector('#password')!;
        expect(auth.login).not.toHaveBeenCalled();
        expect(email.hasAttribute('aria-invalid')).toBe(false);
        expect(password.getAttribute('aria-invalid')).toBe('true');
        expect(password.getAttribute('aria-describedby')).toBe('password-error');
        expect(element.querySelector('#password-error')?.textContent).toBe('Informe a senha.');
        expect(document.activeElement).toBe(password);
    });

    it('exibe a mensagem da API quando as credenciais são recusadas', () => {
        auth.login.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 401, error: { detail: 'E-mail ou senha incorretos.' } })));

        const element = fill('ana@saea.ufrrj.br', 'errada');

        expect(element.textContent).toContain('E-mail ou senha incorretos.');
    });

    it('oferece a recuperação de senha', () => {
        const fixture = TestBed.createComponent(LoginPage);
        fixture.detectChanges();

        expect((fixture.nativeElement as HTMLElement).querySelector('a[href="/auth/forgot-password"]')?.textContent).toContain('Esqueci minha senha');
    });

    it('não envia o formulário com campos inválidos', () => {
        const element = fill('nao-e-email', '');

        expect(auth.login).not.toHaveBeenCalled();
        expect(element.textContent).toContain('Informe um e-mail válido.');
        expect(element.textContent).toContain('Informe a senha.');
    });
});

describe('safeReturnUrl', () => {
    it('aceita apenas caminhos internos fora das telas de autenticação', () => {
        expect(safeReturnUrl('/member/reservations')).toBe('/member/reservations');
        expect(safeReturnUrl('//site-malicioso.com')).toBeNull();
        expect(safeReturnUrl('https://site-malicioso.com')).toBeNull();
        expect(safeReturnUrl('/auth/login')).toBeNull();
        expect(safeReturnUrl(null)).toBeNull();
    });
});
