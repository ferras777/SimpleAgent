using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using SimpleAgent.Hosting;
using SimpleAgent.Models.Documents;
using SimpleAgent.Models.Tools;
using SimpleAgent.Tools;
using Xunit;
using static SimpleAgent.Tests.ResponseFrames;

namespace SimpleAgent.Tests;

internal static class PageRequests
{
    internal static object PageCall(string id, string find) =>
        Call(id, ToolNames.READ_WEB_PAGE, JsonSerializer.Serialize(new { url = _pageUrl.AbsoluteUri, find }));

    internal static readonly Uri _pageUrl = new("https://example.org/start");
}
