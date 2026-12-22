using System.Diagnostics;

namespace SkillSwap_Second_delieverable.Middleware
{
    // Runs before every controller action: starts a timer, lets the rest of the pipeline run,
    // then logs the method, path, status code and time taken, and adds an X-Response-Time-ms header.
    public class RequestLoggingMiddleware
    {
        private static readonly string[] Ignored = { "/css", "/js", "/lib", "/images", "/favicon", "/notificationHub", "/hubs", "/health" };

        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
            => (_next, _logger) = (next, logger);

        public static bool ShouldLog(PathString path) =>
            !Ignored.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));

        public async Task InvokeAsync(HttpContext context, IRequestLog log)
        {
            if (!ShouldLog(context.Request.Path)) { await _next(context); return; }

            var timer = Stopwatch.StartNew();
            context.Response.OnStarting(() =>
            {
                context.Response.Headers["X-Response-Time-ms"] = timer.ElapsedMilliseconds.ToString();
                return Task.CompletedTask;
            });

            var status = StatusCodes.Status500InternalServerError; // stays 500 if the request throws
            try
            {
                await _next(context);
                status = context.Response.StatusCode;
            }
            finally
            {
                timer.Stop();
                var user = context.User.Identity?.IsAuthenticated == true ? context.User.Identity.Name : null;
                log.Add(new RequestLogEntry(DateTime.UtcNow, context.Request.Method, context.Request.Path.Value ?? "/", status, timer.ElapsedMilliseconds, user));
                _logger.LogInformation("{Method} {Path} -> {Status} in {Ms} ms", context.Request.Method, context.Request.Path, status, timer.ElapsedMilliseconds);
            }
        }
    }
}
