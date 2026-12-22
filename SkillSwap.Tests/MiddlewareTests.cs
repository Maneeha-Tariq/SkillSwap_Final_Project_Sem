using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using SkillSwap_Second_delieverable.Middleware;
using Xunit;

namespace SkillSwap.Tests
{
    public class MiddlewareTests
    {
        private static DefaultHttpContext Context(string path, string method = "GET")
        {
            var context = new DefaultHttpContext();
            context.Request.Path = path;
            context.Request.Method = method;
            return context;
        }

        [Fact]
        public async Task SecurityHeaders_AreAdded_AndNextRuns()
        {
            var called = false;
            var middleware = new SecurityHeadersMiddleware(_ => { called = true; return Task.CompletedTask; });
            var context = Context("/");

            await middleware.InvokeAsync(context);

            Assert.True(called);
            Assert.Equal("nosniff", context.Response.Headers["X-Content-Type-Options"]);
            Assert.Equal("SAMEORIGIN", context.Response.Headers["X-Frame-Options"]);
            Assert.Equal("strict-origin-when-cross-origin", context.Response.Headers["Referrer-Policy"]);
        }

        [Fact]
        public async Task RequestLogging_RecordsMethodPathAndStatus()
        {
            var log = new RequestLog();
            var middleware = new RequestLoggingMiddleware(c => { c.Response.StatusCode = 404; return Task.CompletedTask; },
                NullLogger<RequestLoggingMiddleware>.Instance);

            await middleware.InvokeAsync(Context("/Skill/Explore", "POST"), log);

            var entry = Assert.Single(log.Recent());
            Assert.Equal("POST", entry.Method);
            Assert.Equal("/Skill/Explore", entry.Path);
            Assert.Equal(404, entry.Status);
            Assert.Null(entry.User);
        }

        [Theory]
        [InlineData("/css/style.css")]
        [InlineData("/js/site.js")]
        [InlineData("/notificationHub")]
        [InlineData("/health")]
        public async Task RequestLogging_SkipsStaticFilesAndHubs_ButStillCallsNext(string path)
        {
            var log = new RequestLog();
            var called = false;
            var middleware = new RequestLoggingMiddleware(_ => { called = true; return Task.CompletedTask; },
                NullLogger<RequestLoggingMiddleware>.Instance);

            await middleware.InvokeAsync(Context(path), log);

            Assert.True(called);
            Assert.Empty(log.Recent());
        }

        [Fact]
        public async Task RequestLogging_WhenControllerThrows_Logs500AndRethrows()
        {
            var log = new RequestLog();
            var middleware = new RequestLoggingMiddleware(_ => throw new InvalidOperationException("boom"),
                NullLogger<RequestLoggingMiddleware>.Instance);

            await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(Context("/Home/Index"), log));

            Assert.Equal(500, Assert.Single(log.Recent()).Status);
        }

        [Fact]
        public void RequestLog_KeepsOnlyTheLatest100_NewestFirst()
        {
            var log = new RequestLog();
            for (var i = 1; i <= 120; i++)
                log.Add(new RequestLogEntry(DateTime.UtcNow, "GET", $"/p{i}", 200, 1, null));

            var recent = log.Recent();

            Assert.Equal(100, recent.Count);
            Assert.Equal("/p120", recent[0].Path);
            Assert.Equal("/p21", recent[^1].Path);
        }
    }
}
