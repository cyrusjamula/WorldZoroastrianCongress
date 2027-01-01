# World Zoroastrian Congress — Digital Archive

**Preserve the history. Connect the community. Make knowledge accessible.**

An independent, open knowledge archive for the World Zoroastrian Congress (WZC), designed to collect, organise and link historical congress programmes, sessions, speakers, recordings, presentations, research, resolutions and related resources from 1960 onward.

> **Project status: M01 accepted. M02 archive model and 13-edition seed merged.** Explore the [13 congresses and research gaps](archive/README.md). Track [engineering acceptance](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/1) and [archive validation](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/2). The [M03 public PWA](web/README.md) is available for local testing. The hosted MCP service, authentication, production deployment and SoftwareFactory activation are not implemented or verified. This is an independent community-history project, not an official representation of WZC.

## Vision

Give Zoroastrians, researchers and the wider public a permanent, accessible way to discover the history and learning of every World Zoroastrian Congress. People and AI assistants should access the same source-attributed public knowledge, with clear distinctions between primary evidence, editorial summaries, uncertain facts and missing records.

- Browse congresses, sessions, speakers, topics and organizations.
- Search programmes, video references, transcripts where authorized, presentations, proceedings and Q&A.
- Preserve research, demographic studies and community resolutions, with provenance and correction history.
- Install the mobile-friendly progressive web application (PWA) and access selected public information offline.
- Access public information without an account, through the website and a read-only Model Context Protocol (MCP) integration.
- Later, enable optional authenticated contributions, moderation and personal features; explore Agent2Agent (A2A) only when a justified use case emerges.

## Architecture and technology

| Component | Planned approach |
| --- | --- |
| Application | C# and .NET-first shared domain and query model |
| Web and PWA | Blazor WebAssembly, responsive and accessible; evaluate static prerender for discovery |
| Hosting | Azure Static Web Apps, Free tier first |
| Public data | Version-controlled Markdown/JSON, validated schemas and deterministic search |
| API | Managed Azure Functions using a supported .NET isolated runtime where compatible |
| AI interoperability | Official C# MCP SDK, read-only stateless Streamable HTTP; verify hosting/client compatibility before release |
| Authentication | Anonymous public access in MVP; later optional provider-neutral OIDC and role-based editing |
| Observability | OpenTelemetry, content-free telemetry and bounded retention |
| Delivery | GitHub Issues, milestones, Actions, protected-main exact-head review and reproducible release artifacts |

No database, hosted AI inference, paid service, custom domain or user sign-in is needed for the initial public corpus. Azure SWA's managed API runtime and request constraints require an explicit MCP spike. A separate host or new paid service is not authorized by this design.

## Project plan

[GitHub milestones](https://github.com/cyrusjamula/WorldZoroastrianCongress/milestones) and [open issues](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues?q=is%3Aissue+is%3Aopen) are the authoritative work tracker. Each milestone links to its acceptance tracker. Choose a specific work item before opening a PR. See the [architecture](docs/architecture.md) and [delivery plan](docs/PLAN.md).

| Milestone | Priority | Acceptance | Work items |
| --- | --- | --- | --- |
| [M01 — Engineering foundation](https://github.com/cyrusjamula/WorldZoroastrianCongress/milestone/1) | P1 | [#1](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/1) | Accepted |
| [M02 — Archive and data model](https://github.com/cyrusjamula/WorldZoroastrianCongress/milestone/2) | P1 | [#2](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/2) | [#19](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/19), [#20](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/20), [#21](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/21), [#44](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/44) |
| [M03 — Public website and PWA](https://github.com/cyrusjamula/WorldZoroastrianCongress/milestone/3) | P1 | [#3](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/3) | [#22](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/22), [#23](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/23), [#24](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/24), [#25](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/25) |
| [M04 — Public MCP](https://github.com/cyrusjamula/WorldZoroastrianCongress/milestone/4) | P1 | [#4](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/4) | [#26](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/26), [#27](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/27), [#28](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/28) |
| [M05 — Historical research and ingestion](https://github.com/cyrusjamula/WorldZoroastrianCongress/milestone/5) | P1 | [#5](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/5) | [#29](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/29), [#30](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/30), [#31](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/31), [#32](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/32) |
| [M06 — Production readiness](https://github.com/cyrusjamula/WorldZoroastrianCongress/milestone/6) | P1 | [#6](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/6) | [#33](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/33), [#34](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/34), [#35](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/35) |
| [M07 — Contributions and moderation](https://github.com/cyrusjamula/WorldZoroastrianCongress/milestone/7) | P2 | [#7](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/7) | [#36](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/36), [#37](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/37), [#38](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/38) |
| [M08 — Authenticated experience](https://github.com/cyrusjamula/WorldZoroastrianCongress/milestone/8) | P3 | [#8](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/8) | [#39](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/39), [#40](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/40), [#41](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/41) |
| [M09 — A2A interoperability](https://github.com/cyrusjamula/WorldZoroastrianCongress/milestone/9) | P3 | [#9](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/9) | [#42](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/42), [#43](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/43) |

M01–M06 constitute the public MVP; M07–M09 are subsequent capabilities. P0 is reserved for security/production emergencies. Milestone acceptance is tracked on GitHub; M03, M04 and M05 can run in parallel after M02 acceptance. M06 depends on all three.

## Engineering playbook

This repository adopts the Jamula approach: .NET-first and minimal dependency overhead; >=95% line and branch coverage per executable component and aggregate; secure, exact-head CI, independent review, squash integration; OTel; and free-first cloud operations. CI p50 <75s is a measured objective, not a reason to bypass tests. SoftwareFactory onboarding is planned with repository-scoped approval and pinned, disabled-at-rest setup; no live autonomy is implied.

- [Detailed delivery plan](docs/PLAN.md)
- [Initial WZC source register](docs/source-register.md)
- [Repository agent guidance](AGENTS.md)
- [Jamula SoftwareFactory](https://github.com/Jamula/SoftwareFactory)
- [Jamula public feedback guidance](https://github.com/Jamula/.github/blob/main/docs/feedback-guidance.md)

## Source stewardship and contributions

The archive aims to link to trustworthy public sources, acknowledge incomplete historical records, and respect publication rights and privacy. Third-party programmes, media, translations, slides, documents and photographs remain the property of their rights holders. The repository's [Apache-2.0 license](LICENSE) covers project-authored software; it does not grant rights to third-party materials or imply a license to repost them. No private attendee data or restricted Q&A should be submitted to this public repository.

Corrections and publicly shareable source suggestions are welcome through [GitHub Issues](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/new). Please do not include private information, unpublished material, or credentials.

## Getting started

Try the [local read-only MCP endpoint](docs/mcp.md) for public catalogue discovery. Remote hosting remains unverified.

Install the pinned .NET 10 LTS SDK from `global.json`. Use MSTest for tests and OpenTelemetry for traces and metrics. Aspire is optional for local multi-service development. Restore, build and test the solution using [the engineering guide](docs/engineering.md). See [M01 / #1](https://github.com/cyrusjamula/WorldZoroastrianCongress/issues/1) for acceptance evidence. Follow the [browser verification steps](web/README.md) to publish and test locally.
