# Incremental CLR collection metadata implementation audit — 2026-12-27

## Repository state and continuation

- Continued from the 2026-12-26 collection metadata gap; inspected current `main` and the existing coverage/evidence documents before editing.
- Current starting `main` head was `8d6d85ef9c8a0ba955f206398108a3e38a83e5b0`, an automated compiled-app sync commit after the 2026-12-26 evidence documentation.
- Re-read `GameAssemblyFieldCatalog.cs`, `GameAssemblyFieldCatalogTests.cs`, `FIELD-COVERAGE.md`, `FIELD-EVIDENCE-LEDGER.md` and the 2026-12-26 audit.
- Source implementation commit: `63c3b103619bf90f206106ab65f4c83773ab6ba2`. Test commit: `767a407bbfaa4737d27e4ebfc1d6af06d0eaab5a`. Coverage and evidence documents were updated in subsequent commits.

## Implementation delivered

- Added a separate `CollectionMember` metadata record and `CollectionsFor(defType)` accessor to `GameAssemblyFieldCatalog`.
- Added a separate collection count; collection records are not merged into scalar Field or Property inventories.
- Exact generic definitions recognized:
  - `System.Collections.Generic.List`1<T>` (arity 1; records element type).
  - `System.Collections.Generic.Dictionary`2<TKey,TValue>` (arity 2; records key and value types).
- Records preserve DefType, member path, Field/Property origin, generic definition, arity, element or key/value signatures, CLR declaring type, and inherited status.
- Generic argument splitting is depth-aware, so commas inside nested generic argument signatures are not treated as top-level separators.
- Collection metadata is strictly DLL-only. It does not create XML paths, infer `li` structure, enable scalar insertion, generate editor templates, or claim custom loader support.
- The existing bounded traversal remains in place (known Def roots and explicitly permitted `race` / `graphicData` nested branches only). No arbitrary object-graph recursion was introduced.

## Regression fixtures

The synthetic metadata assembly now exercises:
- `RaceProperties.tools : List<string>`.
- `RaceProperties.customPayloads : List<FixturePayload>`.
- inherited `FakeDef.inheritedItems : List<int>`.
- `ThingDef.customWeights : Dictionary<string,float>` property.

Assertions verify Field/Property origin, exact generic definition and arity, element/key/value signatures, nested path, declaring type and inherited state. These are metadata-reader tests against the test assembly, not official RimWorld evidence.

## Public evidence checked on this run

- RimWorld Wiki's Def classes page describes the difference between ordinary list-shaped XML and custom `LoadDataFromXmlCustom` mapping (for example `StatModifier` uses child element names as StatDef cross-reference keys). This confirms that generic collection metadata alone cannot determine XML shape: https://rimworldwiki.com/wiki/Modding_Tutorials/Def_classes
- RimWorld Wiki's XML/CLR linking guide documents `LoadDataFromXmlCustom(XmlNode)` as a custom parsing path distinct from ordinary member mapping: https://rimworldwiki.com/wiki/Modding_Tutorials/Linking_XML_and_C
- A public HugsLib log snapshot published two weeks before this run contains a concrete `ThingDefCountClass.LoadDataFromXmlCustom` stack trace, a current example of custom loading in the game's XML pipeline. It is an external log sample, not an official source corpus or a complete schema: https://gist.github.com/HugsLibRecordKeeper/033746b16a8dc0603fe49ba0e7718308
- A separate HugsLib log published today shows `SkillRequirement.LoadDataFromXmlCustom` in the Def loader stack. This is another sample-only custom-loader observation; it does not establish all valid fields or package coverage: https://gist.github.com/HugsLibRecordKeeper/ac76b4870e25f3be53aeadde24cb5952
- A third-party RimWorld 1.7 reference identifies its own tested version as 1.7.4981 rev136, but it is not a substitute for the user's official local Core/DLC files: https://github.com/Kon-on/rimworld-modding-skill/blob/master/references/03-xml-defs.md

## Evidence classification

- The CollectionMember API and synthetic fixture signatures: implementation behavior verified by source/tests only; actual target Assembly-CSharp collection candidates remain DLL-only when a real target assembly is scanned.
- `List<T>` does not prove the XML uses `li`; `Dictionary<TKey,TValue>` does not prove a child-name keyed custom map. XML sample path, runtime Class context and loader behavior must be independently correlated.
- `ThingDefCountClass` and `SkillRequirement` custom loader sightings: external sample-only observations, not merged into local official Core/DLC counts.
- No field was promoted to `confirmed_xml_writable`.
- No lawful local RimWorld 1.7 Core + all-DLC installation or official `Assembly-CSharp.dll` was available. No in-game load test was run. Full coverage remains unknown.

## Next concrete implementation slice

1. Add deterministic JSON/Markdown export of `CollectionMember` records, preserving separation from `Rows`, `DllCandidates` and `DllPropertyCandidates`.
2. Add tests for nested generic argument parsing (for example `List<Dictionary<string,float>>`) and malformed/unrecognized generic definitions.
3. Build an independent custom-loader inventory by locating methods named `LoadDataFromXmlCustom(XmlNode)` in metadata; record declaring type and method signature only. Do not infer parser semantics from method presence alone.
4. Correlate loader candidates and collection members with local official XML evidence only when package, Def type, path, runtime Class, source-relative path and source hash are available.
5. Extend the existing inline list editor only after an actual XML sample establishes item shape; preserve empty-item omission, ordering, unknown nodes and undo/redo.

No official XML/DLL corpus or game-load result was available in this run. No new XML-writable fields or total coverage percentage are claimed.
