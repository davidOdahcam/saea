import { DatePipe, formatDate } from '@angular/common';
import { Component, LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PrimeNG } from 'primeng/config';
import { appConfig } from './app.config';

@Component({
    imports: [DatePipe],
    template: `{{ instante | date: 'dd/MM/yyyy HH:mm' }}`
})
class DateHost {
    readonly instante = '2026-10-30T21:30:00Z';
}

describe('appConfig', () => {
    beforeEach(() => TestBed.configureTestingModule({ providers: appConfig.providers }));

    it('usa o locale pt-BR para datas', () => {
        const locale = TestBed.inject(LOCALE_ID);

        expect(locale).toBe('pt-BR');
        expect(formatDate(new Date(2026, 9, 30), 'EEEE, d MMMM', locale)).toBe('sexta-feira, 30 outubro');
    });

    it('exibe datas no horário de Brasília, qualquer que seja o fuso do navegador', () => {
        const fixture = TestBed.createComponent(DateHost);
        fixture.detectChanges();

        expect((fixture.nativeElement as HTMLElement).textContent?.trim()).toBe('30/10/2026 18:30');
    });

    it('traduz os componentes do PrimeNG para o português', () => {
        expect(TestBed.inject(PrimeNG).translation.dayNames?.[1]).toBe('Segunda');
    });
});
