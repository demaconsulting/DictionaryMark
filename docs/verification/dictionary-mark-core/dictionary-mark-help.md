## DictionaryMarkHelp

The `DictionaryMarkHelp` unit is verified with unit tests in `DictionaryMarkHelpTests.cs`. The tests build the library
catalog from the cards embedded in the library assembly, validate it, scan it for command-line text, and compose it
with small host sources held in memory, asserting on the roots, the validation result, and the problems reported. The
composition of a host catalog with an overlay is also verified through the public API alone by the system scenario
**HelpCardsHostImportsAndExtends** (see *DictionaryMarkCore Verification Design*).

### Verification Approach

`DictionaryMarkHelp` is tested with its real dependency, DemaConsulting.HelpCards, which reads, validates and composes
the cards; nothing is mocked. The validation uses the HelpCards test helper `HelpCardValidator` with warnings treated as
errors and the DictionaryMark rule `NoCommandLineTextRule` (see *Test Support*), which reports a card that names the
`dictionarymark` tool or a command-line option, or that has a command example. Host sources are created with
`HelpSource.FromFiles` from card text held in memory, and the library cards are read from the embedded resources of the
assembly.

### Test Environment

No environment setup beyond the standard test runner: the cards are embedded resources of the library assembly.

### Acceptance Criteria

- All unit tests in `DictionaryMarkHelpTests.cs` pass with zero failures.
- All requirements linked to the `DictionaryMarkHelp` unit have at least one passing test scenario.
- No tests may be skipped or marked as expected failures.

### Test Scenarios

**DictionaryMarkHelp_Catalog_RootsAreRootIds**: The library catalog must list exactly the root cards of `RootIds`, in
order, and every card must come from the source `dictionarymark-core`. This scenario is tested by
`DictionaryMarkHelp_Catalog_RootsAreRootIds`.

**DictionaryMarkHelp_Catalog_PassesValidation**: The library catalog must pass validation with warnings treated as
errors and the no-command-line rule applied. This scenario is tested by `DictionaryMarkHelp_Catalog_PassesValidation`.

**DictionaryMarkHelp_Cards_ContainNoCommandLineText**: No library card may name the tool or an option or have a command
example; the rule must find the tool name and an option in text that has them, and must not match the product name
DictionaryMark or a Markdown table rule. This scenario is tested by `DictionaryMarkHelp_Cards_ContainNoCommandLineText`.

**DictionaryMarkHelp_Configure_HostCardWithUnknownTag_FailsCatalog**: A host card with a tag outside the purpose-tag
vocabulary must fail the combined catalog with the rule `tag-unknown`. This scenario is tested by
`DictionaryMarkHelp_Configure_HostCardWithUnknownTag_FailsCatalog`.

**DictionaryMarkHelp_Configure_NullBuilder_ThrowsArgumentNullException**: A null builder must be rejected with
`ArgumentNullException`. This scenario is tested by
`DictionaryMarkHelp_Configure_NullBuilder_ThrowsArgumentNullException`.
