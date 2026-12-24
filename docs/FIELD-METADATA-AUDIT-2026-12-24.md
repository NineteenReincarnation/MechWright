# Incremental metadata audit — 2026-12-24

## Starting point

- Verified main HEAD: bf1bdb3b5346877de05f0f2fc5aeb5c32b38c572.
- Re-read GameAssemblyFieldCatalog.cs, FieldCoverageReport.cs, metadata/report tests, FIELD-COVERAGE.md, and FIELD-EVIDENCE-LEDGER.md.
- Report/test follow-up Run #435 completed successfully for b4b3850.
- Runs #436–#438 were cancelled because rapid consecutive documentation commits superseded them; no source/test failure is implied by those cancellations.

## Verified gap

The Property catalog handled direct properties on each Def root and its same-module base chain, but did not traverse the two explicitly supported nested object branches (race and graphicData). Nested CLR properties were therefore absent even though nested CLR fields were catalogued.

## Implemented

- Property scanning now recursively inspects nested types reached through the explicit race / graphicData branches.
- It follows either a Property or Field reference for those two named branches, because the nested object may be exposed as either CLR member kind.
- Nested paths retain their parent prefix and declaration identity. Inherited status is evaluated relative to the current nested branch root (for example RaceProperties), so a direct property on RaceProperties is not mislabeled as inherited from ThingDef.
- Same-module base types are resolved through the metadata type map. Cross-assembly TypeReference resolution remains intentionally unsupported.
- Generic collections, arbitrary object graphs, polymorphic comps, and unknown nested branches are not flattened.

## Tests added

- Synthetic fixture verifies race/NestedValue.
- Synthetic nested base fixture verifies race/InheritedNestedValue retains its declaring type and inherited flag.
- This is a synthetic PE metadata test, not an official RimWorld assembly or XML Loader test.

## Evidence and validation

- No field/property is promoted to confirmed_xml_writable.
- No official Core/DLC XML or Assembly-CSharp.dll was available in this run.
- The previous report/test change passed Run #435; the new source/test change requires its own CI result.
- The four evidence states remain distinct: confirmed XML-writable, sample-only, DLL-only, unverified.

## Next slice

1. Complete CI for this source/test change.
2. Add bounded generic collection metadata records (element/key/value type only; no guessed XML insertion).
3. Correlate each XML Class context with the exact runtime class and source package.
4. Add import-edit-export-reload tests for nested list members, preserving ParentName, Inherit, MayRequire, Class, comments, unknown attributes and ordering.
5. Run an actual lawful Core + all-installed-DLC scan when an installation is available.
