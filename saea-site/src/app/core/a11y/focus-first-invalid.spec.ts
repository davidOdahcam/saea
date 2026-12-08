import { Component, ElementRef, signal, viewChild } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { injectFocusFirstInvalid } from './focus-first-invalid';

@Component({
    template: `
        <input id="valido" />
        <input id="primeiro" [attr.aria-invalid]="submitted() || null" />
        <input id="segundo" [attr.aria-invalid]="submitted() || null" />
        <div #outro><input id="no-outro" [attr.aria-invalid]="submitted() || null" /></div>
    `
})
class Host {
    readonly submitted = signal(false);
    private readonly other = viewChild.required<ElementRef<HTMLElement>>('outro');
    readonly focusInHost = injectFocusFirstInvalid();
    readonly focusInOther = injectFocusFirstInvalid(() => this.other().nativeElement);

    submit(focus: () => void): void {
        this.submitted.set(true);
        focus();
    }
}

describe('injectFocusFirstInvalid', () => {
    it('leva o foco ao primeiro campo inválido depois que os erros aparecem', async () => {
        const fixture = TestBed.createComponent(Host);
        await fixture.whenStable();

        fixture.componentInstance.submit(fixture.componentInstance.focusInHost);
        await fixture.whenStable();

        expect(document.activeElement?.id).toBe('primeiro');
    });

    it('procura só dentro do contêiner indicado', async () => {
        const fixture = TestBed.createComponent(Host);
        await fixture.whenStable();

        fixture.componentInstance.submit(fixture.componentInstance.focusInOther);
        await fixture.whenStable();

        expect(document.activeElement?.id).toBe('no-outro');
    });

    it('não mexe no foco quando não há campo inválido', async () => {
        const fixture = TestBed.createComponent(Host);
        await fixture.whenStable();
        const valid = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>('#valido')!;
        valid.focus();

        fixture.componentInstance.focusInHost();
        fixture.detectChanges();
        await fixture.whenStable();

        expect(document.activeElement).toBe(valid);
    });
});
