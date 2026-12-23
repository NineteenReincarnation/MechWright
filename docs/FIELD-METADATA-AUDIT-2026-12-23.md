# Incremental evidence-report update — 2026-12-23

## Starting point

- Re-read current `main`, the CLR metadata catalog, report generator, synthetic metadata/report tests, `FIELD-COVERAGE.md`, and `FIELD-EVIDENCE-LEDGER.md`.
- `bb48a16` added a separate CLR Property inventory and preserved CLR array shape signatures.
- Push workflow Run [#433](https://github.com/NineteenReincarnation/MechWright/actions/runs/51136936683) completed successfully for `bb48a16`.
- The report generator still exposed Field candidates in Markdown/JSON but omitted the new Property inventory. This left the audit export incomplete even though the in-memory catalog had the data.

## Implemented

- Markdown now contains a separate CLR Property candidate section.
- Per-Def-type summary now reports XML-observed paths, CLR Field candidates, and CLR Property candidates separately.
- JSON now contains `DllPropertyCandidates`, separate from XML `Rows` and CLR `DllCandidates`.
- Each property row records path, CLR type, declaring type, inherited status, Getter/Setter existence, and public-instance visibility.
- Property rows remain explicitly `仅在 DLL 中观察到`. No property is presented as an XML-writable editor field.
- Added a synthetic report regression assertion using `ThingDef.PublicValue`: it must appear in `DllPropertyCandidates` and Markdown, and must not appear in `DllCandidates`.

## Validation and evidence boundaries

- Source implementation commit: `c19fecf`.
- Synthetic report test commit: `b4b3850`.
- Documentation updates: `e7d3f01`, `015c1e5`.
- The `bb48a16` metadata implementation has successful Windows CI Run #433. The report/test follow-up requires a separate workflow result; do not reuse Run #433 as its acceptance.
- The test uses the test assembly in a synthetic installation layout. It is not an official RimWorld `Assembly-CSharp.dll`, official Def XML, or game-load test.
- No field or property was promoted to `confirmed_xml_writable`. Official Core/DLC scan and actual loader-backed property serialization remain unavailable.

## Next slice

1. Close CI for the report/test commits.
2. Add a nested CLR Property fixture (e.g. under `RaceProperties`) and verify its declaring type and inherited relation are retained in reports.
3. Inspect property accessor inheritance and metadata edge cases without flattening properties into scalar XML insertion.
4. Then implement bounded generic collection type inventory and XML `Class` context correlation.
5. Run a lawful local Core + DLC scan when an actual installation is supplied; do not infer coverage from synthetic fixtures.