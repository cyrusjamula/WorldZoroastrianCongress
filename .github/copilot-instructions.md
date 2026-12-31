# Working on the WZC archive

Read [AGENTS.md](../AGENTS.md), [architecture](../docs/architecture.md) and [engineering gates](../docs/engineering.md). Work from a granular GitHub issue in the appropriate milestone. Link its acceptance tracker and identify what can run concurrently. Close only the item delivered by the PR.

- Use C# and the pinned SDK. Use MSTest with TestClass, TestMethod and DataRow. Use Node.js only where useful. No Python or xUnit.
- Preserve the number and meaning of test cases during migrations. Verify locked restore, Release build, formatting, test discovery and the coverage inventory. Explain denominator changes. Keep at least 95% line and branch coverage per module and overall.
- Keep related CodeQL actions pinned together. After a base change or Dependabot refresh, compare the actual final diff, central versions and locks. Retest and obtain independent approval on the current commit. Comments alone do not approve. Verify the target branch after squash.
- Validate raw editions before publication filters. Reject duplicate keys and dangling references. Test hidden ancestors and citations. Refresh the public snapshot only after inspecting its diff. Preserve uncertainty and link-only rights.
- Use OpenTelemetry with fixed operation and outcome values. Never emit raw inputs or IDs. Use Aspire only for local multi-service needs. Never provision infrastructure from a development task.
