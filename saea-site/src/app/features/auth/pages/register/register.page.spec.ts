import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '@/app/core/auth/auth.service';
import { RegisterPage } from './register.page';

describe('RegisterPage', () => {
    const auth = { register: vi.fn(), homePath: vi.fn(() => '/member') };

    beforeEach(() => {
        auth.register.mockReset();
        TestBed.configureTestingModule({
            imports: [RegisterPage],
            providers: [provideRouter([]), { provide: AuthService, useValue: auth }]
        });
    });

    function fill(values: Record<string, string>): HTMLElement {
        const fixture = TestBed.createComponent(RegisterPage);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;
        for (const [id, value] of Object.entries(values)) {
            const input = element.querySelector<HTMLInputElement>(`#${id}`)!;
            input.value = value;
            input.dispatchEvent(new Event('input'));
        }
        element.querySelector('form')!.dispatchEvent(new Event('submit'));
        fixture.detectChanges();
        return element;
    }

    const valid = { fullName: ' Carla Souza ', email: 'carla@saea.ufrrj.br', password: 'Senha@123', confirmPassword: 'Senha@123' };

    it('cria a conta e leva à página inicial', () => {
        auth.register.mockReturnValue(of({}));
        const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

        fill(valid);

        expect(auth.register).toHaveBeenCalledWith({ fullName: 'Carla Souza', email: 'carla@saea.ufrrj.br', password: 'Senha@123' });
        expect(navigate).toHaveBeenCalledWith('/member');
    });

    it('não envia quando as senhas não conferem', () => {
        const element = fill({ ...valid, confirmPassword: 'Outra@123' });

        expect(auth.register).not.toHaveBeenCalled();
        expect(element.textContent).toContain('As senhas não conferem.');
    });

    it('exige senha com pelo menos 8 caracteres', () => {
        const element = fill({ ...valid, password: '1234567', confirmPassword: '1234567' });

        expect(auth.register).not.toHaveBeenCalled();
        expect(element.querySelector('#password-rule')?.textContent).toBe('A senha deve ter de 8 a 100 caracteres.');
        expect(element.querySelector('#password-rule')?.classList).toContain('form-error');
        expect(element.querySelector('#password')?.getAttribute('aria-invalid')).toBe('true');
    });

    it('mostra a regra da senha antes do envio, ligada ao campo', () => {
        const fixture = TestBed.createComponent(RegisterPage);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;

        expect(element.querySelector('#password')?.getAttribute('aria-describedby')).toBe('password-rule');
        expect(element.querySelector('#password-rule')?.classList).not.toContain('form-error');
    });

    it('liga cada erro ao seu campo e leva o foco ao primeiro campo com erro', async () => {
        const fixture = TestBed.createComponent(RegisterPage);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;

        element.querySelector('form')!.dispatchEvent(new Event('submit'));
        await fixture.whenStable();

        const name = element.querySelector('#fullName')!;
        expect(name.getAttribute('aria-invalid')).toBe('true');
        expect(name.getAttribute('aria-describedby')).toBe('fullName-error');
        expect(element.querySelector('#email')?.getAttribute('aria-describedby')).toBe('email-error');
        expect(element.querySelector('#confirmPassword')?.getAttribute('aria-describedby')).toBe('confirmPassword-error');
        expect(element.querySelector('#fullName-error')?.textContent).toContain('Informe o nome completo');
        expect(document.activeElement).toBe(name);
    });

    it('exibe a mensagem da API, como e-mail já cadastrado', () => {
        auth.register.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { detail: 'Já existe uma conta com este e-mail.' } })));

        const element = fill(valid);

        expect(element.textContent).toContain('Já existe uma conta com este e-mail.');
    });
});
