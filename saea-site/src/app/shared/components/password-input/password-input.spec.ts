import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { PasswordInput } from './password-input';

@Component({
    imports: [ReactiveFormsModule, PasswordInput],
    template: `<app-password-input inputId="senha" autocomplete="new-password" placeholder="Sua senha" [formControl]="control" [invalid]="invalid()" [required]="true" [describedBy]="describedBy()" />`
})
class Host {
    readonly control = new FormControl('inicial');
    readonly invalid = signal(false);
    readonly describedBy = signal<string | null>(null);
}

describe('PasswordInput', () => {
    function render() {
        const fixture = TestBed.createComponent(Host);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;
        return { fixture, host: fixture.componentInstance, field: element.querySelector<HTMLInputElement>('input')!, toggle: element.querySelector<HTMLButtonElement>('button')! };
    }

    it('mostra o valor do formulário num campo de senha com o id, o preenchimento automático e a obrigatoriedade', () => {
        const { field } = render();

        expect(field.id).toBe('senha');
        expect(field.type).toBe('password');
        expect(field.value).toBe('inicial');
        expect(field.getAttribute('autocomplete')).toBe('new-password');
        expect(field.placeholder).toBe('Sua senha');
        expect(field.getAttribute('aria-required')).toBe('true');
    });

    it('devolve ao formulário o que a pessoa digita e marca o campo como tocado ao sair dele', () => {
        const { host, field } = render();

        field.value = 'Senha@123';
        field.dispatchEvent(new Event('input'));
        field.dispatchEvent(new Event('blur'));

        expect(host.control.value).toBe('Senha@123');
        expect(host.control.touched).toBe(true);
    });

    it('mostra e esconde a senha por um botão de alternância alcançável pelo teclado', () => {
        const { fixture, field, toggle } = render();
        expect(toggle.type).toBe('button');
        expect(toggle.getAttribute('aria-label')).toBe('Mostrar senha');
        expect(toggle.getAttribute('aria-controls')).toBe('senha');
        expect(toggle.getAttribute('aria-pressed')).toBe('false');

        toggle.click();
        fixture.detectChanges();
        expect(field.type).toBe('text');
        expect(toggle.getAttribute('aria-pressed')).toBe('true');

        toggle.click();
        fixture.detectChanges();
        expect(field.type).toBe('password');
    });

    it('marca o campo inválido e o liga ao texto que o descreve', () => {
        const { fixture, host, field } = render();
        expect(field.hasAttribute('aria-invalid')).toBe(false);
        expect(field.hasAttribute('aria-describedby')).toBe(false);

        host.invalid.set(true);
        host.describedBy.set('senha-erro');
        fixture.detectChanges();

        expect(field.getAttribute('aria-invalid')).toBe('true');
        expect(field.getAttribute('aria-describedby')).toBe('senha-erro');
    });

    it('desabilita o campo e o botão junto com o formulário', () => {
        const { fixture, host, field, toggle } = render();

        host.control.disable();
        fixture.detectChanges();

        expect(field.disabled).toBe(true);
        expect(toggle.disabled).toBe(true);
    });

    it('aceita um valor vazio vindo do formulário', () => {
        const { fixture, host, field } = render();

        host.control.setValue(null);
        fixture.detectChanges();

        expect(field.value).toBe('');
    });
});
