# MechWright field metadata audit — 2026-12-29

## Scope and starting point

Continued from the 2026-12-28 collection evidence report. The starting main HEAD was 97d53278de2caf8cf85227881571bdd724520cdb. Existing independent inventories for CLR fields, properties, and bounded generic collections were retained.

## Implemented

- Added a separate CustomXmlLoader metadata record.
- The PE metadata reader scans method definitions and records only exact System.Void LoadDataFromXmlCustom(System.Xml.XmlNode) signatures.
- Each record retains declaring type, method name, return type, parameter types, generic parameter count, public visibility, and static status.
- Added CustomXmlLoaders to the catalog.
- Markdown exports a dedicated custom XML Loader signature section.
- JSON exports a separate DllCustomXmlLoaders array with evidence fixed to 仅在 DLL 中观察到.
- Synthetic tests cover an exact XmlNode signature and ensure a same-name string overload is not mistaken for the documented entry point; report tests verify JSON/Markdown separation.

## Evidence interpretation

This is a method-signature inventory from a PE metadata scan. It does not execute or inspect method bodies, prove that the loader is invoked, reveal how it interprets XML children, identify the XML path that supplies an instance, or establish that any field is XML-writable. The fixture assembly used by automated tests is not official RimWorld data.

Public documentation describes the custom loader mechanism and a StatModifier example: [RimWorld Wiki — Linking XML and C](https://www.rimworldwiki.com/wiki/Modding_Tutorials/Linking_XML_and_C) and [Def classes](https://rimworldwiki.com/wiki/Modding_Tutorials/Def_classes). These are documentation/sample evidence only. No official Core/DLC XML or Assembly-CSharp.dll was supplied or scanned during this run.

## Four-level evidence status

| Evidence level | This run |
| --- | --- |
| Confirmed XML-writable | 0 new fields |
| Observed in XML sample | 0 new official samples |
| Observed in DLL metadata | New custom-loader signature inventory capability; actual official count unknown |
| Unverified | Method behavior, XML path/Class binding, DLC-specific use, game load and roundtrip |

## Not covered

- Method body semantics and custom parsing rules.
- Mapping loader types to XML paths and Class contexts.
- Constructors and object instantiation behavior.
- Full Core + Royalty + Ideology + Biotech + Anomaly + Odyssey XML/DLL scan.
- Official game-loader import/edit/export/reload tests.
- Full unit dependency graph, Def references, texture/sound assets, and all nested polymorphic structures.

## Next priority

1. Bind custom-loader metadata to observed XML Class contexts without inferring behavior from names alone.
2. Add actual official installation scan evidence when available, preserving package/path/hash provenance.
3. Add an explicitly labeled unknown/unverified category for candidate XML structures and continue specialized editors only after sample and loader evidence agree.
4. Verify CI for this source commit before considering implementation accepted.

## 2026-12-30 CI failure and correction

- Rechecked push workflow Run [#467](https://github.com/NineteenReincarnation/MechWright/actions/runs/52579749905) for HEAD `bfd6919c30c84b496510e68b1e6857cad96220e6`.
- Restore and Release Build succeeded (0 build errors); Tests failed: 177 passed, 2 failed.
- Both failures were the custom-loader fixture assertions. The metadata signature provider did not map ECMA-335 `PrimitiveTypeCode.Void` to canonical `System.Void`, so the exact custom-loader signature filter silently omitted valid methods. This is a scanner defect, not an environment failure.
- Corrected `MetadataTypeNames.GetPrimitiveType` to return `System.Void` for `PrimitiveTypeCode.Void`. Existing exact-signature tests exercise the corrected branch; no XML field was promoted.
- The correction commit requires a new CI run. It has not been built or tested locally in this automation run, and no official game assembly was available for a production count.