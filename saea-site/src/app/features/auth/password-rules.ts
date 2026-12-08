import { AbstractControl, ValidationErrors } from '@angular/forms';

/** Mesmos limites validados pela API. */
export const PASSWORD_MIN = 8;
export const PASSWORD_MAX = 100;

export function passwordsMatch(group: AbstractControl): ValidationErrors | null {
    const password = group.get('password')?.value as string;
    const confirmation = group.get('confirmPassword')?.value as string;
    return confirmation && password !== confirmation ? { passwordMismatch: true } : null;
}
