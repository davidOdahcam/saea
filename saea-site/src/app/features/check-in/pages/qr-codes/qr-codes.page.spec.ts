import { DOCUMENT } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import QRCode from 'qrcode';
import { of } from 'rxjs';
import { CheckInCode } from '@/app/features/buildings/models/building.model';
import { BuildingService } from '@/app/features/buildings/services/building.service';
import { FIRST_FLOOR, GROUND_FLOOR, LIBRARY } from '@/app/features/reservations/testing/reservation-fixtures';
import { QrCodesPage } from './qr-codes.page';

const CODES: Record<string, CheckInCode[]> = {
    f1: [
        { id: 'r35', type: 'Room', externalId: 'ROOM-BCP01S035', name: 'Cabine de estudo', roomName: 'Cabine de estudo', code: '0f3c2b9a8d7e4f61a5b4c3d2e1f00a1b' },
        { id: 'd5', type: 'Desk', externalId: 'DESK-RDAF-00005', name: 'DESK-RDAF-00005', roomName: 'Acervo/Leitura', code: '9a8b7c6d5e4f30211a2b3c4d5e6f7a8b' }
    ],
    f2: [{ id: 'r2', type: 'Room', externalId: 'ROOM-BCP02S002', name: 'Auditório', roomName: 'Auditório', code: '11112222333344445555666677778888' }]
};

async function render() {
    const toQrCode = vi.spyOn(QRCode, 'toString');
    const checkInCodes = vi.fn((buildingId: string, floorId: string) => of(CODES[floorId] ?? []));
    TestBed.configureTestingModule({
        imports: [QrCodesPage],
        providers: [{ provide: BuildingService, useValue: { listManaged: () => of([LIBRARY]), listFloors: () => of([GROUND_FLOOR, FIRST_FLOOR]), checkInCodes } }]
    });
    const fixture = TestBed.createComponent(QrCodesPage);
    const element = fixture.nativeElement as HTMLElement;
    const page = fixture.componentInstance as unknown as { floorId: { set(value: string): void }; type: { set(value: string): void }; query: { set(value: string): void } };
    const settle = async () => {
        await fixture.whenStable();
        await vi.waitFor(() => expect(element.querySelector('app-loader')).toBeNull());
        await fixture.whenStable();
    };
    const titles = () => [...element.querySelectorAll('.qr-card__title')].map((title) => title.textContent!.trim());
    await settle();
    return { fixture, element, page, settle, titles, checkInCodes, toQrCode };
}

describe('QrCodesPage', () => {
    afterEach(() => vi.restoreAllMocks());

    it('gera o QR Code de cada sala e mesa reservável do primeiro andar', async () => {
        const { element, titles, checkInCodes } = await render();

        expect(checkInCodes).toHaveBeenCalledWith(LIBRARY.id, GROUND_FLOOR.id);
        expect(element.querySelector('.qr-codes__title')!.textContent).toContain('Biblioteca Central · Pavimento 1');
        expect(titles()).toEqual(['Cabine de estudo', 'Mesa RDAF-00005']);
        expect(element.querySelectorAll('.qr-card')[1].textContent).toContain('RDAF-00005 · Acervo/Leitura');

        const image = element.querySelector<HTMLImageElement>('.qr-card__image')!;
        expect(image.alt).toBe('QR Code de check-in de Cabine de estudo');
        expect(image.getAttribute('src')).toMatch(/^data:image\/svg\+xml;charset=utf-8,/);
    });

    it('aponta cada QR Code para a página de check-in do site, com o código do recurso', async () => {
        const { element, toQrCode } = await render();

        const base = TestBed.inject(DOCUMENT).baseURI;
        expect(toQrCode.mock.calls.map(([text]) => text)).toEqual([new URL('member/checkin/0f3c2b9a8d7e4f61a5b4c3d2e1f00a1b', base).href, new URL('member/checkin/9a8b7c6d5e4f30211a2b3c4d5e6f7a8b', base).href]);
        const svg = decodeURIComponent(element.querySelector<HTMLImageElement>('.qr-card__image')!.getAttribute('src')!.split(',')[1]);
        expect(svg).toContain('<svg');
    });

    it('filtra pelo tipo e pela busca, sem diferenciar acentos', async () => {
        const { fixture, page, titles, element } = await render();

        page.type.set('Desk');
        await fixture.whenStable();
        expect(titles()).toEqual(['Mesa RDAF-00005']);

        page.type.set('all');
        page.query.set('cabíne');
        await fixture.whenStable();
        expect(titles()).toEqual(['Cabine de estudo']);

        page.query.set('auditório');
        await fixture.whenStable();
        expect(element.textContent).toContain('Nenhum QR Code encontrado.');
    });

    it('troca os QR Codes ao escolher outro andar', async () => {
        const { page, settle, titles, checkInCodes } = await render();

        page.floorId.set(FIRST_FLOOR.id);
        await settle();

        expect(checkInCodes).toHaveBeenLastCalledWith(LIBRARY.id, FIRST_FLOOR.id);
        expect(titles()).toEqual(['Auditório']);
    });

    it('imprime a folha com os QR Codes', async () => {
        const { element } = await render();
        const print = vi.spyOn(TestBed.inject(DOCUMENT).defaultView!, 'print').mockImplementation(() => undefined);

        element.querySelector<HTMLButtonElement>('app-page-hero p-button button')!.click();

        expect(print).toHaveBeenCalled();
    });
});
