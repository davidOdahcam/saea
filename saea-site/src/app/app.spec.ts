import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { App } from './app';

describe('App', () => {
    beforeEach(async () => {
        await TestBed.configureTestingModule({
            imports: [App],
            providers: [provideRouter([]), MessageService]
        }).compileComponents();
    });

    it('deve criar a aplicação', () => {
        const fixture = TestBed.createComponent(App);
        expect(fixture.componentInstance).toBeTruthy();
    });

    it('deve renderizar o router-outlet e a área de avisos', () => {
        const fixture = TestBed.createComponent(App);
        fixture.detectChanges();
        const element = fixture.nativeElement as HTMLElement;
        expect(element.querySelector('router-outlet')).not.toBeNull();
        expect(element.querySelector('p-toast')).not.toBeNull();
    });
});
