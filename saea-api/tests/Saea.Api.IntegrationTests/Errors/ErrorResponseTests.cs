using System.Net;
using System.Net.Http.Json;
using System.Text;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.IoC.Middleware;

namespace Saea.Api.IntegrationTests.Errors;

[Collection(nameof(ApiCollection))]
public class ErrorResponseTests(SaeaApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Excecao_do_dominio_vira_resposta_padronizada_com_o_status_do_tipo()
    {
        var response = await _client.GetAsync("/test/errors/not-found");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(body);
        Assert.Equal("test.not_found", body.Code);
        Assert.Equal("Recurso de teste não encontrado.", body.Detail);
        Assert.Equal(404, body.Status);
        Assert.False(string.IsNullOrWhiteSpace(body.TraceId));
    }

    [Fact]
    public async Task Texto_acentuado_e_escrito_sem_escape()
    {
        var content = await (await _client.GetAsync("/test/errors/not-found")).Content.ReadAsStringAsync();

        Assert.Contains("Recurso de teste não encontrado.", content);
        Assert.Contains("Não encontrado", content);
    }

    [Fact]
    public async Task Regra_de_negocio_responde_422_com_os_argumentos()
    {
        var response = await _client.GetAsync("/test/errors/business-rule");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("30", Assert.Single(body!.Args).ToString());
    }

    [Fact]
    public async Task Erro_de_validacao_responde_400_com_os_erros_por_campo()
    {
        var response = await _client.GetAsync("/test/errors/validation");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("validation.error", body!.Code);
        Assert.Equal("Informe o nome.", body.Detail);
        Assert.Equal(["Informe o nome."], body.Errors!["fullName"]);
        Assert.Equal(["Informe um e-mail válido."], body.Errors["email"]);
    }

    [Theory]
    [InlineData("{\"role\":\"Chefe\",\"when\":\"2026-11-03T13:00:00Z\"}", "role")]
    [InlineData("{\"role\":\"Member\",\"when\":\"ontem\"}", "when")]
    [InlineData("{\"role\":", "_")]
    public async Task Corpo_ilegivel_responde_400_no_formato_padrao(string json, string field)
    {
        var response = await _client.PostAsync("/test/errors/body", new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("validation.error", body!.Code);
        Assert.Equal("Os dados enviados são inválidos. Verifique os campos e tente novamente.", body.Detail);
        Assert.True(body.Errors!.ContainsKey(field));
        Assert.False(string.IsNullOrEmpty(body.TraceId));
    }

    [Fact]
    public async Task Erro_inesperado_responde_500_sem_vazar_detalhes()
    {
        var response = await _client.GetAsync("/test/errors/unexpected");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Detalhe interno", content);
        Assert.Contains("\"code\":\"unknown\"", content);
    }
}
