using System.Net;
using System.Text;

namespace ArtGallery.ClientApp.Tests;

/// <summary>Stands in for the network: records the multipart fields of the request and answers with "{}".</summary>
internal sealed class RecordingHandler(HttpStatusCode statusCode) : HttpMessageHandler
{
    public Dictionary<string, List<string>> Fields { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.Content is MultipartFormDataContent form)
        {
            foreach (var part in form)
            {
                var name = part.Headers.ContentDisposition!.Name!.Trim('"');
                if (!Fields.TryGetValue(name, out var values))
                {
                    Fields[name] = values = [];
                }

                values.Add(await part.ReadAsStringAsync(cancellationToken));
            }
        }

        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };
    }
}
