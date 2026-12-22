using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FlagForge.Application.Contracts;

namespace FlagForge.IntegrationTests;

public sealed class ApiIntegrationTests : IClassFixture<FlagForgeApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly FlagForgeApiFactory _factory;

    public ApiIntegrationTests(FlagForgeApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Health_IsAnonymousAndOk()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("ok", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Metrics_ReturnsPrometheusAndJson()
    {
        var client = _factory.CreateClient();
        var prometheus = await client.GetAsync("/metrics");
        Assert.Equal(HttpStatusCode.OK, prometheus.StatusCode);
        var text = await prometheus.Content.ReadAsStringAsync();
        Assert.Contains("flagforge_evaluations_total", text, StringComparison.Ordinal);

        var json = await client.GetAsync("/metrics?format=json");
        Assert.Equal(HttpStatusCode.OK, json.StatusCode);
        var payload = await json.Content.ReadAsStringAsync();
        Assert.Contains("evaluationsTotal", payload, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Flags_RequireAdminKey()
    {
        var client = _factory.CreateClient();
        var unauthorized = await client.GetAsync("/api/flags");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        client.DefaultRequestHeaders.Add("X-Api-Key", FlagForgeApiFactory.SdkKey);
        var forbidden = await client.GetAsync("/api/flags");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task CreateListGetUpdateEvaluatePromoteKillSwitchAndAudit_FullFlow()
    {
        var admin = AdminClient();
        var sdk = SdkClient();
        var key = UniqueKey("flow");

        var created = await admin.PostAsJsonAsync("/api/flags", new CreateFlagRequest
        {
            Key = key,
            Name = "Flow Flag",
            Description = "integration"
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var list = await admin.GetFromJsonAsync<List<FlagDto>>("/api/flags", JsonOptions);
        Assert.Contains(list!, f => f.Key == key);

        var fetched = await admin.GetFromJsonAsync<FlagDto>($"/api/flags/{key}", JsonOptions);
        Assert.Equal(key, fetched!.Key);
        Assert.Equal(3, fetched.Environments.Count);

        var update = await admin.PutAsJsonAsync($"/api/flags/{key}/environments/dev", new UpdateEnvironmentRequest
        {
            Enabled = true,
            RolloutPercentage = 100,
            DefaultVariant = "control",
            Variants =
            [
                new ExperimentVariantDto { Key = "control", Weight = 50 },
                new ExperimentVariantDto { Key = "treatment", Weight = 50 }
            ],
            TargetingRules =
            [
                new TargetingRuleDto
                {
                    Id = "us-pro",
                    Name = "US pro",
                    Priority = 1,
                    Combinator = "and",
                    Serve = true,
                    Variant = "treatment",
                    Conditions =
                    [
                        new TargetingConditionDto { Attribute = "country", Operator = "eq", Value = "US" },
                        new TargetingConditionDto { Attribute = "plan", Operator = "eq", Value = "pro" }
                    ]
                }
            ]
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var evaluate = await sdk.PostAsJsonAsync("/api/evaluate", new EvaluateRequest
        {
            FlagKey = key,
            Environment = "dev",
            Context = new EvaluationContextDto
            {
                UserId = "user-42",
                Attributes = { ["country"] = "US", ["plan"] = "pro" }
            }
        });
        Assert.Equal(HttpStatusCode.OK, evaluate.StatusCode);
        var evaluation = await evaluate.Content.ReadFromJsonAsync<EvaluationResponse>(JsonOptions);
        Assert.True(evaluation!.Enabled);
        Assert.Equal("treatment", evaluation.Variant);
        Assert.Equal("us-pro", evaluation.RuleId);
        Assert.False(string.IsNullOrWhiteSpace(evaluate.Headers.ETag?.Tag));

        var etag = evaluate.Headers.ETag!.Tag;
        var cachedRequest = new HttpRequestMessage(HttpMethod.Post, "/api/evaluate")
        {
            Content = JsonContent.Create(new EvaluateRequest
            {
                FlagKey = key,
                Environment = "dev",
                Context = new EvaluationContextDto { UserId = "user-42" }
            })
        };
        cachedRequest.Headers.TryAddWithoutValidation("If-None-Match", etag);
        var notModified = await sdk.SendAsync(cachedRequest);
        Assert.Equal(HttpStatusCode.NotModified, notModified.StatusCode);

        var batch = await sdk.PostAsJsonAsync("/api/evaluate/batch", new EvaluateBatchRequest
        {
            Environment = "dev",
            FlagKeys = [key],
            Context = new EvaluationContextDto { UserId = "user-42" }
        });
        Assert.Equal(HttpStatusCode.OK, batch.StatusCode);
        var batchBody = await batch.Content.ReadFromJsonAsync<BatchEvaluationResponse>(JsonOptions);
        Assert.Single(batchBody!.Results);

        var promoted = await admin.PostAsJsonAsync($"/api/flags/{key}/promote", new PromoteRequest
        {
            From = "dev",
            To = "staging"
        });
        Assert.Equal(HttpStatusCode.OK, promoted.StatusCode);
        var promotion = await promoted.Content.ReadFromJsonAsync<PromotionResponse>(JsonOptions);
        Assert.Equal("staging", promotion!.To);
        Assert.NotEmpty(promotion.Diff);

        var stagingEval = await sdk.PostAsJsonAsync("/api/evaluate", new EvaluateRequest
        {
            FlagKey = key,
            Environment = "staging",
            Context = new EvaluationContextDto { UserId = "user-42" }
        });
        var stagingResult = await stagingEval.Content.ReadFromJsonAsync<EvaluationResponse>(JsonOptions);
        Assert.True(stagingResult!.Enabled);

        var killed = await admin.PostAsJsonAsync($"/api/flags/{key}/kill-switch", new KillSwitchRequest
        {
            Enabled = true,
            Reason = "integration-incident"
        });
        Assert.Equal(HttpStatusCode.OK, killed.StatusCode);

        var afterKill = await sdk.PostAsJsonAsync("/api/evaluate", new EvaluateRequest
        {
            FlagKey = key,
            Environment = "staging",
            Context = new EvaluationContextDto { UserId = "user-42" }
        });
        var killedResult = await afterKill.Content.ReadFromJsonAsync<EvaluationResponse>(JsonOptions);
        Assert.False(killedResult!.Enabled);
        Assert.Equal("kill_switch", killedResult.Reason);

        var audit = await admin.GetFromJsonAsync<AuditPage>($"/api/audit?flagKey={key}", JsonOptions);
        Assert.True(audit!.Total >= 4);
        Assert.Contains(audit.Items, i => i.Action == "FlagCreated");
        Assert.Contains(audit.Items, i => i.Action == "KillSwitchActivated");
        Assert.Contains(audit.Items, i => i.Action == "EnvironmentPromoted");
    }

    [Fact]
    public async Task Evaluate_UnknownFlag_ReturnsDisabledNotFoundReason()
    {
        var sdk = SdkClient();
        var response = await sdk.PostAsJsonAsync("/api/evaluate", new EvaluateRequest
        {
            FlagKey = "does-not-exist",
            Environment = "dev",
            Context = new EvaluationContextDto { UserId = "u1" }
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<EvaluationResponse>(JsonOptions);
        Assert.False(body!.Enabled);
        Assert.Equal("flag_not_found", body.Reason);
    }

    [Fact]
    public async Task CreateFlag_InvalidKey_ReturnsProblemDetails()
    {
        var admin = AdminClient();
        var response = await admin.PostAsJsonAsync("/api/flags", new CreateFlagRequest
        {
            Key = "NOPE",
            Name = "Bad"
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetMissingFlag_ReturnsNotFoundProblem()
    {
        var admin = AdminClient();
        var response = await admin.GetAsync("/api/flags/missing-flag");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Promote_SkipEnvironment_ReturnsBadRequest()
    {
        var admin = AdminClient();
        var key = UniqueKey("skip");
        var created = await admin.PostAsJsonAsync("/api/flags", new CreateFlagRequest { Key = key, Name = "Skip" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var response = await admin.PostAsJsonAsync($"/api/flags/{key}/promote", new PromoteRequest
        {
            From = "dev",
            To = "prod"
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Stream_EmitsFlagChangeEvents()
    {
        var admin = AdminClient();
        var sdk = SdkClient();
        var key = UniqueKey("sse");
        await admin.PostAsJsonAsync("/api/flags", new CreateFlagRequest { Key = key, Name = "SSE" });

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var streamResponse = await sdk.GetAsync("/api/stream/dev", HttpCompletionOption.ResponseHeadersRead, cts.Token);
        Assert.Equal(HttpStatusCode.OK, streamResponse.StatusCode);
        Assert.Equal("text/event-stream", streamResponse.Content.Headers.ContentType?.MediaType);

        await using var stream = await streamResponse.Content.ReadAsStreamAsync(cts.Token);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        var subscribed = await ReadUntilAsync(reader, ": subscribed", cts.Token);
        Assert.Contains("subscribed", subscribed, StringComparison.Ordinal);

        var updateTask = admin.PutAsJsonAsync($"/api/flags/{key}/environments/dev", new UpdateEnvironmentRequest
        {
            Enabled = true,
            RolloutPercentage = 100
        }, cts.Token);

        var payload = await ReadUntilAsync(reader, key, cts.Token);
        await updateTask;
        Assert.Contains("flag-changed", payload, StringComparison.Ordinal);
        Assert.Contains(key, payload, StringComparison.Ordinal);
        Assert.Contains("environment_updated", payload, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BatchEvaluate_IfNoneMatch_Returns304()
    {
        var sdk = SdkClient();
        var first = await sdk.PostAsJsonAsync("/api/evaluate/batch", new EvaluateBatchRequest
        {
            Environment = "dev",
            Context = new EvaluationContextDto { UserId = "batch-user" }
        });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var etag = first.Headers.ETag?.Tag;
        Assert.False(string.IsNullOrWhiteSpace(etag));

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/evaluate/batch")
        {
            Content = JsonContent.Create(new EvaluateBatchRequest
            {
                Environment = "dev",
                Context = new EvaluationContextDto { UserId = "batch-user" }
            })
        };
        request.Headers.TryAddWithoutValidation("If-None-Match", etag);
        var second = await sdk.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
    }

    [Fact]
    public async Task SeededDemoFlag_CanBeEvaluated()
    {
        var sdk = SdkClient();
        var response = await sdk.PostAsJsonAsync("/api/evaluate", new EvaluateRequest
        {
            FlagKey = "new-checkout",
            Environment = "dev",
            Context = new EvaluationContextDto { UserId = "demo-user" }
        });
        var body = await response.Content.ReadFromJsonAsync<EvaluationResponse>(JsonOptions);
        Assert.True(body!.Enabled);
    }

    private HttpClient AdminClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", FlagForgeApiFactory.AdminKey);
        client.DefaultRequestHeaders.Add("X-Actor", "integration-admin");
        return client;
    }

    private HttpClient SdkClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", FlagForgeApiFactory.SdkKey);
        return client;
    }

    private static string UniqueKey(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..20];

    private static async Task<string> ReadUntilAsync(StreamReader reader, string token, CancellationToken cancellationToken)
    {
        var buffer = new StringBuilder();
        while (!cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null)
            {
                break;
            }

            buffer.AppendLine(line);
            if (buffer.ToString().Contains(token, StringComparison.Ordinal))
            {
                return buffer.ToString();
            }
        }

        throw new TimeoutException($"Did not observe '{token}' in SSE stream. Received: {buffer}");
    }
}
