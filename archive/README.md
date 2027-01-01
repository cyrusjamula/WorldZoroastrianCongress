# Congress seed and gaps register

This initial [English catalogue](congresses.v1.json) records edition, starting year and host city. The year is not a complete date range. Stable IDs follow the edition, independent of later spelling or date corrections. Each citation supports the event record. Sources are link-only, and page discovery does not establish playback or redistribution rights. Publication describes editorial eligibility, not live deployment.

## Evidence and open questions

- Editions 1–12 use the [FEZANA Journal retrospective](https://fezana.org/fjissue/FEZANA_2022_03_Fall.pdf#page=37), printed pages 35–38. The [GCZT chronology](https://gczt.org/gczt-initiatives/) supplies Bombay for 1964 but omits 1985. FEZANA explicitly identifies Bombay 1985 as edition four. Do not infer edition numbers from list positions.
- For 1978, the article and photographed signage appear to disagree on the month. Obtain an original programme before adding exact dates. For Houston, retain 2000 as the opening year even though the programme extended into 2001.
- The 2013 resource is a [video directory](https://zoroastrians.net/2014/01/05/world-zoroastrian-congress-individual-session-videos/). Verify each recording separately before claiming availability.
- The [Singapore organiser](https://wzcsg26.com/) identifies edition 13. Its [schedule](https://wzcsg26.com/program-schedule/) describes planned sessions. It cannot establish attendance or that every session occurred.
- Programme links for editions 1–12 and verified individual recordings for all editions remain outstanding in this seed. See [research leads](../docs/source-register.md).

## Version 1 data contract

Use CongressIndex.Read on congresses.v1.json and CongressIndex.Search on its output. The [public snapshot](public.v1.json) is the expected shared web/API projection. Neither consumer should read raw authoring data. No service is deployed here.

The strict .NET record definitions in [CongressIndex.cs](../src/Wzc.Foundation/CongressIndex.cs) define the JSON schema using camelCase field names. Required arrays include sources, congresses, resources, details and corrections. Assign immutable nonblank ordinal IDs unique across collections. Each congress cites one or more distinct source IDs. Each resource references a congress and one source. Sources carry attribution, checked date, access, link health and rights. Only public HTTPS page-found links without credentials and with link-only rights qualify for display. Recheck links before updating checkedOn.

| Detail kind | Allowed parent |
| --- | --- |
| session, resolution, organization | congress |
| speaker, question | session |
| topic | congress or session |
| answer | question |
| claim | congress, resource or non-claim detail |

Each detail has id, kind, parentId, text, sourceId, evidence and publication. Use fact for sourced statements, editorial for interpretation and unverified for material withheld from display. Only published, sourced congresses and eligible published descendants appear. A speaker record identifies a session appearance. Use only cleared public material. Keep private drafts and attendee data outside Git.

For corrections append id, targetId, date (ISO calendar day), note, sourceId and publication. Keep the target ID stable. Record an attributed explanation without repeating sensitive or withdrawn text. Only visible targets and eligible citations can expose a published correction.

Regenerate the snapshot by serializing CongressIndex.Read output with System.Text.Json using default property names and indentation. Run the solution tests to compare the parsed JSON with the stored snapshot. Review both changes together. Tests use synthetic Q&A, speaker and correction fixtures only. The Singapore migration panel is listed as scheduled, based on the organiser's programme.

## Dry-run import (#31)

Start from a clean main checkout. Keep the candidate outside Git. Use a JSON object with four required arrays named sources, resources, details and corrections. Follow the v1 fields above and use [] for empty arrays. See the [synthetic example](../tests/Wzc.Foundation.Tests/ImportTests.cs). Only submit public, rights-reviewed metadata. Never supply private notes or event exports.

```sh
WZC_IMPORT_FILE=/absolute/path/batch.json dotnet test tests/Wzc.Foundation.Tests --filter FullyQualifiedName=Wzc.Foundation.Tests.ImportTests.PreviewCandidate --logger "console;verbosity=detailed"
```

A passing run prints aggregate preview totals. The .NET importer merges in memory, rejects duplicate IDs, repeated absolute URLs and repeated congress/kind/source tuples, checks eligibility and validates correction targets. Reuse existing source IDs. Submit dated corrections with new IDs instead of replacing historical rows. An error means stop and review the input. Compare summaries and check near-duplicates manually, including alternate URLs and translated titles.

Publication is separate. Verify original citations, rights, dates, link outcomes and correction notes against the register. Append reviewed rows to the authoring arrays, regenerate the public snapshot and submit both in a dedicated PR. Require independent content review and green CI on the final commit. To undo a publication, revert both files together and revalidate. A preview never writes either file.
