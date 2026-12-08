using System.Collections.Concurrent;
using Saea.Application.Common.Interfaces;

namespace Saea.Api.IntegrationTests.Infrastructure;

public sealed class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();
    private readonly ConcurrentDictionary<string, bool> _failing = new(StringComparer.OrdinalIgnoreCase);

    public IEnumerable<EmailMessage> Sent => _sent;

    public void FailFor(string address) => _failing[address] = true;

    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        if (_failing.ContainsKey(message.ToAddress))
            throw new IOException("Conexão recusada pelo servidor SMTP.");
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }
}
