using System.Net;
using System.Text;

namespace GitLab.Client.AotHarness;

internal sealed class ProbePrimaryHandler : HttpMessageHandler
{
    private static int _restAttemptCount;

    public static int RestAttemptCount => Volatile.Read(ref _restAttemptCount);

    public static void ResetCounters()
    {
        Interlocked.Exchange(ref _restAttemptCount, 0);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.Headers.Contains("PRIVATE-TOKEN") is false
            && request.Headers.Authorization is null
            && request.Headers.Contains("JOB-TOKEN") is false)
        {
            throw new InvalidOperationException("Authentication handler did not stamp credentials.");
        }

        string path = request.RequestUri?.AbsolutePath ?? string.Empty;
        if (request.Method == HttpMethod.Get && path.Contains("/projects/", StringComparison.Ordinal))
        {
            int attempt = Interlocked.Increment(ref _restAttemptCount);
            if (attempt == 1)
            {
                HttpResponseMessage transient = new(HttpStatusCode.ServiceUnavailable)
                {
                    Content = new StringContent("""{ "message": "retry" }""", Encoding.UTF8, "application/json"),
                    RequestMessage = request
                };
                transient.Headers.TryAddWithoutValidation("Retry-After", "0");
                transient.Headers.TryAddWithoutValidation("RateLimit-Limit", "600");
                transient.Headers.TryAddWithoutValidation("RateLimit-Remaining", "7");
                return Task.FromResult(transient);
            }

            HttpResponseMessage success = new(HttpStatusCode.OK)
            {
                Content = new StringContent("""{ "value": "ok" }""", Encoding.UTF8, "application/json"),
                RequestMessage = request
            };
            success.Headers.TryAddWithoutValidation("RateLimit-Limit", "600");
            success.Headers.TryAddWithoutValidation("RateLimit-Remaining", "6");
            return Task.FromResult(success);
        }

        if (request.Method == HttpMethod.Post && path.EndsWith("/api/graphql", StringComparison.Ordinal))
        {
            HttpResponseMessage success = new(HttpStatusCode.OK)
            {
                Content = new StringContent("""{ "data": { "project": { "name": "GraphQL probe" } } }""",
                    Encoding.UTF8, "application/json"),
                RequestMessage = request
            };
            success.Headers.TryAddWithoutValidation("RateLimit-Limit", "600");
            success.Headers.TryAddWithoutValidation("RateLimit-Remaining", "5");
            return Task.FromResult(success);
        }

        HttpResponseMessage fallback = new(HttpStatusCode.NotFound)
        {
            Content = new StringContent("""{ "message": "not found" }""", Encoding.UTF8, "application/json"),
            RequestMessage = request
        };
        return Task.FromResult(fallback);
    }
}