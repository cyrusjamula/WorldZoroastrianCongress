# Engineering guide

Candidate baseline version 0.1.0. Delivery is not accepted until exact-head CI, review and protected-main evidence are recorded on [#1](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/1).

## Runtime and local development

Use MSTest for all .NET tests. Keep the framework and adapter versions aligned. Check discovery counts and coverage after package changes. Aspire is optional for coordinating local web and API processes. See [architecture](architecture.md).

Pin .NET SDK **10.0.405** (.NET 10 LTS, December 2026 security servicing) and target net10.0. [Microsoft's download page](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) lists this SDK. [SWA's documented managed API runtime](https://learn.microsoft.com/en-us/azure/static-web-apps/languages-runtimes) supports .NET 10 isolated, not .NET 11; use one supported baseline rather than split SDK/runtime prematurely. Re-evaluate M04/M06; this is not proof of live hosting.

From the repository root, install the pinned SDK. Run:

```sh
dotnet --version
dotnet restore WorldZoroastrianCongress.slnx --locked-mode
dotnet build WorldZoroastrianCongress.slnx -c Release --no-restore
dotnet format WorldZoroastrianCongress.slnx --verify-no-changes --no-restore
dotnet test WorldZoroastrianCongress.slnx -c Release --no-build --no-restore -p:CollectCoverage=true -p:CoverletOutput="$PWD/artifacts/coverage/" -p:CoverletOutputFormat=json -p:Threshold=95 -p:ThresholdStat=minimum
dotnet run --project src/Wzc.CoverageGate -c Release --no-build --no-restore -- "$PWD" artifacts/coverage/coverage.json
```

Use a clean checkout and a fresh report directory; never reuse stale output. Coverage checks exact module/source inventory, integer ratios per component and weighted totals, rejecting missing and branchless reports. No blanket production source exclusions: every inventoried source document must have measured lines. The C# coverage gate itself is instrumented and must independently pass both floors. Coverlet also gates individual assemblies. Update the gate explicitly for additional project kinds (Razor-generated source, multi-targeting, multiple test suites or branchless libraries); do not fabricate denominators. NuGet is restricted to nuget.org, centrally pinned exact direct versions, and transitive auditing. Direct and transitive lockfiles were generated in hosted [CI run 2](https://github.com/cyrusjamula/WorldZoroastrianCongress/actions/runs/52947580911); review changes and run locked restore. Never author guessed hashes.

The bootstrap hosted build exposed SDK Source Link's rejection of this repository's SHA-256 (64-character) object IDs. Only Source Link URL generation is disabled; deterministic compilation, portable debug information, analyzers, coverage and exact full Git SHA evidence remain enabled. Re-enable Source Link after verified SDK compatibility; never truncate a commit ID or claim PDB source URLs exist.

## Solution boundaries

- Wzc.Foundation: archive validation, public projection, search and OpenTelemetry instruments.
- Wzc.CoverageGate: .NET-only fail-closed source inventory, coverage and CLI; measured by the same Coverlet run as the foundation.
- Wzc.Foundation.Tests: emitted spans, bounded metrics, missing listener, invalid operation and coverage gate boundary/CLI negative tests.
- Wzc.Web consumes the public projection. The gate inventories .cs and .razor files in web and src. Only generated System.Text.Json serializer boilerplate under obj is excluded from test instrumentation. MSTest and bUnit exercise the Razor component. Playwright checks browser startup, navigation and the offline worker. API/MCP is planned for M04.

## Observability

Use ActivitySource and Meter named Wzc.Archive (OpenTelemetry-compatible BCL primitives); operation and outcome tags are enum/boolean-derived fixed values. No exporter, source text, prompts, attendee identities, URLs, tokens or request contents. When a host exists, integrate pinned OTel SDK locally, correlate structured logs via W3C activity trace/span IDs, measure latency/errors with bounded cardinality, expose health/version and document retention. Remote telemetry requires separate approval.

## CI, release and governance

Verify four GitHub Actions jobs in CI. These are `build-test` (exact PR head, Release, tests, coverage inventory/negative fixtures, format and NuGet audit), `secret-scan`, `codeql` and `rehearse` (download the verified-site artifact, check its revision and SHA-256, unpack it, compare recovery files and reject tampering). Separately verify the `CodeQL` analysis result published by `github-advanced-security`. It is a separate check run from the workflow job, not a fifth Actions job. Actions pinned by immutable commit; no checkout credential persistence. Gitleaks CLI is pinned by release SHA-256 and scans full candidate ancestry on PR, push and merge-group events. CodeQL analyzes integration revision and main; build records the exact source SHA. [Post-merge run for #56](https://github.com/cyrusjamula/WorldZoroastrianCongress/actions/runs/53285497188) passed all four jobs. The owner authorized the Free Azure default origin for the first static release (#35). CI renders https://nice-flower-003746710.4.azurestaticapps.net for canonical links and tests the extracted site on loopback. A passing rehearsal does not establish a live release. Verify effective protected-main settings (strict required checks, independent approval, dismiss stale reviews, resolved threads, no bypass/force/delete, squash only) and latest base/head before integration. The owner has authorized independent GitHub Copilot approving reviews; require an actual APPROVED review of the current head and all finding dispositions, never self-approval or a comment-only review. Owner review is required for changes to protection and security controls. Never merge before all required checks and review are verified.

CI timing target: p50 below 75s for valid full validation runs; record a cohort, not an invented median from one run. Do not skip tests for speed. Release build is deterministic by configuration; compare repeat builds with pinned dependencies for stronger byte-level proof. Rollback: close unmerged PR or revert squash commit via a new reviewed PR with all checks; no force push. The M02 catalogue is versioned in Git. Production release remains gated by M06.

## SoftwareFactory

Read [consumer onboarding](https://github.com/Jamula/SoftwareFactory/blob/main/docs/onboarding.md) and [engineering standards](https://github.com/Jamula/SoftwareFactory/blob/main/docs/engineering-standards.md). Upstream M01 live acceptance and billing hard-stop proofs are prerequisites. No reusable caller, scheduled dispatch, credential, cross-repository telemetry or live activation installed or authorized. Before any enrollment, select a reviewed immutable 40-hex upstream commit pin, verify its internal ref, repository-scoped owner go, included capacity / $0 hard stops, independent review and kill switch. Missing evidence denies activation; no automatic fallback. Disabled at rest by absence of callers.

## Acceptance

Record head, run URLs, measured counts, security results, negative tests, review and settings evidence on #1. For subsequent work, link each PR to its own issue and record milestone acceptance separately.
