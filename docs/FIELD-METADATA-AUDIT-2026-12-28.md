# Incremental collection evidence export — 2026-12-28

## Starting point

- Continued from the collection metadata implementation on 2026-12-27.
- Re-read the current `main` versions of `GameAssemblyFieldCatalog.cs`, `FieldCoverageReport.cs`, `GameAssemblyFieldCatalogTests.cs`, `FieldCoverageReportTests.cs`, `FIELD-COVERAGE.md` and `FIELD-EVIDENCE-LEDGER.md`.
- The repository already had an independent bounded `CollectionMember` inventory for exact `List<T>` and `Dictionary<TKey,TValue>` generic definitions. Its metadata remains DLL-only.

## Delivered

- Added a dedicated Markdown report section for CLR collection candidates.
- Added a separate JSON `DllCollectionCandidates` array. It is not merged into XML sample `Rows`, `DllCandidates`, or `DllPropertyCandidates`.
- Exported member origin, generic definition, arity, element/key/value signatures, declaring CLR type, and inherited state.
- Added report regression assertions using the synthetic `RaceProperties.tools : List<string>` fixture. The test asserts that the candidate is DLL-only and is not misreported as an observed XML leaf.
- Updated the coverage matrix and evidence-ledger export contract.

## Current evidence

- Newly confirmed XML-writable fields: 0.
- Official RimWorld XML samples newly inspected locally: 0.
- Official Assembly-CSharp.dll newly inspected: 0.
- Synthetic report test coverage: added; CI result pending.
- The 2026-12-28 public lookup reconfirmed the RimWorld Wiki description of `LoadDataFromXmlCustom(XmlNode)` as a custom parsing path, and SteamDB's public Odyssey depot file tree shows actual package paths for `AbilityDefs`, `PawnKinds`, `ThingDefs_Races`, and `Bodies`. Public file-tree visibility is sample/discovery evidence only, not a local official corpus or XML-loader test.

## Next slice

1. Add a metadata-only inventory of methods named `LoadDataFromXmlCustom` with exact parameter/return signature and declaring type, without claiming their parser semantics.
2. Add tests for nested generic signatures and malformed/unrecognized generic definitions.
3. Correlate candidates with official XML only when local package, Def type, full XML path, runtime Class, source path, and source hash are all available.
4. Do not add new list-editor templates until XML member shape is supported by a real sample and a targeted import/edit/export/reload test.
