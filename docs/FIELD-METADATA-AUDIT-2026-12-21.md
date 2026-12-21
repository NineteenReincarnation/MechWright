# Incremental metadata audit — 2026-12-21

This checkpoint resumes the CLR metadata work from the actual `main` tree. It does not treat the previous conversation's claimed HEAD as authoritative.

## Repository and CI state inspected

- `main` currently points to `f56ea179b9f76ea374a5602b5257fd28d6dca27e`, an app-artifact synchronization commit dated 2026-12-20 18:47:41Z. Its parent is source commit `52acf7a40cc92171d3926891ea06660cd8666890`.
- The source commit `52acf7a` is associated with push workflow Run [#431](https://github.com/NineteenReincarnation/MechWright/actions/runs/50665150201), completed with conclusion **success**. The run built and tested the source before the app-sync commit.
- Re-read `AGENTS.md`, `docs/FIELD-COVERAGE.md`, `docs/FIELD-EVIDENCE-LEDGER.md`, and `docs/FIELD-METADATA-AUDIT-2026-12-20.md`.
- Re-read `src/MechWright.RimWorld/GameAssemblyFieldCatalog.cs`, `tests/MechWright.RimWorld.Tests/GameAssemblyFieldCatalogTests.cs`, and `.github/workflows/build.yml` from `main`.

## Source facts confirmed

### CLR inventory is still Field-only

`GameAssemblyFieldCatalog` exposes `Field` records and `Collect` enumerates `TypeDefinition.GetFields()`. There is no property inventory, no `PropertyDefinition.GetAccessors()` traversal, and no getter/setter MethodSemantics association. This is a metadata-catalog limitation, not evidence that RimWorld's XML loader rejects properties.

The existing field filter accepts public instance fields and excludes static/literal/special-name fields. It then classifies primitive scalar types and enums. Unknown object types are not exposed as scalar candidates.

### Array signatures are still lossy

The implementation remains:

- `GetArrayType(string type, ArrayShape shape) => type + "[]"`
- `GetSZArrayType(string type) => type + "[]"`

The general array formatter ignores `shape.Rank`; general rank-one arrays and SZ vectors are also conflated. Required display distinctions are `T[]`, `T[*]`, `T[,]`, and `T[,,]`. This is signature fidelity only. Arrays must remain excluded from scalar quick-insert.

### Existing traversal limits remain

- The root Def list is a fixed set of twelve short names: ThingDef, PawnKindDef, BodyDef, BodyPartDef, BodyPartGroupDef, RecipeDef, AbilityDef, HediffDef, DamageDef, EffecterDef, SoundDef and StatDef.
- Recursive traversal is restricted to `race` and `graphicData`, with depth capped at two.
- Base-type resolution handles TypeDefinition and same-module TypeReference mappings. It does not establish a complete cross-assembly inheritance graph.
- Collection, dictionary, arbitrary object graph and polymorphic CompProperties traversal are deliberately not flattened.

### Test evidence boundary

Current tests use the test assembly as a synthetic PE fixture, including inherited and nested inherited fields, enum choices, identity hashing and a synthetic install layout. They do not inspect the official RimWorld Assembly-CSharp.dll and do not test RimWorld XML loading.

## CI result

Run #431 for source commit `52acf7a` completed successfully on 2026-12-20. This validates the repository's current synthetic tests, Windows publish and UI smoke workflow for that source commit. The subsequent app-sync commit `f56ea17` is generated output, not a new metadata implementation. CI does not promote any field to confirmed XML-writable.

## Evidence status

| Evidence class | This checkpoint |
| --- | --- |
| Confirmed XML writable | 0 new records |
| Sample only | Existing local scanner capability; no official installation corpus was available to this run |
| DLL only | Synthetic test metadata only; no official game assembly inspected |
| Unverified | Property serialization, complete type graph, Class binding, collection semantics, full DLC behavior and game loading |

No lawful RimWorld 1.7 Core + all-DLC XML corpus or official game assembly was available to this run. Package counts, unique observed path counts and a defensible coverage percentage remain unknown.

## Next implementation slice

1. Add a separate property metadata record and collection; keep it distinct from Field records.
2. Decode property signatures and associate getter/setter methods via metadata accessors; record each method's own visibility and declaring type. Do not infer XML writability from CLR visibility.
3. Preserve general array rank and distinguish SZArray from non-vector rank-one arrays.
4. Add synthetic metadata fixtures for public get/set, getter-only, private setter, inherited property, SZArray, rank-one non-vector, rank-two and rank-three arrays.
5. Keep CLR provenance rows separate from the single XML edit target in the Inspector.
6. Keep the four evidence states unchanged; do not promote metadata candidates without versioned official XML and targeted import/edit/export/reload evidence.

This checkpoint is an audit-only change. It adds no production-code behavior and no newly confirmed XML-writable field.
