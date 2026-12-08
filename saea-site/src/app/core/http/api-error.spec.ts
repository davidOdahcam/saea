import { HttpErrorResponse } from '@angular/common/http';
import { apiErrorCode, apiErrorMessage } from './api-error';

function httpError(status: number, error: unknown = null): HttpErrorResponse {
    return new HttpErrorResponse({ status, error });
}

describe('api-error', () => {
    describe('apiErrorMessage', () => {
        it('usa o detail enviado pela API', () => {
            expect(apiErrorMessage(httpError(409, { detail: 'O recurso já está reservado nesse período.' }))).toBe('O recurso já está reservado nesse período.');
        });

        it('avisa quando não há conexão com o servidor', () => {
            expect(apiErrorMessage(httpError(0))).toBe('Não foi possível conectar ao servidor. Verifique sua conexão.');
        });

        it('usa uma mensagem genérica quando a resposta não traz o detail', () => {
            expect(apiErrorMessage(httpError(400, { detail: '   ' }))).toBe('Não foi possível concluir a operação.');
            expect(apiErrorMessage(httpError(502, '<html>Bad Gateway</html>'))).toBe('Ocorreu um erro no servidor. Tente novamente em instantes.');
        });

        it('trata erros que não vieram de uma requisição', () => {
            expect(apiErrorMessage(new Error('falha'))).toBe('Ocorreu um erro inesperado.');
        });
    });

    describe('apiErrorCode', () => {
        it('devolve o código estável do erro', () => {
            expect(apiErrorCode(httpError(409, { code: 'reservation.conflict', detail: 'Conflito.' }))).toBe('reservation.conflict');
        });

        it('devolve null quando não há código ou o erro não veio de uma requisição', () => {
            expect(apiErrorCode(httpError(500))).toBeNull();
            expect(apiErrorCode(httpError(404, { detail: 'Não encontrado.' }))).toBeNull();
            expect(apiErrorCode(new Error('falha'))).toBeNull();
        });
    });
});
