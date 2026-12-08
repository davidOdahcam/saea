import { TestBed } from '@angular/core/testing';
import { DialogFocusRestorer } from './dialog-focus-restorer';

const mutationsDelivered = () => new Promise((resolve) => setTimeout(resolve));

describe('DialogFocusRestorer', () => {
    let opener: HTMLButtonElement;
    let mask: HTMLDivElement;
    let field: HTMLInputElement;

    async function openDialog(): Promise<void> {
        mask = document.createElement('div');
        mask.className = 'p-dialog-mask';
        field = document.createElement('input');
        mask.append(field);
        document.body.append(mask);
        await mutationsDelivered();
        field.focus();
    }

    beforeEach(() => {
        TestBed.inject(DialogFocusRestorer).start();
        opener = document.createElement('button');
        document.body.append(opener);
        opener.focus();
    });

    afterEach(() => {
        opener.remove();
        mask?.remove();
    });

    it('devolve o foco a quem abriu o diálogo quando ele fecha', async () => {
        await openDialog();
        expect(document.activeElement).toBe(field);

        mask.remove();
        await mutationsDelivered();

        expect(document.activeElement).toBe(opener);
    });

    it('mantém o foco que já foi levado a outro elemento', async () => {
        const other = document.createElement('a');
        other.href = '#';
        document.body.append(other);
        await openDialog();

        other.focus();
        mask.remove();
        await mutationsDelivered();

        expect(document.activeElement).toBe(other);
        other.remove();
    });

    it('não tenta focar quem abriu o diálogo se ele saiu da página', async () => {
        await openDialog();

        opener.remove();
        mask.remove();
        await mutationsDelivered();

        expect(document.activeElement).toBe(document.body);
    });
});
