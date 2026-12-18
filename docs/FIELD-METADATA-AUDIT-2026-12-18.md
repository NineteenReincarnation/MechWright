# Incremental field coverage audit — 2026-12-18

This audit continues the 2026-12-17 metadata review. It is based on files fetched from the repository's `main` branch during this review; it does not claim a new implementation or game-data coverage.

## Repository state verified

- Latest commit on `main` observed: `6f6970916c39585c0221343ea3c27ef105fe0a09` — `build: sync compiled MechWright app [skip ci]`, dated 2026-12-17.
- The preceding metadata audit commit is `ad87330909b4801a4a7082a782b8d572162eaf39`.
- The current source file still has the implementation boundary recorded in the previous audit: public instance fields only, fixed Def-root allowlist, primitive/enum classification, and explicit `race` / `graphicData` traversal.
- The current tests still use synthetic fixture assemblies. They verify metadata parsing behavior, not RimWorld's actual loader or official Core/DLC schema.
- The current Inspector still deduplicates by XML path. This is appropriate for a single XML edit target, but it means two CLR declarations that map to the same path cannot both be shown as independent editable rows. Their provenance must remain available in the advanced evidence inventory rather than creating ambiguous duplicate write controls.

## Newly confirmed review finding

The current `MetadataTypeNames.GetArrayType` returns `type + "[]"` and discards `ArrayShape.Rank`. `GetSZArrayType` also returns `[]`. Thus the formatter does not distinguish a vector from rank-2/rank-3 arrays.

This is a metadata-display defect, not proof that any such array is a valid Def XML field. No array candidate should be promoted to the scalar Inspector on the basis of this correction.

The Property gap also remains unchanged: `PropertyDefinition` and its getter/setter MethodSemantics are not enumerated. No property writeability conclusion can be drawn from the present Field-only inventory.

## Evidence status

| Evidence class | Status in this review |
| --- | --- |
| Confirmed XML writable | No new records |
| Sample only | Existing local scan capability; no official game sample was supplied to this review |
| DLL only | Synthetic test assembly behavior only; no official Assembly-CSharp.dll inspected in this review |
| Unverified | Property serialization, array/list/dictionary XML shape, Class-to-CLR mapping, DLC-specific loader behavior, complete Def-root inventory |

No RimWorld installation or official Core/DLC XML corpus was available in this run. Consequently package counts, unique observed paths, evidence-class totals, and any coverage percentage remain unknown.

## Next implementation slice

1. Add a separate CLR Property inventory; retain declaring type and accessor visibility, and do not merge properties into Field records.
2. Preserve array rank and distinguish SZArray from general arrays in metadata display.
3. Keep complex signatures out of scalar quick-insert controls.
4. Add synthetic metadata tests for public getter/setter, getter-only, non-public accessor, inherited property, SZArray, and rank-2/rank-3 arrays.
5. Keep XML sample evidence keyed by package, source hash, Def type, full path, and actual Class context.
6. Only promote a field to `confirmed_xml_writable` after import → targeted edit → export → reload evidence. A successful CI run is not game-loader evidence.

This review adds no production-code change and no newly confirmed XML-writable field. It is an audit checkpoint to prevent the previous implementation limitations from being mistaken for completed coverage.
