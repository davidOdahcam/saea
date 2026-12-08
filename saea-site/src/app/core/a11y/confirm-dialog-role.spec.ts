import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ConfirmationService } from 'primeng/api';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { ConfirmDialogRole } from './confirm-dialog-role';

@Component({
    imports: [ConfirmDialog, ConfirmDialogRole],
    providers: [ConfirmationService],
    template: `<p-confirmdialog />`
})
class Host {}

describe('ConfirmDialogRole', () => {
    it('tira o papel de diálogo do elemento vazio que o PrimeNG deixa na página', async () => {
        const fixture = TestBed.createComponent(Host);
        await fixture.whenStable();

        const inner = (fixture.nativeElement as HTMLElement).querySelector('p-confirmdialog > p-dialog')!;

        expect(inner).not.toBeNull();
        expect(inner.hasAttribute('role')).toBe(false);
    });
});
