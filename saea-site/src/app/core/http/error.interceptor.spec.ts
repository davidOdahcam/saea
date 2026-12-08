import { HttpClient, HttpContext, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MessageService } from 'primeng/api';
import { SKIP_ERROR_TOAST } from './api-error';
import { errorInterceptor } from './error.interceptor';

describe('errorInterceptor', () => {
    let http: HttpClient;
    let controller: HttpTestingController;
    let messages: MessageService;

    beforeEach(() => {
        TestBed.configureTestingModule({
            providers: [MessageService, provideHttpClient(withInterceptors([errorInterceptor])), provideHttpClientTesting()]
        });
        http = TestBed.inject(HttpClient);
        controller = TestBed.inject(HttpTestingController);
        messages = TestBed.inject(MessageService);
        vi.spyOn(messages, 'add');
    });

    afterEach(() => controller.verify());

    function fail(status: number, body: object | null, context?: HttpContext): void {
        http.get('/api/teste', { context }).subscribe({ error: () => undefined });
        controller.expectOne('/api/teste').flush(body, { status, statusText: 'Erro' });
    }

    it('exibe a mensagem enviada pela API', () => {
        fail(409, { detail: 'O recurso não está disponível nesse período.', code: 'reservation.conflict' });

        expect(messages.add).toHaveBeenCalledWith(expect.objectContaining({ severity: 'error', detail: 'O recurso não está disponível nesse período.' }));
    });

    it('usa uma mensagem genérica para erro do servidor sem corpo', () => {
        fail(500, null);

        expect(messages.add).toHaveBeenCalledWith(expect.objectContaining({ summary: 'Erro no servidor', detail: 'Ocorreu um erro no servidor. Tente novamente em instantes.' }));
    });

    it('avisa quando não há conexão com o servidor', () => {
        http.get('/api/teste').subscribe({ error: () => undefined });
        controller.expectOne('/api/teste').error(new ProgressEvent('error'), { status: 0 });

        expect(messages.add).toHaveBeenCalledWith(expect.objectContaining({ summary: 'Sem conexão' }));
    });

    it('não exibe aviso para 401 nem para requisições marcadas', () => {
        fail(401, { detail: 'Sessão expirada.' });
        fail(422, { detail: 'Regra violada.' }, new HttpContext().set(SKIP_ERROR_TOAST, true));

        expect(messages.add).not.toHaveBeenCalled();
    });
});
