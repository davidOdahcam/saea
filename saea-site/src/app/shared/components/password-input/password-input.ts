import { Component, forwardRef, input, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { InputText } from 'primeng/inputtext';

/**
 * Substitui o campo de senha do PrimeNG, em que o olho é um ícone clicável, fora da ordem do Tab e
 * sem nome para os leitores de tela. Aqui ele é um botão de alternância (`aria-pressed`) ligado ao
 * campo.
 */
@Component({
    selector: 'app-password-input',
    imports: [InputText],
    providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => PasswordInput), multi: true }],
    template: `
        <div class="password-input">
            <input
                pInputText
                class="password-input__field"
                [id]="inputId()"
                [type]="visible() ? 'text' : 'password'"
                [attr.autocomplete]="autocomplete()"
                [attr.placeholder]="placeholder() || null"
                [attr.aria-describedby]="describedBy() || null"
                [attr.aria-invalid]="invalid() || null"
                [attr.aria-required]="required() || null"
                [invalid]="invalid()"
                [value]="value()"
                [disabled]="disabled()"
                (input)="onInput($event)"
                (blur)="onTouched()"
            />
            <button type="button" class="password-input__toggle" aria-label="Mostrar senha" [attr.aria-controls]="inputId()" [attr.aria-pressed]="visible()" [disabled]="disabled()" (click)="visible.set(!visible())">
                <i class="pi" [class.pi-eye]="!visible()" [class.pi-eye-slash]="visible()" aria-hidden="true"></i>
            </button>
        </div>
    `,
    styles: `
        :host {
            display: block;
        }

        .password-input {
            position: relative;
        }

        .password-input__field {
            width: 100%;
            padding-right: 2.75rem;
        }

        /* O Edge tem o próprio botão de revelar a senha; com o nosso, ficariam dois. */
        .password-input__field::-ms-reveal {
            display: none;
        }

        .password-input__toggle {
            position: absolute;
            top: 50%;
            right: 0.25rem;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 2.25rem;
            height: 2.25rem;
            padding: 0;
            border: 0;
            border-radius: var(--content-border-radius, 0.5rem);
            background: transparent;
            color: var(--text-color-secondary);
            cursor: pointer;
            transform: translateY(-50%);

            &:hover {
                color: var(--text-color);
                background: var(--surface-hover);
            }

            &:focus-visible {
                outline: var(--focus-ring-width) var(--focus-ring-style) var(--focus-ring-color);
                outline-offset: 0;
            }

            &:disabled {
                cursor: default;
                opacity: 0.6;
            }
        }
    `
})
export class PasswordInput implements ControlValueAccessor {
    readonly inputId = input.required<string>();
    readonly autocomplete = input<'current-password' | 'new-password'>('current-password');
    readonly placeholder = input('');
    readonly invalid = input(false);
    readonly required = input(false);
    readonly describedBy = input<string | null>(null);

    protected readonly value = signal('');
    protected readonly visible = signal(false);
    protected readonly disabled = signal(false);

    private onChange: (value: string) => void = () => undefined;
    protected onTouched: () => void = () => undefined;

    writeValue(value: string | null): void {
        this.value.set(value ?? '');
    }

    registerOnChange(fn: (value: string) => void): void {
        this.onChange = fn;
    }

    registerOnTouched(fn: () => void): void {
        this.onTouched = fn;
    }

    setDisabledState(disabled: boolean): void {
        this.disabled.set(disabled);
    }

    protected onInput(event: Event): void {
        const value = (event.target as HTMLInputElement).value;
        this.value.set(value);
        this.onChange(value);
    }
}
