import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { BuildingService } from './building.service';

describe('BuildingService', () => {
    let service: BuildingService;
    let http: HttpTestingController;

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        service = TestBed.inject(BuildingService);
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => http.verify());

    it('busca os edifícios uma única vez e reaproveita o resultado', () => {
        const results: unknown[] = [];

        service.list().subscribe((buildings) => results.push(buildings));
        http.expectOne('/api/buildings').flush([{ id: 'p1' }]);
        service.list().subscribe((buildings) => results.push(buildings));

        expect(results).toEqual([[{ id: 'p1' }], [{ id: 'p1' }]]);
    });

    it('não guarda em cache uma requisição que falhou', () => {
        service.list().subscribe({ error: () => undefined });
        http.expectOne('/api/buildings').flush(null, { status: 500, statusText: 'Erro' });

        service.list().subscribe();
        http.expectOne('/api/buildings').flush([]);
    });

    it('guarda os andares por edifício', () => {
        service.listFloors('p1').subscribe();
        http.expectOne('/api/buildings/p1/floors').flush([]);
        service.listFloors('p1').subscribe();
        service.listFloors('p2').subscribe();

        http.expectOne('/api/buildings/p2/floors').flush([]);
    });

    it('consulta os edifícios da gestão sempre na API, porque dependem de quem entrou', () => {
        service.listManaged().subscribe();
        service.listManaged().subscribe();

        expect(http.match('/api/manager/buildings')).toHaveLength(2);
    });

    it('consulta os recursos do andar sempre na API', () => {
        service.getFloorResources('p1', 'f1').subscribe();
        service.getFloorResources('p1', 'f1').subscribe();

        expect(http.match('/api/buildings/p1/floors/f1/resources')).toHaveLength(2);
    });
});
