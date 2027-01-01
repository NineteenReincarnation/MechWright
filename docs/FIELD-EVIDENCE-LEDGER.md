# RimWorld 1.7 field evidence ledger — import contract

This document defines an **audit input format**, not a claim of coverage. It complements [FIELD-COVERAGE.md](FIELD-COVERAGE.md) and is intended for the next implementation of machine-readable coverage statistics.

## Evidence records

Store a row per `(game_build, package, def_type, xml_path, runtime_class)`, **not** one row per field name. Suggested CSV columns:

```csv
game_build,package,def_type,xml_path,runtime_class,xml_sample_count,dll_member_declaring_type,dll_member_name,xml_roundtrip_test,game_load_test,evidence_status,source_sha256
```

- `package`: Core, Royalty, Ideology, Biotech, Anomaly, Odyssey; never infer installed or enabled DLC from a missing folder.
- `xml_path`: path relative to the containing Def, with repeated elements denoted by `li[]`; preserve element/attribute distinction (for example `@Class`).
- `runtime_class`: the actual `Class` override when present; otherwise blank means **unknown**, not necessarily the base CLR type.
- `xml_sample_count`: number of matching **source occurrences** in scanned files; counts must not be confused with unique field paths.
- `source_sha256`: hash of the source file or deterministic source manifest, allowing a report to be audited without committing proprietary game assets.
- `xml_roundtrip_test` and `game_load_test`: separate booleans with a third `unknown` state. A successful serializer roundtrip is not a game load.
- `evidence_status`: exactly one of `confirmed_xml_writable`, `sample_only`, `dll_only`, `unverified`. A DLL member alone is **not** XML serializability proof.

## Promotion rules

1. **Sample only**: observed in a versioned official Def XML; record package, build, source hash, and full parent path. Do not infer validity for a different `Class` or `Def` type.
2. **DLL only**: member observed in actual game assembly metadata, including declaring CLR type. Reflection visibility does not establish the game's XML loading semantics.
3. **Confirmed XML writable**: official source instance plus a successful import → targeted edit → export → reload test, preserving surrounding unknown nodes, `ParentName`, `Inherit`, `Class`, `MayRequire`, sibling ordering, and comments as applicable. This status still does **not** imply a successful game load.
4. **Unverified**: no qualifying evidence or conflicting observations. A built-in editor suggestion is not evidence.

If an XML source and DLL candidate disagree, keep both observations and mark the proposed write operation **unverified** until the class binding and loader behavior are checked. Never generate a new `li` or a `Class` override from a mere path match.

## Required regression fixtures before counting coverage

| Fixture | Expected invariant |
| --- | --- |
| Two `comps/li` entries with different `Class` values and identical child names | Edit the explicitly selected item only; preserve the other class and attributes |
| `verbs/li` with two nested `li` siblings | Explicit 1-based index; no implicit first match; preserve ordering |
| `ParentName` with `Inherit="False"` on a child | Import/edit/export/reload and undo/redo preserve both attributes |
| `MayRequire` / `MayRequireAnyOf` and unknown third-party node | No invented resolution; unknown nodes survive roundtrip |
| Empty scalar versus absent scalar | Blank UI inputs do not synthesize XML nodes; existing empty nodes are not silently removed |
| Text-only `abilities/li` and complex `tools/li` | Distinct editing behavior, with no coercion of complex list members into strings |
| CDATA leaf and mixed text leaf | Preserve single CDATA node; reject unsafe mixed-text scalar edit |
| Repeated DefName in different files | Ambiguous references never auto-resolve to the first match |

For each fixture, assert: exported XML semantics, reload semantics, undo/redo, revision/dirty behavior on rejected and no-op edits, and the selected UI member. Record CI job URL and commit SHA separately from any game-load evidence.

## Coverage denominator and report

Report **observed unique XML paths** and **DLL-only candidate paths** separately for every package and Def type. Never divide by a fabricated total of “all legal fields.” Publish counts of confirmed, sample-only, DLL-only and unverified records, plus unknown/ambiguous classes, without labeling the resulting ratio as total RimWorld coverage.

Do not copy official XML, game DLLs, or textures into the repository. Scan a user-provided lawful installation and store only paths, counts, metadata, hashes, and reproducible test identifiers. All newly created custom DefNames in fixtures must use the `MP_` prefix.

## Implementation handoff

Current `FieldCoverageReport` produces a Markdown inventory from local scan evidence. The next concrete engineering step is a deterministic CSV/JSON export matching this ledger, then a diff against the prior scan keyed by build/package/type/path/class. Only after that should the UI expose per-field provenance and verified write controls. This document adds **no newly verified game fields** and requires no CI build.

## 2026-12-07 implementation update

The scanner now preserves per-source identity for observed XML leaf evidence:

- `SourceDef.SourceRelativePath`: path relative to the package `Defs` directory, normalized to `/`.
- `SourceDef.SourceSha256`: uppercase SHA-256 of the exact source XML file bytes, computed once per scanned XML file and reused for each Def in that file.
- `NativeFieldCatalog.Evidence`: source path and hash are part of the evidence key, so identical `(package, def_type, xml_path, runtime_class)` observations from separate files remain separate rows.
- JSON and CSV sample exports include the source-relative path and SHA-256. Their status remains `sample_only`.

This does not yet populate `game_build`, actual CLR declaring member identity, XML roundtrip result, or game-load result. Those remain unknown rather than inferred. The hash identifies source bytes; it does not prove the game loaded those bytes.

A synthetic-installation regression test now exercises `DefCatalog.ScanFullAsync` through JSON and CSV export, comparing the recorded SHA-256 against the exact source file bytes. It validates the implementation path only; it does not supply official RimWorld sample data or a game-load result.


## 2026-12-09 CI acceptance update

- The corrective source commit `7116a154845078ddcb91d39ce8a4c16b418c3bf1` is associated with push workflow Run [#406](https://github.com/NineteenReincarnation/MechWright/actions/runs/48127785452), completed with conclusion **success**.
- Its Windows build job completed Restore, Release Build, Tests, desktop publish, UI workflow smoke, bundle verification and app sync successfully. This closes the CI follow-up recorded on 2026-12-08.
- The workflow generated app-artifact sync commit `aca9b61ecc219cf6049a2c0dcd107c8eba0af1de`; it is not a new source implementation.
- CI validates the synthetic regression suite and application workflow only. It supplies no official RimWorld XML sample, actual game build identity, DLL serialization proof, or in-game load result. No field is promoted to `confirmed_xml_writable` by this run.

## Next provenance step

Record the exact Assembly-CSharp.dll identity separately from the unknown RimWorld game build: MVID plus SHA-256 can identify the inspected metadata artifact, but neither alone proves the product build or XML loader semantics. Keep `game_build` unknown until a reliable installation version source is implemented and tested.


## 2026-12-10 assembly artifact identity

The metadata reader now exposes an optional `AssemblyIdentity` for the exact PE byte snapshot it inspected:

- `file_name`: selected file name (not a product version).
- `name` and `version`: CLR assembly metadata identity.
- `module_version_id`: Module MVID from the PE metadata.
- `sha256`: uppercase SHA-256 of the same bytes passed to `PEReader`.

These fields identify an inspected artifact only. They do not establish the RimWorld game build, prove that the assembly is the one loaded by a running game, or establish XML serialization support. Until a tested installation-version source exists, `game_build` remains unknown. The identity is not yet included in the coverage CSV/JSON export.


## 2026-12-11 assembly identity in evidence exports

- The JSON sample-evidence export now includes an optional `AssemblyIdentity` object containing file name, CLR name, AssemblyVersion, Module MVID, and SHA-256 from the inspected PE snapshot. `GameBuild` is explicitly null; CLR AssemblyVersion is not substituted for the RimWorld product build.
- The deterministic CSV now repeats those five artifact-identity columns on each XML sample row. Empty values mean the local scan did not produce a readable Assembly-CSharp.dll identity.
- The Markdown inventory displays the same identity separately from the Core/DLC scan table and states its limits.
- These are provenance additions only. XML rows remain `sample_only`; DLL candidates remain `dll_only`. No row is promoted to `confirmed_xml_writable`, and this does not establish that the identified assembly was loaded by a running game.
- A synthetic installation test verifies JSON/CSV identity serialization against the fixture assembly. It is not a test against an official RimWorld binary. CI result must be recorded separately.

## 2026-12-13 inherited CLR member provenance

The metadata catalog previously deduplicated candidates by `(DefType, XML path)`. That could discard a base-class declaration when a derived type hid a field with the same path. Candidate identity is now `(DefType, DeclaringType, XML path)`, and each candidate carries `is_inherited` relative to the scanned root Def CLR type. Markdown exposes the declaring type and declaration relation; JSON exposes a separate `DllCandidates` array. XML sample rows remain independent and `sample_only`; CLR candidates remain `dll_only` even when their paths match an XML observation. A synthetic test assembly covers a hidden field in a derived type and its base. This does not validate RimWorld serialization, the official game DLL, or in-game loading.

The preceding fixture correction at `a3d661d38f7bfca063d698a3c7a3aa80c5abb982` passed push workflow [#419](https://github.com/NineteenReincarnation/MechWright/actions/runs/49011169070), including tests and Windows UI smoke. The current inheritance-provenance changes require their own CI result.


## 2026-12-16 nested inheritance CI and metadata limits

- The nested CLR inheritance correction is accepted by push workflow [#426](https://github.com/NineteenReincarnation/MechWright/actions/runs/49608493586), commit `7174f1b`. Restore, Release Build, Tests, Windows desktop publish, UI smoke, bundle verification, and app sync all completed successfully.
- The current metadata catalog enumerates public instance fields only. It does not enumerate CLR `PropertyDefinition` rows or associate getter/setter methods. Therefore the absence of a property from `DllCandidates` is not evidence that XML cannot address it.
- Candidate classification currently admits primitive scalar types and enums. Unknown object types, arrays, collections, and polymorphic members are not recursively flattened. This is an intentional safety boundary, not a claim that those XML structures are unsupported.
- `MetadataTypeNames.GetArrayType` currently renders all array shapes as `T[]` and drops `ArrayShape.Rank`; `GetSZArrayType` uses the same notation. Arrays are currently excluded from the scalar candidate set, but the signature renderer is not yet a complete CLR signature representation.
- Generic instantiations are rendered textually, but element-type traversal, generic constraints, nested type identity, and XML `Class` binding are not yet a validated schema. Keep these observations in `dll_only` or `unverified` as appropriate.
- No official RimWorld 1.7 Core/DLC installation was scanned in this run. No new field was promoted to `confirmed_xml_writable`; total field coverage remains unknown.

### Next implementation slice

1. Add a separate CLR member inventory for fields and properties; record property getter/setter visibility without treating either as XML serialization proof.
2. Preserve array rank and distinguish SZArray from general arrays in the metadata signature formatter, with synthetic metadata tests for rank-1, rank-2, generic and nested signatures.
3. Keep collection/object candidates non-editable until a source XML sample and runtime `Class` context establish a safe specialized editor contract.
4. Export observed Core/DLC evidence keyed by package, Def type, path and class context from a user-provided lawful installation; never infer official coverage from synthetic fixtures.


## 2026-12-22 CLR property inventory and array signature update

The metadata catalog now exposes a separate Property inventory. Each record contains Def type, property path, decoded CLR type name, declaring type, inherited status relative to the scanned Def root, getter/setter presence, and each accessor's public-instance visibility. Accessor visibility is not XML serialization proof. Property records remain separate from Field candidates and sample evidence.

Array signature formatting now distinguishes SZArray `T[]`, non-vector rank-one array `T[*]`, rank-two array `T[,]`, and rank-three array `T[,,]`; general array signatures preserve `ArrayShape.Rank`. Synthetic tests exercise these shapes and property accessor cases. No official RimWorld assembly or Core/DLC XML was available, so no evidence status is promoted and no field becomes confirmed XML-writable.

## 2026-12-23 CLR Property evidence export

- Markdown report: a dedicated CLR Property candidate section, with `DeclaringType`, inherited relation, Getter/Setter presence, and each accessor's public-instance visibility.
- JSON report: `DllPropertyCandidates` is independent of XML `Rows` and CLR `DllCandidates`. The evidence label remains `仅在 DLL 中观察到`.
- Type summary: XML observed paths, CLR Field candidates, and CLR Property candidates are counted separately.
- A synthetic report test checks that `ThingDef.PublicValue` is emitted as a DLL-only property, is not mixed into field candidates, and appears in Markdown. It does not prove XML property deserialization.
- `bb48a16` Property/array metadata implementation passed push workflow Run [#433](https://github.com/NineteenReincarnation/MechWright/actions/runs/51136936683). This report/export follow-up requires its own CI acceptance.
- No official game binary or Core/DLC XML was scanned here. No property or field was promoted to `confirmed_xml_writable`.

## 2026-12-26 generic collection and custom-loader boundary

- Current metadata signatures render generic instantiations as CLR strings, but there is no separate structured inventory for List<T> / Dictionary<TKey,TValue>. Record this as an implementation gap, not as supported collection schema.
- Proposed CollectionMember records must preserve owner Def type, member kind (Field/Property), member name/path, generic definition, arity, element or key/value type signatures, declaring type, and inherited status. Initial recognition should be exact and bounded; unknown generic definitions remain opaque.
- Collection metadata is DLL-only. It must not create XML paths or imply a list item template. Correlate only with source XML evidence keyed by package, Def type, path, Class context, source-relative path and SHA-256.
- Public LoadDataFromXmlCustom documentation confirms a custom parser route distinct from ordinary member mapping. Keep each discovered custom loader separate; the statOffsets guard is narrow and does not prove statFactors uses the same mechanism.
- Public third-party 1.7 references and public HugsLib path snapshots are external sample clues only; do not mix them into local official Core/DLC counts or assign a game_build from their timestamps.
- Push Run #445 for source commit 9d09b9f completed successfully. CI validates synthetic fixtures only; no field is promoted to confirmed_xml_writable.
- No official installation XML/DLL corpus or in-game load environment was available in this run. Full coverage remains unknown.

## 2026-12-27 bounded CLR collection metadata

- Added `CollectionMember` as an independent metadata record. Exact recognized generic definitions are `System.Collections.Generic.List`1` (arity 1) and `System.Collections.Generic.Dictionary`2` (arity 2).
- The record retains DefType, CLR path, member kind (Field/Property), generic definition, arity, element type or key/value type, declaring type, and inherited status. Collection count is exposed separately from Field and Property counts.
- The parser splits generic arguments only at top-level commas, preserving nested generic argument signatures. Unknown generic definitions or malformed/arity-mismatched signatures remain unclassified.
- Collection metadata is DLL-only. It must not be interpreted as XML `li` evidence, Def reference validation, a custom-loader schema, or a writable field. No UI or automatic XML insertion behavior changed.
- Synthetic tests cover nested collection element type, inherited field provenance, and a Dictionary property. These tests validate metadata extraction only; they do not use official RimWorld binaries.
- No official Core/DLC XML or Assembly-CSharp.dll was scanned and no in-game loader test was run. No `confirmed_xml_writable` evidence was added.

## 2026-12-28 CLR collection report contract

- Markdown now has a dedicated section for CLR collection candidates, separate from XML sample leaves and ordinary CLR Field/Property candidates.
- JSON exports the same inventory as `DllCollectionCandidates`; each row carries DefType, member path and kind, generic definition/arity, element or key/value type, DeclaringType, inherited status, and the fixed evidence label `仅在 DLL 中观察到`.
- This report shape is metadata provenance only. It does not establish XML `li[]`, dictionary child-name mapping, a custom loader's parsing semantics, XML writeability, roundtrip success, or game loading.
- A synthetic report test checks the separation of collection candidates from XML sample `Rows`. The fixture is not an official RimWorld assembly or XML corpus.


## 2026-12-29 custom XML loader signature inventory

- GameAssemblyFieldCatalog now enumerates metadata methods named LoadDataFromXmlCustom and retains only the exact signature System.Void LoadDataFromXmlCustom(System.Xml.XmlNode). Records include declaring CLR type, return and parameter types, generic parameter count, public visibility, and static status.
- The scan reads ECMA-335 metadata only; it does not load or execute the assembly, invoke the method, inspect method bodies, or infer how child XML nodes are interpreted. The inventory is DLL-only evidence, not a parser schema or XML-writability proof.
- JSON exports a separate DllCustomXmlLoaders array; Markdown has a dedicated section. These records are not merged into XML sample Rows, scalar Field/Property candidates, or collection candidates.
- Synthetic fixture tests include one exact XmlNode overload and a same-name string overload; only the exact signature is inventoried. The fixture is not an official RimWorld binary.
- Public RimWorld Wiki documentation describes the custom loader route and a StatModifier example. This is external documentation/sample evidence, not a scan of the user's installed Core/DLC binaries. No field is promoted to confirmed XML-writable.
- Remaining gaps: custom method implementations and invocation behavior, constructors, custom loader-to-XML path association, actual Core/DLC samples, and game-loader roundtrip.

## 2026-12-30 CI 失败根因与修正

Run #467（HEAD `bfd6919c`）完成 Restore 与 Release Build，但测试为 177 passed / 2 failed。两项失败均因自定义 Loader 签名扫描器将 ECMA-335 的 `PrimitiveTypeCode.Void` 格式化为非规范名称，无法命中要求的 `System.Void`。已在元数据签名提供器中显式映射为 `System.Void`。该项属于 DLL 元数据识别正确性，不是 XML 可写性证据。修正后的 CI 尚待运行；不得把失败的 Run #467 视为通过。

## 2026-12-31：XML ClassContext ↔ Loader 的精确名称关联

- 新增报告关联只使用样本中显式 Class 属性值与 CLR Loader DeclaringType 的序数完全相等比较。
- 匹配记录仍保留样本证据与 DLL 签名证据两个等级；GameLoadVerified 固定为 false。
- 未实现短类名解析、程序集别名解析、父类/接口继承推断、运行时 Class 解析或 Loader 方法体语义分析。没有匹配不表示没有自定义解析器；匹配也不表示方法必然被调用。
- 测试使用合成程序集与合成 XML，不能计入官方游戏字段覆盖数。

## 2027-01-01 CLR type hierarchy inventory

- `GameAssemblyTypeCatalog` records type identity, BaseType, implemented interface names, nested declaring type, generic arity, visibility, abstract/sealed/interface flags from one exact PE byte snapshot.
- Its assembly identity contains file name, CLR assembly name/version, module MVID and SHA-256. These identify the inspected artifact, not the RimWorld product build or active runtime assembly.
- Type existence and inheritance are DLL-only metadata evidence. A type's presence, public visibility, or assignability inferred from a partial metadata graph does not prove XML Class support.
- Synthetic fixtures cover one abstract base, one sealed derived type and one implemented interface. No official game assembly or DLC XML was scanned in this change.
- Keep XML Class-to-member compatibility as unverified until the target member's expected CLR type, full base/interface closure, assembly resolution and game loader behavior are independently established.