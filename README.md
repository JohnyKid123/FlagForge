# FlagForge

Production-grade, multi-environment **feature flag and progressive rollout engine** built with **.NET 10 / C# / ASP.NET Core / EF Core**.

FlagForge evaluates flags per environment (`dev`, `staging`, `prod`) with deterministic percentage rollouts, attribute targeting, sticky weighted A/B variants, kill switches, immutable audit history, ETag caching, and Server-Sent Events for live SDK updates.

## Architecture

```mermaid
flowchart LR
    SDK[SDK / Client] -->|POST /api/evaluate| API[FlagForge.Api]
    Admin[Admin / CI] -->|CRUD + promote| API
    API --> APP[FlagForge.Application]
    APP --> DOM[FlagForge.Domain]
    APP --> CACHE[In-memory ETag cache]
    APP --> INF[FlagForge.Infrastructure]
    INF --> DB[(SQLite or PostgreSQL)]
    INF --> SSE[Channel SSE broadcaster]
    INF --> METRICS[Prometheus / JSON metrics]
    API -->|GET /api/stream/env| SDK
```

| Layer | Responsibility |
| --- | --- |
| `FlagForge.Domain` | Flag aggregate, targeting operators, MurmurHash3 / SHA-256 bucketing, variant assignment, evaluation, validation |
| `FlagForge.Application` | Use cases: evaluate, batch evaluate, promote, audit, cache invalidation |
| `FlagForge.Infrastructure` | EF Core storage, API key hashing, SSE `Channel<FlagChangeEvent>`, metrics |
| `FlagForge.Api` | HTTP API, OpenAPI/Swagger, ProblemDetails, API key auth |

## Quickstart

Requirements: [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet restore FlagForge.sln
dotnet build FlagForge.sln --warnaserror
dotnet test FlagForge.sln
dotnet run --project src/FlagForge.Api
```

The API listens on `http://localhost:5080`. Swagger UI is at `/swagger`.

Default local keys (change these outside development):

| Kind | Header | Value |
| --- | --- | --- |
| Admin | `X-Api-Key` | `ff_admin_local_dev_key_change_me` |
| SDK | `X-Api-Key` | `ff_sdk_local_dev_key_change_me` |

SQLite is the zero-config default (`flagforge.db`). PostgreSQL is selected when `Database:Provider=PostgreSQL` or the connection string contains `Host=`.

### Docker Compose (PostgreSQL + API)

```bash
docker compose up --build
```

API: `http://localhost:5080`.

## Curl walkthrough

```bash
ADMIN=ff_admin_local_dev_key_change_me
SDK=ff_sdk_local_dev_key_change_me
BASE=http://localhost:5080

# Create a flag (all three environments start disabled)
curl -sS -X POST "$BASE/api/flags" \
  -H "X-Api-Key: $ADMIN" -H "Content-Type: application/json" \
  -d '{"key":"checkout-v2","name":"Checkout V2","description":"Progressive checkout rollout"}'

# Enable a 25% rollout in dev with an A/B split
curl -sS -X PUT "$BASE/api/flags/checkout-v2/environments/dev" \
  -H "X-Api-Key: $ADMIN" -H "Content-Type: application/json" \
  -d '{
    "enabled": true,
    "rolloutPercentage": 25,
    "defaultVariant": "control",
    "variants": [
      { "key": "control", "weight": 50 },
      { "key": "treatment", "weight": 50 }
    ],
    "targetingRules": [
      {
        "id": "internal-users",
        "name": "Internal users",
        "priority": 1,
        "combinator": "and",
        "serve": true,
        "variant": "treatment",
        "conditions": [
          { "attribute": "email", "operator": "contains", "value": "@flagforge.local" }
        ]
      }
    ]
  }'

# Evaluate for one user
curl -sS -D - -X POST "$BASE/api/evaluate" \
  -H "X-Api-Key: $SDK" -H "Content-Type: application/json" \
  -d '{"flagKey":"checkout-v2","environment":"dev","context":{"userId":"user-42","attributes":{"email":"alex@flagforge.local","appVersion":"2.4.1"}}}'

# Re-evaluate with the returned ETag to receive 304 when nothing changed
curl -sS -o /dev/null -w "%{http_code}\n" -X POST "$BASE/api/evaluate" \
  -H "X-Api-Key: $SDK" -H "If-None-Match: \"<etag>\"" -H "Content-Type: application/json" \
  -d '{"flagKey":"checkout-v2","environment":"dev","context":{"userId":"user-42"}}'

# Promote dev -> staging (snapshot diff is returned and audited)
curl -sS -X POST "$BASE/api/flags/checkout-v2/promote" \
  -H "X-Api-Key: $ADMIN" -H "Content-Type: application/json" \
  -d '{"from":"dev","to":"staging"}'

# Kill switch overrides every environment
curl -sS -X POST "$BASE/api/flags/checkout-v2/kill-switch" \
  -H "X-Api-Key: $ADMIN" -H "Content-Type: application/json" \
  -d '{"enabled":true,"reason":"checkout-incident-1842"}'

# Live change stream
curl -N "$BASE/api/stream/dev?apiKey=$SDK"

# Audit log, health, metrics
curl -sS "$BASE/api/audit?flagKey=checkout-v2" -H "X-Api-Key: $ADMIN"
curl -sS "$BASE/health"
curl -sS "$BASE/metrics"
curl -sS "$BASE/metrics?format=json"
```

## HTTP API

| Method | Path | Auth | Purpose |
| --- | --- | --- | --- |
| `POST` | `/api/flags` | Admin | Create a flag |
| `GET` | `/api/flags` | Admin | List flags |
| `GET` | `/api/flags/{key}` | Admin | Get one flag |
| `PUT` | `/api/flags/{key}/environments/{env}` | Admin | Replace environment config |
| `POST` | `/api/flags/{key}/kill-switch` | Admin | Activate or clear the kill switch |
| `POST` | `/api/flags/{key}/promote` | Admin | Promote `dev -> staging` or `staging -> prod` |
| `POST` | `/api/evaluate` | SDK or Admin | Evaluate one flag (`ETag` / `If-None-Match`) |
| `POST` | `/api/evaluate/batch` | SDK or Admin | Evaluate many flags |
| `GET` | `/api/stream/{env}` | SDK or Admin | SSE flag-change stream |
| `GET` | `/api/audit` | Admin | Filterable immutable audit log |
| `GET` | `/health` | Anonymous | Liveness |
| `GET` | `/metrics` | Anonymous | Prometheus text, or JSON with `?format=json` |

Evaluation responses always include `{ enabled, variant, reason, ruleId, version }`.

## Design decisions

### Deterministic bucketing

Rollout membership is derived from MurmurHash3 of `flagKey:userId` mapped onto 10,000 slots. The same user always lands in the same bucket for a given flag, so a 10% rollout stays sticky as the percentage increases. SHA-256 bucketing is available as an alternative hasher. Missing `userId` values use the stable key `anonymous`.

### Sticky weighted variants

Variant assignment hashes `flagKey:userId:variant` independently of the rollout hash, then walks cumulative weights. Weights must sum to 100. A targeting rule may pin a specific variant.

### Targeting rules

Rules are evaluated in ascending `priority`. Each rule combines conditions with `and` or `or`. Supported operators: `eq`, `neq`, `in`, `contains`, `gt`, `lt`, `semver_gte`, `semver_lt`. The first matching rule wins and may serve or exclude the user.

### Kill switch precedence

Evaluation order:

1. Flag missing
2. **Kill switch** (always disables the flag in every environment)
3. Environment disabled
4. Targeting rules
5. Percentage rollout
6. Default enabled + variant assignment

### Environment promotion

Promotion is strictly sequential: `dev -> staging -> prod`. The source environment snapshot is copied onto the target, a field-level diff is returned, the flag version is incremented, caches are invalidated, SSE subscribers are notified, and an immutable audit entry is appended.

### ETag caching

Each environment has an in-memory snapshot keyed by flag versions and kill-switch state. Evaluate endpoints emit `ETag`. Clients that send a matching `If-None-Match` receive `304 Not Modified`. Any mutation invalidates the affected environment cache.

### Audit trail

Audit rows are append-only. EF Core `SaveChanges` rejects updates and deletes of `ImmutableAuditEntry`. Each management mutation stores actor, action, before/after JSON, and diff.

### API keys

SDK keys use the `ff_sdk_...` prefix. Secrets are stored as SHA-256 hashes; plaintext is shown only at creation or local seed time.

## Tests

```bash
dotnet test FlagForge.sln
```

The suite covers deterministic bucketing distribution, targeting operators (including semver), weighted variants, kill-switch precedence, promotion rules, audit immutability, ETag 304 responses, SSE streaming, and full HTTP flows.

## CI

`.github/workflows/ci.yml` restores, builds with `-warnaserror`, and runs tests on every pull request to `main`.
