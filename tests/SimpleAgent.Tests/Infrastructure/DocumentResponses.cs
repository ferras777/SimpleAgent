using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using SimpleAgent.Hosting;
using SimpleAgent.Models.Runs;
using SimpleAgent.Models.Tools;
using SimpleAgent.Tools;
using Xunit;

namespace SimpleAgent.Tests;

internal static class DocumentResponses
{
    internal static HttpResponseMessage Body(byte[] bytes, string mediaType)
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
    }

    internal static HttpResponseMessage Redirect(string target) => new(HttpStatusCode.Redirect)
    {
        Headers = { Location = new Uri(target, UriKind.RelativeOrAbsolute) }
    };
}
