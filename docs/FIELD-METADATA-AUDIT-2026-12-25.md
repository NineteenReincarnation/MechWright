# Incremental metadata / XML serialization audit — 2026-12-25

## Starting point and current repository state

- Continued from the verified 2026-12-24 nested Property work.
- Re-read `GameAssemblyFieldCatalog.cs`, `DefCatalog.cs`, `NativeFieldCatalog.cs`, `NativeFieldCatalogTests.cs`, `NativeListEditorTests.cs`, `FIELD-COVERAGE.md`, and `FIELD-EVIDENCE-LEDGER.md`.
- Current starting main HEAD was `26879896e08de018bccb07e17dc5c6d5bf51e265` (Actions artifact-sync commit, parent `e6b559d`).
- Run #441 for `e6b559d` is completed successfully: https://github.com/NineteenReincarnation/MechWright/actions/runs/51643587654

## Important existing implementation discovered during this run

- `NativeListEditor` already supports explicit list-item add/replace/duplicate/move/remove, selected-item leaf editing, selected item Class editing, undo/redo, and export/reload preservation tests. Existing synthetic tests cover `verbs`, `tools`, nested indexed `li` targeting, comments, unknown attributes, ParentName, Inherit, and CDATA.
- This is a real editor capability already in the repository; it should be extended rather than replaced with a new multi-step wizard.
- `GameAssemblyFieldCatalog` currently formats generic instantiations in CLR signatures, but does not yet expose a separate bounded collection metadata inventory. Its ordinary field/property scanner intentionally does not flatten arbitrary lists or polymorphic `comps`.

## New serialization finding and corrective guard

The public RimWorld Wiki Def-class reference documents that `StatModifier` uses `LoadDataFromXmlCustom`: for `statOffsets`, the child XML element name is used as a `StatDef` cross-reference key and the text is parsed as the numeric value. Thus a sample path such as `statOffsets/Beauty` is not an ordinary CLR field/property path. A generic scalar insertion UI must not treat `Beauty` as a normal member name.

Changes pushed directly to `main`:

1. `NativeFieldCatalog.IsSafeScalarPath` now blocks `statOffsets` from ordinary scalar insertion while retaining the path in observed sample evidence.
2. Added a synthetic regression test proving `statOffsets/Beauty` remains visible with `CanInsert=false`, and that even a forged `CanInsert=true` record is rejected by the second guard in `Apply` without mutating the document.
3. Appended this evidence boundary and next steps to `FIELD-COVERAGE.md`.

This is a deliberately narrow guard for the documented `statOffsets` custom mapping. It does not assert that `statFactors` or other similar-looking paths use the same loader. Each must be checked separately against the target build's XML and metadata.

## Evidence classification

- `statOffsets/Beauty`: **仅在样本出现 / custom-loader behavior documented**; not an ordinary scalar insertion candidate.
- CLR Field and Property inventories: **仅在 DLL 中观察到** unless independently paired with target-version XML evidence; accessors do not prove XML loadability.
- Generic collection metadata: still **未实现为独立目录**. Generic signatures are decoded, but List/Dictionary key/value/element semantics are not yet surfaced as structured evidence.
- XML Class resolution to runtime CLR types: **未验证**.
- No field was promoted to confirmed XML-writable.

## Test and runtime limits

- The new test is a synthetic XML fixture. It verifies the editor's safety guard and no-mutation behavior, not a real RimWorld loader invocation.
- The existing `NativeListEditorTests` are synthetic round-trip tests. They verify preservation/edit history for representative list structures, not exhaustive Core/DLC schemas.
- No local Rimworld 1.7 Core + all DLC install tree or official `Assembly-CSharp.dll` was available in this run. No real game launch/load test was performed.

## Next slice

1. Build a bounded CLR collection metadata inventory for `List<T>` and `Dictionary<TKey,TValue>` from decoded generic signatures; record only generic definition, element/key/value signatures and declaring member. Do not auto-generate XML paths.
2. Correlate each observed XML `Class` with package, source file/hash, containing Def/path, and CLR type candidate without treating a name match as loader proof.
3. Audit custom loaders one at a time, beginning with `statOffsets`; only create typed editors after their key/value parsing and Def cross-reference semantics are confirmed.
4. Extend import-edit-export-reload tests using real sample snippets per structure, preserving ParentName, Inherit, MayRequire, Class, comments, unknown attributes and ordering.
5. Run the new main push workflow and record its actual result before marking this increment CI-accepted.
