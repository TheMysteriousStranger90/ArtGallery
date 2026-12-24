using System.Net;
using System.Text;
using System.Text.Json;
using System.Web;

namespace ArtGallery.ClientApp.Tests;

/// <summary>Serves the ids page by page like the API: never more than 50 at once.</summary>
internal sealed class PagedHandler(IReadOnlyList<Guid> ids) : HttpMessageHandler
{
    public int Requests { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Requests++;
        var query = HttpUtility.ParseQueryString(request.RequestUri!.Query);
        var pageIndex = int.Parse(query["pageIndex"]!, System.Globalization.CultureInfo.InvariantCulture);
        var data = ids.Skip((pageIndex - 1) * 50).Take(50).Select(id => new { id });
        var body = JsonSerializer.Serialize(new { pageIndex, pageSize = 50, count = ids.Count, data });
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });
    }
}
