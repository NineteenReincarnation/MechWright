# Incremental collection / loader evidence audit — 2026-12-26

## Starting point and repository verification

- Continued from the 2026-12-25 statOffsets custom-map guard.
- Queried recent commits on main. Latest HEAD at inspection: efb9027de5ecf35c4003241df07f3a119b8ba575, an automated build: sync compiled MechWright app [skip ci] commit dated 2026-12-25 18:16:27Z. The preceding source/documentation commit is 9d09b9f3e69f822b721d976dd0038a4c8e06f4c4.
- Re-read FIELD-COVERAGE.md, FIELD-EVIDENCE-LEDGER.md, NativeFieldCatalog.cs, GameAssemblyFieldCatalog.cs, NativeListEditor.cs, and the metadata/list regression tests.
- Push workflow Run #445 for 9d09b9f completed with conclusion success: https://github.com/NineteenReincarnation/MechWright/actions/runs/51827559172. This validates the committed statOffsets guard and synthetic tests, not official game XML or game loading.
- Combined-status lookup by the source SHA returned HTTP 404; the workflow-run endpoint did return the successful push run. No additional status conclusion is inferred.

## Current implementation facts

- GameAssemblyFieldCatalog.MetadataTypeNames already formats generic instantiations as GenericType<arg1,arg2>; this is a string signature formatter only.
- The catalog's normal member traversal deliberately exposes only classified scalar/enum fields and separately enumerated CLR properties. It does not publish a structured collection inventory for List<T> / Dictionary<TKey,TValue>, their generic definition, element/key/value signatures, or owning member.
- Explicit nested metadata traversal remains limited to ThingDef.race and ThingDef.graphicData. Arbitrary collections and comps polymorphic members are not recursively flattened.
- NativeListEditor already provides direct selected-item add/replace/duplicate/move/remove, existing leaf editing, Class editing, and reversible document transforms. The current task is to enrich its evidence/type model, not replace it with a multi-step wizard.
- NativeFieldCatalog now blocks statOffsets from generic scalar insertion while retaining observed leaves as evidence. Do not generalize this special-loader rule to statFactors or other map-looking nodes without independent proof.

## Public-source findings checked on this run

1. The RimWorld Wiki XML/CLR linking guide explains that custom data types can implement LoadDataFromXmlCustom(XmlNode); that behavior is a separate serialization path and cannot be inferred from public fields/properties alone: https://rimworldwiki.com/wiki/Modding_Tutorials/Linking_XML_and_C
2. The XML Def tutorial describes ordinary Def child elements as corresponding to members of the associated Def/object type, and Def references as type-plus-defName resolution: https://rimworldwiki.com/wiki/Modding_Tutorials/XML_Defs
3. A public RimWorld 1.7 modding reference identifies its tested target as 1.7.4981 rev136 and describes examples of 1.7 field placement and custom mapping. It is a third-party reference, not a substitute for the user's installed official Core/DLC files: https://github.com/Kon-on/rimworld-modding-skill/blob/master/references/03-xml-defs.md
4. Public HugsLib log snapshots list concrete installed-file paths under Biotech, Anomaly, and Odyssey, including animal ThingDefs, GeneDefs, PawnKindDefs, HediffDefs, AbilityDefs and SoundDefs. These are corroborating public sample sightings only; they do not provide a complete, reproducible file corpus or a trustworthy build identifier: https://gist.github.com/HugsLibRecordKeeper/cfc81d9c43333bb643f1cc6e346274a7
5. SteamDB's RimWorld DLC depot page exposes an Odyssey data tree and a depot manifest timestamped 2026-06-29/30. This confirms public package/file inventory information, but does not establish the currently installed game build or complete XML contents: https://steamdb.info/depot/294113/

## Evidence classification

- statOffsets/Beauty: public documentation/sample-backed custom mapping behavior; keep it out of ordinary scalar insertion. No new loader-backed editor claim.
- List<T> / Dictionary<TKey,TValue> signatures: DLL-only only when an actual target Assembly-CSharp metadata scan records them. Current repository has generic signature formatting but no structured collection inventory.
- Public sample paths from logs and third-party references: sample-only as external observations; do not merge them into a user's local official scan counts.
- XML Class to actual runtime CLR type resolution: unverified until tied to target-build assemblies and loader behavior.
- No field was promoted to confirmed_xml_writable in this run.

## Concrete next implementation slice

1. Add a bounded CollectionMember inventory, separate from ordinary Field/Property candidates. Record owner Def type, XML/CLR member name, decoded generic signature, generic definition, arity, element type or key/value types, declaring type, inherited status, and whether it came from a Field or Property.
2. Initially recognize only exact generic definitions System.Collections.Generic.List`1 and System.Collections.Generic.Dictionary`2; retain other generic signatures as unknown candidates rather than guessing their semantics.
3. Do not emit XML paths from collection metadata and do not recursively flatten collection elements. The inventory is DLL-only evidence until correlated with official XML samples and loader behavior.
4. Add synthetic metadata fixtures for List<string>, List<custom>, Dictionary<string,float>, inherited collection members, and collection-typed properties; assert stable signatures and declaring-member identity.
5. Correlate sample li[] paths with collection candidates only when package, Def type, full path and Class context are explicit. Keep source file hash and occurrence count.
6. Extend existing NativeListEditor with typed list templates only after sample evidence establishes the item shape. Keep direct inline editing and empty-item omission.

## Limits this run

- No lawful local RimWorld 1.7 installation tree or official Assembly-CSharp.dll was available through the connected GitHub repository.
- No local game-load test or DLC-wide scan was performed.
- No production code or test source was changed in this run; this increment records verified repository state and public-source evidence. No new XML-writable fields and no coverage percentage are claimed.
