# Incremental metadata implementation — 2026-12-22

## Starting state

- Verified current `main` at `2e9081119d4b47a7a9f2c64708d2059193166bf8`.
- Re-read `GameAssemblyFieldCatalog.cs`, its synthetic metadata tests, `FIELD-COVERAGE.md`, and `FIELD-EVIDENCE-LEDGER.md`.
- The previous audit's two concrete gaps were still present: no CLR Property inventory and lossy array signature formatting.

## Implemented in this increment

- Added a separate `Property` metadata record and per-Def-type property inventory. It records declaring type, inheritance relative to the scanned Def root, getter/setter presence, and each accessor's public-instance visibility independently.
- Property signatures are decoded from Property metadata. Properties are not merged into scalar Field candidates or Inspector quick-insert entries.
- Added an explicit array signature formatter distinguishing SZArray `T[]`, rank-one non-vector `T[*]`, rank-two `T[,]`, and rank-three `T[,,]`. General array signatures now preserve `ArrayShape.Rank`.
- Added synthetic metadata tests for public get/set, getter-only, private setter, inherited property, and array signature formatting / invalid ranks.

## Evidence boundaries

- This is a metadata inventory improvement only. CLR property/accessor visibility is **DLL-only metadata**, not proof that RimWorld's XML loader can write the property.
- Synthetic test fixtures do not represent the official RimWorld 1.7 `Assembly-CSharp.dll` or any DLC Def XML.
- No field was promoted to `confirmed_xml_writable`. No official Core/DLC scan or in-game load was performed in this environment.
- Collection traversal, polymorphic `CompProperties`, external-assembly inheritance, full Def roots, and XML Class binding remain incomplete.

## Validation

- GitHub Actions push workflow for this commit is the authoritative build/test result; record it after completion.
- Until that run completes, source compilation and test results are pending.

## Next priority

1. Validate this change on Windows CI and fix any metadata API/compiler issues.
2. Add property inventory to the audit/report output as a separate DLL-only section, without changing XML sample rows.
3. Add fixture coverage for properties declared on nested metadata types and accessors inherited from a base type.
4. Resume actual lawful Core + DLC scan provenance and loader-backed field promotion.
