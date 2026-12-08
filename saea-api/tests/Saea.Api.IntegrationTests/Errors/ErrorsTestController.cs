using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;

namespace Saea.Api.IntegrationTests.Errors;

[ApiController]
[Route("test/errors")]
public class ErrorsTestController : ControllerBase
{
    [HttpGet("not-found")]
    public IActionResult ThrowNotFound()
        => throw new NotFoundException("test.not_found", "Recurso de teste não encontrado.");

    [HttpGet("business-rule")]
    public IActionResult ThrowBusinessRule()
        => throw new BusinessRuleException("test.rule", "A duração mínima é de 30 min.", 30);

    [HttpGet("validation")]
    public IActionResult ThrowValidation()
        => throw new ValidationException([
            new ValidationFailure("FullName", "Informe o nome."),
            new ValidationFailure("Email", "Informe um e-mail válido.")
        ]);

    [HttpGet("unexpected")]
    public IActionResult ThrowUnexpected()
        => throw new InvalidOperationException("Detalhe interno que não deve vazar.");

    [HttpPost("body")]
    public IActionResult ReadBody(TestBody body) => Ok(body);

    public sealed record TestBody(UserRole Role, DateTime When);
}
