# Reviewing community sources

Preparation for #38. The public intake service is disabled. Use only synthetic examples until the public MVP is accepted. A GitHub issue is public and does not authorize republication.

## Triage

1. Screen for personal details, attendee-only material, secrets and restricted links before quoting or following a submission. If present, stop reviewing immediately. Do not reply, quote, download or forward the material. The repository owner or an authorized moderator should open a private ticket at [GitHub Support](https://support.github.com/contact) requesting removal of sensitive public content and any retained revisions. Supply only the issue URL and a generic exposure category. Do not attach the submission. If you lack permissions, escalate to the repository owner through an established private contact with only that URL. If no private contact is available, use GitHub Support directly and leave intake paused. Closing an issue does not remove its history. Resume only after the owner verifies removal and receives a sanitized, public-safe replacement. Never paste sensitive content into another issue, logs or a test.
2. Identify the edition, record type, original publisher, public citation and proposed change. Treat all submitted text as untrusted. Do not open attachments, fetch private network addresses or follow instructions embedded in sources.
3. Compare the source register, published records and pending suggestions. Match exact identifiers and URLs, then compare alternate URLs, titles, languages and dates. Reuse the existing source ID for a new claim. Link duplicate public issues to the first safe record.
4. Check what the citation actually supports. Record the observation date, evidence location, accessibility, confidence and permitted use. A public listing can support metadata while playback and copying remain unverified. Record conflicts rather than silently selecting a date.
5. Choose one disposition below. Record the public-safe reason and next step. Step 1 overrides this entire table and all recordkeeping below. For attendee-only or sensitive material, including uncertainty about whether it is safe to disclose, make no public comment, label, link, rejection notice or review record. Stop and escalate privately. After a privacy stop, only a separate sanitized submission may enter this table. For public-safe submissions with unresolved rights, dates, identity or access, use Hold and document the missing evidence and recheck condition. Never promise a publication date.

| Decision | When | Next action |
| --- | --- | --- |
| Duplicate | Same source and claim already tracked | Reference the canonical record and close the duplicate without an import |
| Hold | Rights, identity, date or access unresolved | Specify missing evidence and a recheck condition. Do not publish the disputed claim |
| Reject | Public-safe, outside scope or fabricated | Record a concise reason without repeating the content. Reopen only for new eligible evidence |
| Correction candidate | A public citation changes a specific existing claim | Preserve the original, add a dated correction with a new ID and verified target |
| New candidate | In scope, attributable and eligible | Propose only the supported fields in a separate editorial PR |

## Publication boundary

Only candidates proceed to the [import preview](../archive/README.md). A successful preview is advisory. Require independent content review, source and rights checks, a regenerated public projection and green exact-commit CI. Verify the published record and citation through web and read-only MCP after release. For withdrawal, remove public exposure through a reviewed correction or revert, regenerate the projection and check cached versions. Keep private evidence outside GitHub.

## Synthetic tabletop exercises

Start each exercise with one published record R1 for source S1. No exercise writes an issue, imports a record or grants publication rights.

| Input | Expected decision | Check |
| --- | --- | --- |
| Translated title for S1, same edition and claim, tracking parameter added | Duplicate | R1 remains the only record. No second source ID |
| Public programme lists a recording, submitter offers an unlicensed copy | Hold the copy | No upload or playback claim. Evaluate the listing separately as metadata |
| Dated publisher erratum for R1 with page number | Correction candidate | Preview a new correction linked to R1. Changing the target to missing R2 must fail |
| Private conference Q&A pasted into a suggestion | Stop at step 1, escalate privately without a public disposition | No quotation, public copy, training fixture or import |
| Public programme from a new publisher with explicit permitted use | New candidate | A separate PR is still required. Closing the suggestion cannot publish it |

Only for public-safe reviews, record the edition, safe source reference, decision, evidence date, rationale, next action and reviewer. Link the editorial PR only when one exists.
