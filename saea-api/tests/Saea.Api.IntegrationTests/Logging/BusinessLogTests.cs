using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Reservations;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Logging;

[Collection(nameof(ApiCollection))]
public class BusinessLogTests(SaeaApiFactory factory)
{
    private static (HttpRequestMessage Request, string TraceId) Traced(HttpMethod method, string url, object? body = null)
    {
        var traceId = ActivityTraceId.CreateRandom().ToHexString();
        var request = new HttpRequestMessage(method, url)
        {
            Content = body is null ? null : JsonContent.Create(body, options: HttpContentExtensions.JsonOptions)
        };
        request.Headers.Add("traceparent", $"00-{traceId}-{ActivitySpanId.CreateRandom().ToHexString()}-01");
        return (request, traceId);
    }

    [Fact]
    public async Task Reserva_solicitada_pode_ser_rastreada_da_requisicao_ao_registro_no_banco()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        var (request, traceId) = Traced(HttpMethod.Post, "/api/reservations",
            new CreateReservationRequest(ResourceType.Desk, structure.ReservableDeskId, Weekday(10), 60, null));

        var response = await factory.CreateClientFor(user).SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var reservation = await response.Content.ReadJsonAsync<ReservationResponse>();
        var log = Assert.Single(factory.Logs.Entries, e => e.EventId.Name == "ReservationRequested" && Equals(e.Properties["ReservationId"], reservation.Id));
        Assert.Equal(traceId, log.Scopes["TraceId"]);
        Assert.Equal(user.Id, log.Properties["UserId"]);
        Assert.Equal(structure.ReservableDeskId, log.Properties["ResourceId"]);
    }

    [Fact]
    public async Task Erro_devolve_o_mesmo_traceId_registrado_no_log()
    {
        var client = await factory.CreateClientAsync();
        var (request, traceId) = Traced(HttpMethod.Post, $"/api/reservations/{Guid.NewGuid()}/cancel");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(traceId, (await response.Content.ReadJsonAsync<ErrorResponse>()).TraceId);
        Assert.Contains(factory.Logs.Entries, e => e.Category == typeof(ExceptionHandlingMiddleware).FullName && Equals(e.Scopes.GetValueOrDefault("TraceId"), traceId));
    }
}
