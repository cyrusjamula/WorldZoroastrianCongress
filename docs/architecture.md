# Archive architecture

## Implemented in M02

The versioned [catalogue](../archive/congresses.v1.json) is the editorial input. [CongressIndex](../src/Wzc.Foundation/CongressIndex.cs) validates it and builds a public projection in memory. The [snapshot](../archive/public.v1.json) is a checked regression fixture. Edit the catalogue first and verify the snapshot against a fresh projection.

| Boundary | Responsibility | Failure behavior |
| --- | --- | --- |
| Read | Check the English v1 contract, unique keys, stable edition/year pairs, all 13 editions, citations and relationship types | Reject malformed input before filtering |
| Publication | Require eligible sources, publication state and visible parents | Omit ineligible records, dependent details and corrections |
| Search | Match cities and visible detail text case-insensitively | Return no matches for absent terms |
| Evidence | Distinguish claims, summaries, confidence and corrections | Keep gaps explicit. A schedule is evidence of a planned session only |

The repository is public. Keep private material out of Git entirely. Filtering is an editorial safeguard. See the [source and gaps register](../archive/README.md).

## Consumers

M03 uses the public projection for Blazor routes, filters and versioned offline storage. M04 exposes the same snapshot through [five read-only tools](mcp.md) over stateless Streamable HTTP on loopback. Managed Azure hosting remains unverified. Neither consumer should parse the editorial input independently. M05 can research and stage source updates alongside both. M06 verifies the Azure Static Web Apps release and rollback.

Future authenticated storage must remain separate from public artifacts, caches and telemetry. Public browsing and discovery remain anonymous. A2A is conditional on a documented use case.

## Operations

Use OpenTelemetry through the Wzc.Archive ActivitySource and Meter. Record only bounded validation and retrieval operations and outcomes. Never attach search terms, source payloads, identities or exception text. Hosts own SDK registration, sampling and approved export. No remote collector is required for tests.

Use the pinned .NET CLI for the current library and tests. Consider a local Aspire AppHost when the web and API processes need coordinated startup or local trace inspection. Keep the CLI path working independently. Aspire is optional and does not define the Azure deployment.
