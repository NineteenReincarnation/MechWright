# CLR metadata audit — 2026-12-17

This is an incremental audit supplement to [FIELD-COVERAGE.md](FIELD-COVERAGE.md) and [FIELD-EVIDENCE-LEDGER.md](FIELD-EVIDENCE-LEDGER.md). It records the current implementation boundary; it does not claim additional XML field support.

## Rechecked repository state

- Default branch: `main`.
- The repository is writable by the connected GitHub identity.
- The latest evidence-ledger implementation slice (2026-12-16) is present in `GameAssemblyFieldCatalog.cs`.
- Push workflow Run [#428](https://github.com/NineteenReincarnation/MechWright/actions/runs/49865544494), associated with the previous documentation revision, completed successfully. Restore, Release Build, Tests, Windows desktop publish, UI workflow smoke, bundle verification, and app artifact sync all succeeded.

## Source audit

The current `GameAssemblyFieldCatalog`:

1. Reads a single PE byte snapshot with `PEReader` / `MetadataReader`; computes SHA-256 and reads Assembly name/version/MVID from that same snapshot.
2. Enumerates a fixed allowlist of Def root short names and public instance fields; filters static, literal, special-name and non-public fields.
3. Preserves hidden declarations using `(DeclaringType, Path)` identity and computes inheritance relative to the original scanned Def root, including the explicitly traversed `race` and `graphicData` branches.
4. Classifies primitive scalar types and enums. It intentionally does not flatten arbitrary object references, collections, or polymorphic members into XML paths.
5. Does not enumerate `PropertyDefinition` rows or associate getter/setter accessors. A missing property is therefore **not** evidence that the XML loader rejects that property.
6. Formats both SZArray and general array signatures as `T[]`; `ArrayShape.Rank` is currently discarded. This formatter is not a complete CLR signature representation.

The current Inspector merges assembly candidates into a field-oriented list. It is not yet a separate, auditable CLR member inventory. In particular, a candidate's presence is metadata evidence only; it does not establish XML writability.

## Evidence accounting

| Evidence class | This audit |
| --- | --- |
| Confirmed XML writable | No new records |
| Sample only | No new official game samples acquired |
| DLL only | Existing synthetic-assembly test coverage only; no official game DLL scanned in this run |
| Unverified | Property serialization, array/collection XML representation, generic element mapping, Class-to-CLR binding, all DLC-specific loader behavior |

No official RimWorld 1.7 Core or DLC installation was available to this run. Package field counts, a legal-field denominator, and total coverage percentage remain unknown. Synthetic fixtures and successful CI are not game data and do not promote any field.

## Next implementation slice

1. Add a separate CLR member inventory keyed by Def root, declaring type, member name, and member kind. Keep Field and Property records distinct.
2. For properties, record getter/setter existence and visibility by resolving MethodSemantics metadata; do not equate a public setter with XML serializability.
3. Preserve array rank and distinguish SZArray from general arrays in the signature formatter. Add fixtures for vectors, rank-2/rank-3 arrays, generic instances, and nested type names.
4. Keep unsupported signatures visible as metadata-only evidence, never as quick-insert scalar controls.
5. Bind XML sample evidence to the exact Class context and source hash before testing any candidate against RimWorld's loader.

The next code change should include metadata-only regression tests and a successful Windows CI run before the implementation is marked accepted.
