# ORIGAMI-046 — 삭제·대체된 시험 (§15.9 규칙 2)

개발 담당 완료 보고에서 옮김(Orchestrator, 리뷰 W-2).

Deleted tests and their replacements (§15.9):
- Catalog/BookLayoutTests (whole file; the static layout is now a shim):
  - F007_AC01_PageLayout → T3 Book1CatalogTests.F007_AC01_B1Layout + BookCatalogTests.EveryPage_KindModelStepFollowTheLayout_ForEveryBook / PageCount_IsTwoPlusSumOfActionsPlusTwo_ForEveryBook
  - ClampToSpread → Book1CatalogTests.F007_AC04_B1ClampToSpread + BookCatalogTests.ClampToSpread_FollowsR010_ForEveryBook
  - ArgumentChecks → BookCatalogTests.PageArguments_OutOfRangeThrow_ForEveryBook + CoverPage_And_Contains_UnknownOrForeignModel
  - The shim itself is tested by V3ShimTests.BookLayout_IsTheB1View.
- Book/BookPagesTests (whole file) → T3 BookPagesV3Tests; the shim is tested by V3ShimTests.BookPages_PageOwnedModels_IsTheB1Page:
  - AllStepDiagrams_MatchContentSection2 → AllStepDiagrams_MatchTheCatalogue_AndContentSection2
  - CompletePages_ShowReferenceStateWhenOwned → CompletePages_ShowReferenceState_WhenReadable
  - ContentsPage_ListsFiveModelsWithOwnershipPriceAndCover → B1Contents_ListsTheFourModelsWithCoverPages + LockedB2_Page0IsContentsWithPriceAndBuy_Page1Sealed
  - Covers_MatchContentTable → Covers_ShowModelData_WhenReadable
  - EveryPage_KindModelAndSealFollowLayoutAndOwnership and NoPagesOwned_SealsEveryModelStepButNotCoversOrFixedPages → EveryPage_OfEveryBook_FollowsTheLayoutAndReadability (rule changed: whole books are owned or sealed)
  - F007_AC02_Plane3IsCreaseStep / Plane6IsStep4Diagram / Tulip21IsTopTwoLayers → F007_AC02_B1Page3IsPlaneCreaseStep / B1Page6IsPlaneStep4Diagram / B6TulipStep4IsTopTwoLayers
  - F007_AC03_AfterBuyingTulipStepHasDiagram → AfterBuying_TheSameBookPagesHaveDiagrams
  - F007_AC03_NewRunTulipCoverShowsNameSilhouettePriceAndBuy and NewRunTulipStepIsSealed → LockedB6_ContentsShowsSilhouettes_AndEveryModelPageIsSealed
  - F007_AC03_SymbolsPageAlwaysVisible → rule changed (a locked book seals page 1): LockedB2_Page0IsContentsWithPriceAndBuy_Page1Sealed
  - Get_IsDeterministic, Get_NullOwnedThrows, LineMagnetAnchors_AreTheTwoLandmarksNamedByTheBookText, Lists_AreReadOnly → same names; Get_PageOutOfRangeThrows → Get_PageOutOfRangeThrows_ForEveryBook; OwnedList_IgnoresNullUnknownAndDuplicateIdsAndIsOrdinal → OwnedList_IgnoresNullUnknownAndDuplicatesAndIsOrdinal
- Economy/EndingRulesTests (all 10 tests: F012_AC01…AC07, InvalidArguments, R018_*) → rule removed (R-018 v2); replaced by T4 Endings/EndingRulesTests (F012_AC01_Endings, F012_AC02_*, C335_*) plus Qa/WorkshopAcSpecQaTests.F012_EndingTable_AC01_AC02.
- Economy/EconomySurfaceTests.EndingRules_Surface and Catalog/CatalogSurfaceTests.EndingCatalog_Surface / EndingDefinition_Surface / EndingIds_Surface → v2 types removed; replaced by T4 EndingsSurfaceTests.
- Catalog/EndingAndTargetTests.Endings_MatchContent8 → rule removed (R-018 v2); replaced by T4 EndingCatalogTests.
- Catalog/ModelCatalogTests.Content5_PopularByDay and Qa/CatalogV2SpecQaTests.Content5_PopularByDay → rule removed (R-015 v2 popular model); replaced by T3 BookCatalogTests.PopularBookByDay_MatchesR015Table and the new CatalogV2SpecQaTests.Content5_PopularBookByDay.
- Economy/PricingTests: F011_AC04_PriceTable30Cells_FromBasePrice, _ByModelAndDay and F011_AC04_PopularByDay → rule removed (R-015 v2); replaced by T4 SaturationPricingTests.F011_AC05_PriceTableAllCells (T9 CatalogCompleteTests to come). SalePriceById_InvalidArguments → SalePrice_InvalidArguments_OfTheV3Overloads, with the shim covered in V3ShimTests.
- Qa/WorkshopAcSpecQaTests: F011_AC04_PriceTable30Cells_AndPopularTable → F011_AC05_PopularBookTable_AndTagPricesFromBasePrices; F012_EndingTable_AC01_AC07 → F012_EndingTable_AC01_AC02.
- Qa/WorkshopEconomyRunQaTests (all 12 7-day plan tests) → rule removed (R-016 v2 7 days, R-018 v2). Replaced by F001RunTests, F001V3QuotaTests, F010F011Tests, F012EndingGameTests and R023RestoreTests; the 12-day full-run scripts are handed to T14.
- Qa/WorkshopFuzzQaTests (RandomCommands_MatchShadowModel_AndReplayDeterministically, Fuzz_CoversSettlementsPiecesAndRunEnds) → rule removed (v2 shadow model). Replaced by F001_AC14_Determinism and the snapshot-unchanged check on every rejection; a v3 fuzz is handed to T14.
- F001RunTests.F001_AC03_SevenNightsCompletesTheRun → rule removed (R-016 v2); replaced by F001_AC03_QuotaFailedOnNight3.

Renamed or rewritten for v3 (same property, new name):
- F001RunTests: AC06 → F001_AC07_ZeroMoneyDuringTheDayIsNotBankrupt; AC07 pair → F001_AC13_*; AC08_Determinism → F001_AC14_Determinism; AC09 → F001_AC15_InvariantsAlongARichRun
- F007F008BookTests: tests renumbered to F007_AC03…AC07 and F008_AC01/AC02/AC03/AC05; F008_AC05_BuyingMakesTheModelACandidate → R013_BuyingABookMakesItsModelsCandidates
- F010F011Tests: F010_AC05_FiveHouses → SixHouses; F011_AC01_PlaneDay1; F011_AC02_DogDay2 and IntermediateMoney → F011_AC02_MixedSales; AC03_AC06 → F011_AC03_AC07; AC05_EmptyDisplay → F011_AC06; R016_Day7Sales → R016_Night12_SalesCountBeforeTheQuota; R016_SettlementUsesTheSaleDayPrice → R016_SettlementUsesTheSettledDaysPopularBook
- F012EndingGameTests: the three v2 tests → F012_AC03…AC08, R018_EndingIsTheEndingRulesResult and R019_EveryCommandButNewRunAndRestoreIsRejectedAfterTheEnd
- Screens: NewFlow_StartsAtNewRunWithoutOverlay… → …WithTheS1LetterAndNoMessages; F012_LastNight… → F012_QuotaFailed_SettlementThenResult_NewRunOrRestore
- Texts and Qa texts: tests renamed to the v3 AC numbers (F011_AC06, F011_AC09, F012_*Bad1)
- Qa: ScreenFlowV2Spec FullSevenDayRun… → FullRun_ByKeysOnly_ThroughQuotaReceiptResultRestoreAndNewRun; WorkshopRejectionOrder BuyPage_* → BuyBook_*; BookPagesV2Spec F007_AC03_…BuyTulip → …BuyB6; CatalogV2Spec page-layout tests → *_B1

