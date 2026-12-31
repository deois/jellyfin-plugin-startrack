using System.IO;
using System.Text;
using System.Threading.Tasks;
using Jellyfin.Plugin.InternalRating;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace InternalRatingSystem.Tests
{
    public class ScriptInjectionCacheTests
    {
        // A browser holding the pre-install page revalidates it; a 304 would leave it without the widget.
        [Fact]
        public async Task CachedIndexStillGetsTheWidget()
        {
            var ctx = new DefaultHttpContext();
            ctx.Request.Path = "/web/";
            ctx.Request.Headers["If-None-Match"] = "\"1\"";
            ctx.Request.Headers["If-Modified-Since"] = "Mon, 05 Oct 2026 22:53:30 GMT";
            var body = new MemoryStream();
            ctx.Response.Body = body;

            var middleware = new ScriptInjectionMiddleware(async c =>
            {
                if (c.Request.Headers.ContainsKey("If-None-Match") || c.Request.Headers.ContainsKey("If-Modified-Since"))
                {
                    c.Response.StatusCode = 304;
                    return;
                }
                c.Response.ContentType = "text/html";
                await c.Response.WriteAsync("<html><body></body></html>");
            }, NullLogger<ScriptInjectionMiddleware>.Instance);
            await middleware.InvokeAsync(ctx);

            Assert.Equal(200, ctx.Response.StatusCode);
            Assert.Contains("/Plugins/StarTrack/Widget", Encoding.UTF8.GetString(body.ToArray()));
        }
    }
}
