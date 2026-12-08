import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '@/app/core/auth/auth.service';
import { ForgotPasswordPage } from './forgot-password.page';

describe('ForgotPasswordPage', () => {
    const auth = { requestPasswordReset: vi.fn() };

    beforeEach(() => {
        auth.requestPasswordReset.mockReset();
        TestBed.configureTestingModule({
            imports: [ForgotPasswordPage],
            providers: [provideRouter([]), { provide: AuthService, useValue: auth }]
        });
    });

    function submit(email: string): { element: HTMLElement; detectChanges: () => void } {
        const fixture = TestBed.createComponent(ForgotPasswordPage);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;
        const input = element.querySelector<HTMLInputElement>('#email')!;
        input.value = email;
        input.dispatchEvent(new Event('input'));
        element.querySelector('form')!.dispatchEvent(new Event('submit'));
        fixture.detectChanges();
        return { element, detectChanges: () => fixture.detectChanges() };
    }

    it('pede o link e confirma sem dizer se a conta existe', () => {
        auth.requestPasswordReset.mockReturnValue(of(undefined));

        const { element } = submit('  ana@saea.ufrrj.br ');

        expect(auth.requestPasswordReset).toHaveBeenCalledWith({ email: 'ana@saea.ufrrj.br' });
        expect(element.querySelector('form')).toBeNull();
        expect(element.textContent).toContain('Se houver uma conta ativa com o e-mail ana@saea.ufrrj.br, enviamos para ele um link');
        expect(element.textContent).toContain('O link vale por 30 minutos.');
    });

    it('volta ao formulário para pedir outro link', () => {
        auth.requestPasswordReset.mockReturnValue(of(undefined));
        const { element, detectChanges } = submit('ana@saea.ufrrj.br');

        element.querySelector<HTMLButtonElement>('p-button button')!.click();
        detectChanges();

        expect(element.querySelector('form')).not.toBeNull();
    });

    it('não envia um e-mail inválido', () => {
        const { element } = submit('ana');

        expect(auth.requestPasswordReset).not.toHaveBeenCalled();
        expect(element.querySelector('#email-error')?.textContent).toBe('Informe um e-mail válido.');
        expect(element.querySelector('#email')?.getAttribute('aria-invalid')).toBe('true');
        expect(element.querySelector('#email')?.getAttribute('aria-describedby')).toBe('email-error');
    });

    it('exibe a mensagem da API, como o envio de e-mails desligado', () => {
        const detail = 'A recuperação de senha por e-mail não está disponível. Procure a administração da biblioteca.';
        auth.requestPasswordReset.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 422, error: { detail } })));

        const { element } = submit('ana@saea.ufrrj.br');

        expect(element.textContent).toContain(detail);
        expect(element.querySelector('form')).not.toBeNull();
    });

    it('leva de volta ao login', () => {
        const fixture = TestBed.createComponent(ForgotPasswordPage);
        fixture.detectChanges();

        expect((fixture.nativeElement as HTMLElement).querySelector('a[href="/auth/login"]')?.textContent).toContain('Entrar');
    });
});
