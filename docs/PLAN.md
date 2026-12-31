# World Zoroastrian Congress archive — delivery plan

M01 is accepted. The M02 archive is merged. GitHub tracks remaining acceptance evidence and dependencies. See the [architecture](architecture.md) and [work items by milestone](../README.md#project-plan).

## Purpose and scope

Preserve and make discoverable the history of all World Zoroastrian Congresses, initially 1960–2026 and future events. This independent project is a catalogue and research archive, not an official congress representation. Prioritize primary/official records; acknowledge gaps. Public reading is anonymous by design. No user data, sign-in, hosted AI inference, payments, or contribution automation required for MVP.

User outcomes: discover congresses by year/location/theme; find sessions/speakers/resources; follow linked programmes, recordings, presentations, proceedings, resolutions, and research; understand source provenance; allow AI assistants to find and cite the same published material. Future authenticated editors and member experiences must not compromise anonymous reading.

## Design and boundaries

- Frontend: .NET-first Blazor WebAssembly PWA; mobile-first responsive, accessible, shareable stable routes. Evaluate prerender/static SEO, initial payload, cold/offline behavior and physical-device installation. Selected public records may be cached, never private/auth data. Offline state and revalidation explicit.
- Hosting: Azure Static Web Apps Free first, managed HTTP Azure Functions with supported isolated .NET runtime if validated. Prefer shared C# domain/query implementation; use the pinned .NET 10 SDK and validate runtime support for each host. No new paid service or production resource before owner approval.
- Public content: GitHub-versioned Markdown/JSON; deterministic build-time schema validation and search index. Keep stable IDs, structured entities and content revisions separate from UI. Prefer source links over redistributed third-party media. Use public-source facts and original summaries with provenance.
- Suggested solution layout (adjust with ADRs, avoid empty ceremony): `src/Wzc.Domain/`, `src/Wzc.Application/`, `src/Wzc.Infrastructure/`, `src/Wzc.Web/`, `src/Wzc.Api/`, `src/Wzc.Mcp/`, `tests/`, `content/congresses/`, `content/sources/`, `docs/`. Use .NET whenever supported; minimal web JS for browser-only functionality.
- Expose public JSON/API and MCP from the same validated published projection. Provide stable canonical resource URLs, source attribution, dates/uncertainty, deterministic search and pagination. Never serve draft, authenticated, internal or private data via public endpoint, PWA cache or AI tool.
- Protocol: official C# MCP SDK and stateless Streamable HTTP first. Candidate tool set: list_congresses, search_archive, get_congress, get_session, get_resource; no write tools, no arbitrary URL fetch, no hosted LLM required. Verify actual client interoperability, request/response header and method handling, session requirements, finite response, payload/timeout/rate caps, Origin and abuse controls. Local stdio or static JSON is a fallback, not evidence of remote MCP. A2A deferred until concrete use case.
- Managed SWA API constraints: /api route prefix, HTTP only, a 45-second request limit, managed function runtime support differs from full Functions; bring-your-own linked API requires Standard plan. Run a compatibility spike before committing to production transport. If not compatible, document tradeoffs and request authorization before any separate or paid host; avoid protocol workarounds that misrepresent compatibility.
- Authentication: deferred. OIDC and role-based permissions, protected data store and separate private application routes; anonymous public access remains. No auth provider or credential configuration until approved.
- No domain mapping or integration into JamulaWebsites presumed. Decide hostname/branding during M06, with clear independent/non-official identity.

## Knowledge model

| Entity | Minimum information |
| --- | --- |
| Congress | Stable ID, sequence, date precision, location, venue, theme, organizer, primary source |
| Session | Congress ID, title, date/time where known, participants, topics, source |
| Speaker | Stable ID, sourced display name and approved public bio; no private contact data |
| Resource | Title, type, source URL, publisher, related IDs, dates, link/access status, rights/license |
| Question/Answer | Session, attribution/publication permission, review status, source, summary distinct from verbatim |
| Resolution/Commitment | Congress/session, documented outcome, follow-up status and evidence |
| Source/Claim | Source, retrieval date, exact source locator where appropriate, status, confidence, licensing/permission, corrections |

Every published item has provenance; use explicit unknown values; never backfill a missing fact as truth. Mark unverified playback, dead links, rights-pending and disputed details. For authenticated event content (such as Whova), private notes, photos and attendee Q&A: ingest only with lawful authorized access and specific publication rights; private intake is external to this public repository. No raw personal submissions or private Q&A in git. Source text/slide/media republication requires rights review. Prefer publisher links; honor takedown and correction requests.

## Milestone sequence

| Milestone | Priority | Dependency / entry | Tracking / exit outcome |
| --- | --- | --- | --- |
| [M01 Engineering foundation](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/1) | P1 | Owner-reviewed plan | Reproducible .NET build, security, coverage, independent review and release controls |
| [M02 Archive and data model](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/2) | P1 | M01 baseline | All 13 congresses seeded with validated source metadata, gaps and shared retrieval |
| [M03 Public website and PWA](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/3) | P1 | M01–M02 | Searchable mobile archive, deep links, install/offline/accessibility evidence |
| [M04 Public MCP](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/4) | P1 | M01–M02 | Read-only anonymous protocol, actual client and hosting proof |
| [M05 Historical research and ingestion](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/5) | P1 | M02 | Rights-aware capture, dedupe, links and documented gaps |
| [M06 Production readiness](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/6) | P1 | M01–M05 implementation | Approved Azure release, security, rollback, monitoring and live smoke evidence |
| [M07 Contributions and moderation](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/7) | P2 | Public MVP | Explicitly consented suggestions and editorial acceptance, no auto publication |
| [M08 Authenticated experience](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/8) | P3 | Approved identity/data policy; public MVP | OIDC/roles, private data isolation, anonymous regression |
| [M09 A2A interoperability](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/9) | P3 | M04/M06 + justified use case | Evidence-based go/no-go; verified client if implemented |

MVP is M01–M06. M03–M05 can proceed in separate lanes once dependencies exist. Each milestone groups independently verifiable work items. Keep the original issue as the acceptance checklist. Assign each item a scope, dependency, owner and testable result. Link evidence back to it. P0 reserved for security/production emergencies. Dates and effort are TBD until evidence and scope exist.

## Engineering and governance

Apply the Jamula repository playbook even though this repo lives in a personal account. Adopt [SoftwareFactory engineering standards](https://github.com/Jamula/SoftwareFactory/blob/main/docs/engineering-standards.md), [consumer onboarding](https://github.com/Jamula/SoftwareFactory/blob/main/docs/onboarding.md) and [public feedback guidance](https://github.com/Jamula/.github/blob/main/docs/feedback-guidance.md).
- Pinned supported SDK and dependencies, nullable C#, analyzers and warnings as errors; use .NET first, avoid unnecessary package/framework complexity.
- Target >=95% line and >=95% branch coverage per executable component and aggregate. Enforce real exact-head instrumented reports, negative paths, reproducible build/tests, CodeQL/dependency/secret scanning where available. Stricter effective policies always win. CI p50 <75s is a measured objective, not a gate waiver.
- Small isolated PRs; single integration owner, independent exact-head review, no bypass, squash integration into protected main, verified checks and post-merge validation. Review proposed repo controls separately; do not imply enforcement until proven.
- Use MSTest on the pinned .NET SDK. Preserve discovery counts and per-module coverage during dependency updates. Aspire is optional for local orchestration of the web and API when needed.
- OpenTelemetry traces/metrics/logs with content-free minimum data, correlation and bounded retention; no private user data, secrets, raw prompts or cross-repo export. No added recurring cost without approval; unknown usage/capacity blocks optional autonomous or paid operations.
- Plan SoftwareFactory enrollment as disabled-at-rest, pinned, independent repo-owned workflows only after verification; no live go, dispatch, autonomous merge, consumer telemetry export or billing changes without explicit repo-scoped authorization and established upstream readiness. Existing issue/PR tracker remains authoritative.
- Release 0.1.0 pre-MVP; build/test/review/merge/deploy/accept separated. GitHub Actions with immutable pinned actions, least privileges, trusted release artifact and rollback. Owner-approved Azure release, no forced deployment or DNS changes.

## Initial research and evidence

See [source register](source-register.md), a discovery snapshot, not a completeness or permission guarantee.

Technical references: [Azure SWA APIs and limits](https://learn.microsoft.com/azure/static-web-apps/apis-overview), [C# MCP SDK transports](https://github.com/modelcontextprotocol/csharp-sdk/blob/main/docs/concepts/transports/transports.md).

## Open decisions

1. Exact public hostname / relation to jamula.net and non-official branding.
2. Supported SWA managed runtime and real MCP compatibility; fallback only after budget/security decision.
3. Editorial approval, source ownership/permissions, takedown/correction and private intake.
4. Future OIDC providers, persistence, contribution permissions and A2A use case.
5. Review and activate repo protections/CI/onboarding as evidence permits.
