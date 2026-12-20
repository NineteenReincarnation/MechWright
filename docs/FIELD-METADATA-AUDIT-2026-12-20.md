# Incremental metadata audit — 2026-12-20

This checkpoint continues the 2026-12-18 audit from the current `main` source, not from prior conversation summaries.

## Repository state inspected

- Current `main` HEAD observed: `e508ffb8d3c89c2dc5f664e8d61a1a63a78ae2b9` — `build: sync compiled MechWright app [skip ci]`, dated 2026-12-18.
- Latest source/audit change in the recent history: `90eec325af75cbdd6611b80d2c3deb94434c507c`.
- Re-read `README.md`, `docs/FIELD-COVERAGE.md`, `docs/FIELD-EVIDENCE-LEDGER.md`, and `docs/FIELD-METADATA-AUDIT-2026-12-18.md`.
- Fetched and inspected the current `GameAssemblyFieldCatalog.cs`, `FieldCoverageReport.cs`, and `GameAssemblyFieldCatalogTests.cs` from `main`.

## Source-level findings confirmed on 2026-12-20

### CLR inventory is still Field-only

`GameAssemblyFieldCatalog.Field` records path, candidate kind, decoded field type name, enum choices, declaring type and inheritance flag. `Collect` enumerates `TypeDefinition.GetFields()`; it does not enumerate `PropertyDefinition`, `GetAccessors()`, or method semantics. Therefore the catalog has no getter/setter inventory. This is an inventory limitation only; it does not establish that RimWorld XML cannot set properties.

### Array signature renderer still collapses shapes

The current implementation is exactly:

- `GetArrayType(string type, ArrayShape shape) => type + "[]"`
- `GetSZArrayType(string type) => type + "[]"`

The first method ignores `shape.Rank`; the two methods also collapse a general rank-one array and an SZ vector to the same display. Array members are not admitted by the current primitive/enum `Classify` path, so this is a CLR signature fidelity defect, not a supported-XML-field claim. Do not expose arrays as scalar quick-insert fields when correcting the display.

### Current traversal and type inventory boundaries

- The scanned Def-root name list is fixed in `GameAssemblyFieldCatalog.Read` and currently contains ThingDef, PawnKindDef, BodyDef, BodyPartDef, BodyPartGroupDef, RecipeDef, AbilityDef, HediffDef, DamageDef, EffecterDef, SoundDef and StatDef.
- Recursive field traversal is explicitly limited to the root's `race` and `graphicData` branches, with a depth limit of two.
- Unknown object types, lists, dictionaries, polymorphic comp payloads and other object graphs are not recursively flattened. This is a deliberate safety boundary, not proof those structures are unsupported by XML.
- Base-type resolution currently resolves TypeDefinition and same-module TypeReference handles against the scanned module's type maps; external assembly inheritance is not established by this scan.
- The current tests use synthetic fixture assemblies. They verify PE metadata behavior only, not the official RimWorld Assembly-CSharp.dll or XML loader.

### Evidence report semantics

The report keeps XML sample rows separate from DLL field candidates. XML paths are observations from non-empty text leaves; candidate matches do not promote evidence. JSON explicitly keeps `GameBuild` null and identifies the inspected PE artifact separately. These distinctions must remain.

## Evidence status at this checkpoint

| Evidence class | New evidence this review |
| --- | --- |
| Confirmed XML writable | 0 new records |
| Sample only | Existing local scanner capability; no lawful official game installation corpus was available in this review |
| DLL only | Current code shape audited, but no official Assembly-CSharp.dll was inspected in this review |
| Unverified | Property serialization, array/list/dictionary XML representation, Class-to-CLR mapping, full DLC behavior and complete Def-root inventory |

No official RimWorld 1.7 Core/DLC XML corpus or installed game assembly was available to this run. Package counts, observed unique path counts, evidence-class totals and coverage percentage therefore remain unknown. No game-load result is claimed.

## Next implementation slice

1. Add a separate CLR property inventory. Read property definitions and associate getter/setter methods through metadata semantics; record each accessor's own visibility and declaring type. Do not merge properties into writable Field rows.
2. Correct array signature formatting: distinguish SZArray (`T[]`) from general rank-one arrays (`T[*]`) and preserve rank-two/rank-three shapes (`T[,]`, `T[,,]`). Keep all array candidates out of scalar quick-insert.
3. Add synthetic metadata fixtures and assertions for public get/set, getter-only, non-public setter, inherited property, SZArray and rank-two/rank-three arrays.
4. Preserve the Inspector's single XML edit target behavior while exposing duplicate CLR declarations in a separate provenance view.
5. Continue to key real XML observations by package, source hash, Def type, full path and explicit Class context. Only targeted edit → export → reload evidence may promote an individual field to confirmed XML-writable.

This audit adds no production-code change and no newly confirmed XML-writable field. It records current source facts so the next implementation does not repeat discovery or mistake metadata candidates for RimWorld XML support.
