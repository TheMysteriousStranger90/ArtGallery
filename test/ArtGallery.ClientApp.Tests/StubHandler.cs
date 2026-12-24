using System.Net;
using System.Text;

namespace ArtGallery.ClientApp.Tests;

/// <summary>Answers every request with the same status and JSON body, and counts the requests.</summary>
internal sealed class StubHandler(HttpStatusCode statusCode, string body = "{}") : HttpMessageHandler
{
    public int Requests { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Requests++;
        await Task.Yield();
        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
    }
}
