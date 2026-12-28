# Changelog

All notable changes to the `ZeroUI.*` package family are documented in this file.

`ZeroUI` is versioned independently from `ZeroPlatform`: the single source of truth is
`<VersionPrefix>` in `Directory.Build.props`, and releases are published from `kzxl/ZeroUI`
by pushing a `v<VersionPrefix>` tag. See `.project-rule.md` §1.

## Unreleased

### Dropdown Toggle Fix
- **WinForms dropdown editors**: Clicking an editor while its popup is open now closes the popup instead of immediately reopening it. `DropDownHost` recognizes the mouse press that dismissed the popup (`IsDismissedByOwnerPress`) and ignores the reopen request until that press is released.
- **`ZComboBox`, `ZSearchLookUpEdit`, `ZMultiSelect`**: Popups toggle on left mouse down, matching the other dropdown editors. `ZMultiSelect`, `ZCalcEdit`, and `ZTreeListLookUpEdit` now use `DropDownHost.ShowDropDown` positioning.
- **`ZTreeListLookUpEdit`**: Fixed a `NullReferenceException` thrown by the constructor. Added `DropDownToggleTests`.

### ComboBox Visual Consistency
- **WinForms `ZComboBox`**: Frame now renders through `PaintHelper.DrawRoundedSurface` across the full client area (previously inset by 1px), so its edges align with sibling editors; hover border uses `PrimaryHover`.
- **Composite controls**: `ZFilterControl`, `ZPropertyGrid`, `ZPdfViewer`, `ZCronEditor`, `ZImageComboBoxEdit`, `GridDesignerForm`, and `ChartWizardForm` now embed `ZComboBox`; `ZMruEdit` uses a themed text box with the shared `ComboListControl` popup. `MenuItemComboBox` keeps its public `ComboBox` contract and is painted with the same frame and list style.
- **`ZComboBox`**: Typing selects the matching item (highlights it while the list is open); characters typed within one second form a prefix, and repeating a character cycles through its matches.
- **`ZComboBox`**: Arrow, Enter, and Escape keys now work while the list is open (`DropDownHost.PopupKeyDown`), and static configuration events are released on dispose. `ZFilterControl` and `ZPropertyGrid` dispose replaced rows on rebuild.
- **Text and check inputs**: `ZCronEditor`, `ZFilterControl`, and the `ZPropertyGrid` search box and boolean editor now use `ZTextBox` and `ZCheckBox`. The popup text boxes of `ZCheckedComboBox` and `ZColorPicker` follow the active theme.
- **`ZTextBox`**: The inner text box now matches the frame background and follows `Font`, the placeholder is visible (it was covered by the inner text box), and read-only boxes no longer show the clear button; heights of 28 px or less use compact padding. `ZTextBox`, `ZCheckBox`, and `ZCronEditor` release static event subscriptions on dispose.
- **`GridDesignerForm`, `ChartWizardForm`**: Fixed an `InvalidOperationException` (`SplitterDistance`) that prevented both dialogs from opening.
- **`PropertyModel`**: Enum values selected in a property grid dropdown are now written back to the target object.
- **WinForms Demo**: Replaced native `ComboBox` instances (notification delivery mode, layout priority, pivot summary) with `ZComboBox`, and native `TextBox` instances in the layout showcase with `ZTextBox`.

### P2 Advanced Controls & Design-Time Expansion (Wave 8)
- **`ZScheduler` Full Engine (`ZeroUI.Core.Editors` + WF/WPF `ZScheduler`)**: Added `SchedulerRecurrenceFrequency`, `SchedulerRecurrenceRule`, `SchedulerResource`, `SchedulerReminderInfo`, bounded `SchedulerRecurrenceEngine.ExpandOccurrences`, `FilterByResource`, and `GetDueReminders`; implemented CRUD (`CreateEvent`, `UpdateEvent`, `DeleteEvent`, `MoveEvent`, `ResizeEvent`), resource grouping, all 5 views (`Day`, `Week`, `WorkWeek`, `Month`, `Agenda`), reminder triggers, and wired all events cleanly (removing `CS0067` suppressions). Added `SchedulerEngineWave8Tests` and `SchedulerWave8Tests`.
- **`ZPivotGrid` Advanced Analytics (`ZeroUI.Core.Pivot` + WF/WPF `ZPivotGrid`)**: Added `Custom`, `RunningTotal`, `PercentOfRowTotal`, `PercentOfColumnTotal`, and `PercentOfGrandTotal` summary modes, row-axis `TopValueCount` + `TopValueShowOthers` (`"Others"` rollup), `CustomSummaryEvaluator`, `EnableDrillDown` + `GetDrillDownRecords`, `FormatRules`, and `ExportToCsv()`. Added `PivotEngineWave8Tests` and `PivotGridWave8Tests`.
- **`ZVGrid` Vertical Multi-Record Grid (`ZeroUI.Core.Data` + WF/WPF `ZVGrid`)**: Added `VGridRowDefinition` and cross-platform `ZVGrid` supporting auto-generated rows, `SelectedObject` and multi-record `ItemsSource`, collapsible category rows, inline editing with `CellValueChanged`, and dynamic theme sync. Added `VerticalGridWave8Tests`.
- **Design-Time Expansion (`ZeroUI.WinForms.Design` + `ZeroUI.Wpf.Design`)**: Added `ZRibbonDesigner`, `ZDockManagerDesigner`, `ZLayoutControlDesigner`, `ZSchedulerDesigner`, and `ZVGridDesigner` action lists/designers; registered metadata for 16 additional WPF controls in `ZeroWpfMetadataProvider` and added Scheduler/VerticalGrid sample generators to `DesignDataFactory`.

### P1 Enterprise Shell, Navigation & WPF TreeList Parity (Wave 7)
- **`ZLayoutControl` Enhancement & WPF Parity**: Added tabbed group metadata, runtime `IsCustomizationMode`, `ReorderGroup`, `ReorderItem`, `ResetLayoutToDefaults`, themed `ShowCustomizationDialog()`, and extended JSON round-trip persistence (`columns`, `expanded`, `isTabbed`, item `visible`/`columnSpan`) on WinForms; added full-parity WPF `ZLayoutControl` in `ZeroUI.Wpf.Common`. Added `LayoutControlWave7Tests`.
- **`ZRibbon` Enterprise Suite & WPF Parity**: Added Quick Access Toolbar, Backstage View overlay, non-destructive MDI `MergeRibbon`/`UnmergeRibbon`, and `ZRibbonStatusBar` on WinForms; added full WPF `ZRibbon` and `ZRibbonStatusBar` in `ZeroUI.Wpf.Ribbon` with unified XAML namespace registration. Added `RibbonWave7Tests`.
- **Tabbed Document MDI (`ZDocumentHost` & `ZDockManager`)**: Hardened WinForms `ZDocumentHost` (fixed `ThemeChanged` leak), added `DocumentWorkspaceMode`, cancellable `DocumentClosing`, `DocumentClosed`, `CloseAllDocuments`/`CloseOtherDocuments`, and `SaveDocumentLayoutJson`; added WPF `ZDocumentHost` and `AddDocument`/`CloseDocument`/`SetAutoHide`/`FloatPanel` helpers on both `ZDockManager` implementations. Added `DockingWave7Tests`.
- **WPF `ZTreeList` Feature Parity**: Split WPF `ZTreeList` into partials (`DataBinding`, `Editing`, `DragDrop`, `Summaries`, `FindExport`) with self-referencing data binding, lazy load hook, inline editing, cycle-safe reparenting, summary footer + rollups, find/CSV/layout JSON, and `BeginUpdate`/`EndUpdate`. Added `WpfTreeListWave7ParityTests` and `Wave7And8_EnterpriseShellAndDataControls_ExistOnBothFrameworks`.

### P0 Control Standardization & Parity Closure (Wave 6)
- **Conditional Formatting (`ZeroUI.Core.FormatRules` + WF/WPF `ZGrid`)**: Extended `ConditionOperator` with `NotContains`, `StartsWith`, `EndsWith`, `TextEqual`, `TextNotEqual`, `TopN`, `BottomN`, `AboveAverage`, and `BelowAverage`; added `FormatIconSetStyle` (`TrafficLights3`, `Arrows3`, `Flags3`, `RatingStars`), `ColumnRuleStats`, `IsBold`, `DataBarColor`, and `RefreshFormatRuleStats()`; wired `ApplyFormatRulesToBuffer`, custom data bar colors, and vector icon rendering into both WinForms and WPF `ZGrid`. Expanded `FormatRuleEngineTests` (`723/723` Core).
- **WPF `ZGrid` P0 Parity**: Added `ZGrid.MasterDetail.cs`, `ZGrid.AutoFilter.cs`, and `ZGrid.CardView.cs` plus `ShowCheckBoxSelectorColumn`, `GetLeadingGutterWidth()`, `GetSelectedRowIndices()`, `SelectAll()`, `ClearSelection()`, `BestFitColumn()`/`BestFitColumns()`, `GridViewType` (`CardView`/`TileView`) rendering, inline Master-Detail expansion, and `IRepositoryItem` / `CustomRowCellEdit` dispatch. Added `WpfGridWave6ParityTests`.
- **WinForms `ZForm` Skinnable Chrome**: Added `ZForm` inheriting `BaseForm` and implementing `IZeroSkinnable` with custom drawn title bar, subtitle, vector caption buttons, `WM_NCHITTEST` border resize/drag, `TitleBarContent` slot, and local/global skin sync mirroring WPF `ZWindow`. Added `WinFormsZFormTests`.
- **Editors Standardization & 8 Ported WPF Editors**: Added opt-in `AllowActivation` on WinForms `DropDownHost`; hardened WinForms `ZMemoExEdit`, `ZMruEdit`, `ZPopupContainerEdit`, `ZImageComboBoxEdit`, and `ZCheckedListBox` to eliminate anonymous `ThemeChanged` lambda leaks and standardize popup/validation state. Upgraded WPF `ZComboBox` to `IZeroEditor`; ported `ZCalcEdit`, `ZCheckedListBox`, `ZImageComboBoxEdit`, `ZMemoExEdit`, `ZMruEdit`, and `ZPopupContainerEdit` into `ZeroUI.Wpf.Editors` and `ZGridLookupEdit` / `ZTreeListLookUpEdit` into `ZeroUI.Wpf.Data/LookupEditors` (`namespace ZeroUI.Wpf.Editors`). Added `EditorsStandardizationTests`.
- **Core Composite Control Upgrades (Non-Breaking)**: Replaced thin stubs with full implementations for `ZPopover` (WF/WPF), `ZCardView` (WF/WPF), `ZMasterDetail` (WF/WPF), `ZRichTextViewer` (WF/WPF), and WinForms `ZFacetedFilterBar` (with non-breaking `Key`/`Label`/`Count`/`IsSelected` properties on `ZeroUI.Core.Workflow.Facet`). Added `CoreErpControlsUpgradeTests`.
- **Specialized Stub Hygiene & Parity Guards**: Annotated 52 WinForms and 52 WPF unfinished specialized stub controls with `[EditorBrowsable(EditorBrowsableState.Never)]` (and `[ToolboxItem(false)]` on WinForms), preserving public API compatibility; added `Wave6_PortedWpfEditors_ExistOnBothFrameworks` and `Wave6_SpecializedStubs_AreHiddenFromToolboxAndIntelliSense` to `ControlParityInspectionTests` (`470/470` Desktop).

### Modular Demos, CI Benchmarks & Pre-Release Verification (Wave 5 — PR #27 + Wave 5B)
- **Modular Demo Decomposition (PR #27, `c4668bf`)**: Decomposed `demo/WinformDemo/Forms/MainForm.cs` (`9,201 -> 1,236` LOC, 9 partials) and `demo/WpfDemo/MainWindow.xaml.cs` (`2,800 -> 1,113` LOC, 5 partials); scrubbed 8 legacy third-party brand strings from demo comments/labels.
- **CI Performance Regression Gates**: Added `tests/ZeroUI.Core.Tests/Wave5PerformanceRegressionTests.cs` covering 100k row filter+sort throughput (`< 2,500 ms`), hot-path cell read allocation budget (`<= 64 B/cell`), 1,000 viewport scroll computations (`< 100 ms`), and idle `ZeroRuntime` wakeup guard.
- **Packaging & Dual-Mode Check**: Verified `dotnet pack ZeroUI.slnx -c Release --no-restore` generates all **21/21** `ZeroUI.*.3.1.0.nupkg` packages cleanly with `<VersionPrefix>` held at `3.1.0` (awaiting explicit approval to bump/tag `v4.0.0`) and confirmed standalone `UseLocalZeroPlatform=false` MSBuild evaluation.

### Full WinForms & WPF Parity (Wave 4 — PR #24, #25 + Wave 4C)
- **WPF `ZGrid` Parity (PR #24, `15411ac`)**: Added 11 modular partial files (`SuspendUpdate`, `Layout` via Core `GridLayoutSerializer`, `FindPanel`, `FilterPanel`, `Unbound`, `FormatRules`, `CustomDraw`, `NewItemRow`, `RowPreview`, `EditForm`, `Export` CSV + `PdfSimpleWriter` PDF) with zero-alloc render guards and `WpfGridWave4ParityTests`.
- **Shared `CurveMath` & First 10 WinForms Media Controls (PR #25, `8fb0ee4`)**: Extracted Fritsch-Carlson `CurveMath` to `ZeroUI.Core.Media` and ported `ZColorWheel`, `ZCurveEditor`, `ZDominantPalette`, `ZHistogramScope`, `ZCropBox`, `ZMaskGizmoOverlay`, `ZMiniMapNavigator`, `ZWatermarkOverlay`, `ZAnnotationCanvas`, and `ZMeasurementRuler` to `ZeroUI.WinForms.Media`.
- **Remaining 9 WinForms Media Controls & Parity Gate (Wave 4C)**: Ported `ZCompareViewer`, `ZFilmstripScroller`, `ZThumbnailGrid`, `ZBatchTaskQueue`, `ZExifTelemetryCard`, `ZHistoryTimeline`, `ZTokenPatternEditor`, `ZAudioWaveform`, and `ZVideoPlayer` to `ZeroUI.WinForms.Media`. Added `ControlParityInspectionTests.MediaCluster_FullControlParity_WinFormsAndWpf` asserting zero missing WinForms Media controls.

### Document, Media, Command & Industrial AI Controls (Wave 3.5C — PR #22 + Wave 3.5C-UI)
- **Core Engines (PR #22, `b0b243b`)**: Added pure-BCL `AiWritingEngine`, `AiPromptTemplateEngine`, `ScadaCopilotEngine`, and `AiCommandIntentEngine` in `ZeroUI.Core.AiMl` with guardrail integration, deterministic offline fallbacks, alarm flood clustering, SOP hint matching, and destructive-command confirmation detection.
- **WinForms & WPF Parity Controls**: Added `ZAiWritingBehavior`, `ZVoiceInputButton` (`ZeroUI.*.Editors`), `ZAiOcrCapturePanel` (`ZeroUI.*.Media`), `ZScadaCopilotStrip` (`ZeroUI.*.Industrial`), `ZAiCommandPalette` (`ZeroUI.*.Overlays`), and `ZPromptStudio` (`ZeroUI.*.Documents`). Added `Wave35cAiEnginesTests` and `Wave35cAiControlsDesktopTests`.

### AI Behaviors & Diff Review Overlay (Wave 3.5B — PR #20 + Wave 3.5B-UI)
- **Core Engines (PR #20, `3fc11c2`)**: Added pure-BCL `SmartSearchEngine` and `SmartPasteEngine` in `ZeroUI.Core.AiMl` with optional `IZeroAiClient` + `ZeroAiGuardrailPipeline` integration, deterministic offline parsing, and `ToDiffItems` conversion.
- **WPF `ZGrid` Expression Filters**: Added `ColumnFilters`, `SetColumnFilter`, `ClearColumnFilter`, and `ClearAllColumnFilters` to WPF `ZGrid` backed by Core `GridFilterEngine` alongside existing distinct-value filters.
- **WinForms & WPF Parity**: Added `ZSmartSearchBehavior` (`ZeroUI.*.DataGrid`), `ZSmartPasteBehavior` with atomic `UndoLastPaste()` (`ZeroUI.*.Editors`), and themed `ZAiDiffReviewOverlay` (`ZeroUI.*.Overlays`) using Wave 2 semantic tokens and vector icons. Added `Wave35bAiEnginesTests` and `Wave35bAiBehaviorsDesktopTests`.

### API & Cluster Standardization (Wave 3.6 — PR #17, #18 + Wave 3.6C)
- **Legacy Alias Cleanup (PR #17, `7bc6171`)**: Pruned 44 remaining empty subclass aliases across 37 files, canonicalized WPF `ZGanttControl` -> `ZGantt` (`ZGantt.cs`), updated demo callers, and appended a Wave 3.6A addendum to [`docs/MIGRATION_V4.md`](docs/MIGRATION_V4.md).
- **Cluster Realignment & 8-Cluster Parity Tests (PR #18, `95a48a1`)**: Realigned all 5 misplaced controls so WinForms and WPF match by package (`ZGridCard` & `ZPagination` -> `Common`, `ZHeatmap` -> `Charts`, `ZRangeControl` & `ZFacetedFilterBar` -> `Editors`), moved the `ZGridCard` BAML style into `ShellAndOverlays.xaml`, deleted the duplicate WPF `ZFacetedFilterBar` stub and `ZeroWpfIndustrialStyles.xaml`, and upgraded `ControlParityInspectionTests` to cover all 7 runtime clusters + `Design` with hard naming/placement assertions.
- **Chrome Emoji Cleanup & `.gitattributes` (Wave 3.6C)**: Replaced chrome emoji glyphs with clean labels across flagship `ZPdfViewer`, `ZAiChatBox`, `ZFileAttachmentBox`, and `ZGridSearchBar` controls (WinForms & WPF), and added `.gitattributes` enforcing LF across source/XAML/docs/project files.

### AI Extensions Foundation & Inspector (Wave 3.5A — PR #16)
- **Core Foundation (`ZeroUI.Core.AiMl`, pure BCL)**: Added `IZeroAiClient` (callback-based `StreamAsync` for `netstandard2.0;net462;net8.0;net10.0`), `ZeroAiGuardrailPipeline` (`ZeroAiPiiRedactionGuardrail`, `ZeroAiTokenBudgetGuardrail`, `ZeroAiApprovalPolicy`), and `ZeroAiControlModels` (`SmartPaste*`, `SmartSearchTranslation`, `AiDiffItem`, `AgentRunStep`, `AgentRunTrace`).
- **`ZAgentRunInspector` (WinForms & WPF Parity)**: Added single-HWND owner-drawn WinForms and WPF `ZAgentRunInspector` controls in `ZeroUI.*.Documents` displaying execution steps, latency/token totals, vector status icons, and inline Human-in-the-Loop Approve/Reject actions using 100% Wave 2 semantic tokens. Added `Wave35AiCoreFoundationTests` and `Wave35AiControlsDesktopTests`.

### Core Engines & Monolith Decomposition (Wave 3 — PR #12, #13, #14 + Wave 3D)
- **Shared Core Engines (PR #12, `46e6c33`)**: Extracted pure-BCL `GridFilterEngine`, `GridSummaryEngine`, `GridLayoutSerializer`, and `ProcessMapEngine` into `ZeroUI.Core` (`netstandard2.0;net462;net8.0;net10.0`). Wired WinForms `ZGrid`, WPF `ZGrid.DataOperations` (eliminating per-cell summary string allocations), and WinForms/WPF `ZProcessMap`. Added `Wave3CoreEnginesTests.cs`.
- **WinForms `ZGrid` Split (PR #13, `77563fa`)**: Decomposed `ZGrid.cs` (5,435 lines after 3A) into 6 partial modules (`ZGrid.cs` 657, `DataOperations` 1,453, `Rendering` 1,192, `Input` 1,252, `Editing` 620, `MasterDetail` 452) with zero API or behavioral change.
- **WinForms & WPF `ZProcessMap` Split (PR #14, `aaf85fa`)**: Decomposed WinForms `ZProcessMap.cs` into 4 partials (888 / 1,010 / 1,189 / 311) and WPF `ZProcessMap.cs` into 4 partials (439 / 563 / 799 / 189).
- **Hygiene & AI Blueprint (Wave 3D)**: Stripped 313 empty legacy `#region Backward Compatibility Shims` blocks across `ZeroUI/src/` and published [`docs/architecture/ai-extensions-blueprint.md`](docs/architecture/ai-extensions-blueprint.md) detailing Wave 3.5 AI Extensions & Agentic Controls.

### Design System, Vector Icons & BAML (Wave 2 — PR #8, #9, #10 + Wave 2D)
- **Semantic Tokens & WCAG 2.1 AA (PR #8, `84e7c83`)**: Expanded `ZeroPaletteTokens` to 33 tokens (`OnPrimary`, `OnSuccess`, `OnWarning`, `OnDanger`, `OnInfo`, `SurfaceElevated`, `FocusRing`, `Divider`, `OverlayBackdrop`) and added `ZeroDesignMetrics`. Fixed `ZeroColorUtils.GetBestContrastTextColor` and added `EnsureContrast`; achieved 0 WCAG 2.1 AA failures across all 9 built-in skins. Fixed `ZeroWpfTheme.ApplyPalette` to recompute `OnPrimary` when `PrimaryAccent` falls back to `SecondaryAccent`. Removed duplicate `ControlBase` theme subscription. Upgraded `PaintHelper.DrawFocusRing` to a solid 1.5px anti-aliased ring and wired focus rings + `On*` foregrounds into flagship WinForms/WPF controls.
- **Vector Icons & Chrome Emoji Removal (PR #9, `f95f296`)**: Added `ZeroSvgPaths` (normalized 16x16 SVG paths for every `IconKey`), `MenuIcons.TryGetIconKey`, and `ZeroWpfVectorIcons` (thread-safe frozen `Geometry` cache). Replaced chrome emoji with vector icons across flagship WinForms and WPF `ZSideNav`, `ZEmptyState`, `ZAlertBanner`, `ZToastNotification`, and `ZModalDialog`; softened WPF toast shadow opacity to `0.16`.
- **Compiled WPF BAML Styles (PR #10, `c81ae64`)**: Extracted inline XAML from `ZeroWpfStyles.cs` into 8 compiled BAML `ResourceDictionary` files across `Common`, `Editors`, `Industrial`, and `Media`. Fixed 4 dead `DynamicResource` keys (`TextPlaceholder`, `FocusBorder`, `BorderHover`, `BgDarker`), capped `DropShadowEffect` opacity at `<= 0.16`, replaced `ZInfoBar` emoji/close text with vector `<Path>` elements + `ZeroUI.On*` tokens, tokenized `ZPictureEdit` status dots, and added `PackUriHelper.UriSchemePack` registration + recursive `Style.Seal()`.
- **Flagship Chrome Tokenization & Font Caching (Wave 2D)**: Replaced hardcoded chrome RGB/brush literals with `ZeroTheme.Colors` / `ZeroWpfTheme` tokens across flagship WinForms/WPF `Common` and `Editors` controls (`650 -> 519` occurrences across 4 assemblies, preserving intentional swatches and semantic alpha overlays) and replaced per-paint `new Font(...)` calls with `ZeroFontCache.Get(...)` (`248 -> 170`).

### Performance & Security (Wave 1 — `6f49797`..`e95a3ed`)
- **Core & Runtime**: Replaced reflection-based `ListSource<T>`/`DataFrameSource` cell access and sorting with compiled delegates and `ISpanFormattable` paths; eliminated duplicate timer spawning in `ZeroAnimationClock`; stopped idle 120 Hz wakeups and `timeBeginPeriod(1)` holding in `ZeroRuntime`; bounded `AsyncVirtualGridSource<T>` with LRU eviction and `CancellationToken` propagation; reduced boxing/locking in `ZeroTagEngine`; switched `ZeroTelemetryBus` to immutable copy-on-write subscriber snapshots.
- **Security (`NU1903`)**: Upgraded `ZeroUI.Historian.Sqlite` to `Microsoft.Data.Sqlite 9.0.11` and pinned `SQLitePCLRaw.bundle_e_sqlite3 3.0.3` to eliminate `NU1903` (`GHSA-2m69-gcr7-jv3q` / `CVE-2025-6965`) across all 4 TFMs.
- **WinForms**: Optimized `MemoryDIBSection` (`SetLastError = false`, `SetTextAlign`, 256 px block rounding/shrink, `SelectFont` dedup); added bounded LRU + `FontFamily` disposal + cached height to `ZeroFontCache`; synced `BaseForm` dark DWM titlebar; fixed `ZSideNav` DPI scaling & owned `Font` disposal; distinct `ZButton` Hover/Pressed states & `Region` disposal; optimized `ZGrid` (`_summariesDirty = false`, `CustomDrawCell` guard, in-place `_visibleColWidths` refill, Master-Detail binary search, `AllowCellMerge` ring buffer, deselect HFONT before `DeleteObject`, semantic palette tokens).
- **WPF**: Cleared `_summariesDirty = false`, added `_isSorting` guard and CTS/snapshot safety in `ZGrid.DataOperations`; replaced full-clear `FormattedText` cache with bounded LRU (4,096) + frozen Brush/Pen/checkmark pool + in-place `_visibleColWidths` refill in `ZGrid.Rendering`; gated idle frame updates in `WpfVisualBase` and `ZeroWpfRenderMonitor`; fixed `ZButton` hover/pressed template overlay; added dedicated `ZTextBox` template; fixed `ZDockManager` `ThemeChanged` lifecycle; sealed shared styles in `ZeroWpfStyles.LoadStylesDictionary()` for safe cross-STA reuse.

### Breaking Changes (Wave 1.5 — v4.0 Clean Slate, `a55694f`..`29b0030`)
- Pruned **all 1,113 `[Obsolete]` compatibility shims** across `ZeroUI/src/` (`15` Core types + `5` overloads, `522` WinForms types + `5` `*BackwardCompatibility.cs` files, `512` WPF types + `13` members). See [`docs/MIGRATION_V4.md`](docs/MIGRATION_V4.md) for the complete replacement tables.
- Removed `<NoWarn>$(NoWarn);CS0618</NoWarn>` from all 13 `.csproj` files.
- Migrated `SearchFilterEngine` to `ZeroText.Normalization.VietnameseSearchNormalizer`.
- Removed obsolete `ZeroWpfStyles` C# style aliases and duplicate XAML `<Style>` entries; updated `ZButtonEdit`, `ZIPAddressEdit`, `ZRangeSlider`, `ZTokenEdit`, `ZSpinEdit`, `ZTimeSpanEdit`, and `ZHyperlinkEdit` style targets.
- Removed obsolete `ZSevenSegment` aliases (`ValueText` -> `Value`, `LedColor` -> `SegmentColor`, `Title` -> `Unit`).
- Eliminated all `57` `CS0067` unused event warnings (`33` WinForms, `24` WPF) by adding `protected virtual void On<EventName>(...)` invokers while preserving public events, and removed `2` dead `CS0414` fields (`ZCommandPalette._selectedIndex`, `ZAiChatBox._isInternalScroll`).
- Fixed `GridDesignerForm` XAML export to emit canonical `<z:ZGrid>`.

### Added
- WinForms `ZTreeList`: `BeginUpdate`/`EndUpdate`, `FindNode`, clipboard TSV copy, CSV export, print preview, layout JSON round-trip.
- WinForms `ZPivotGrid`: `BeginUpdate`/`EndUpdate`, CSV export, field layout JSON.
- WinForms editors: `ZImageComboBoxEdit`, `ZMruEdit`, `ZPopupContainerEdit`, `ZMemoExEdit`, `ZCheckedListBox`.
- WinForms shell: `IUICommand`/`UICommand`, `ZBarManager`, `ZDocumentHost`, `ZRibbon.AddCommand`, `ZLayoutControl` layout JSON export/import.
- WinForms `ZPropertyGrid`: `ResetSelectedProperty`, expand/collapse all categories, `SetSearchFilter`.
- `ZSearchLookUpEdit` debounced async suggest helper.
- WinForms `ZScheduler.SaveLayoutToJson` for view/date snapshot.

### Changed
- Added `net10.0` / `net10.0-windows` target frameworks across Core, WinForms, WPF, tests, and demos; suppress WinForms `WFO1000` analyzer noise on .NET 10.
- Normalized WinForms control naming to canonical `Z*` prefix; `Zero*` / unprefixed aliases are obsolete shims that inherit `Z*` directly (`ZTreeNode`, `ZPivotGrid`, `ZPropertyGrid`, `ZListView`, `ZGridLookupEdit`, `ZWizard`/`ZWizardPage`, dock/nav shims, etc.).

- Add `ExportToPdfAsync` for WinForms `ZGrid` / `GridExporter` (headers + row text via Core `PdfSimpleWriter`).
- WinForms grid repository matrix: `RepositoryItemProgressBar`, `ButtonEdit`, `MemoEdit`, `ImageComboBox`, `Sparkline`, `HyperLinkEdit`, `TokenEdit`, `ColorEdit`.

- Expand the WinForms `ZGrid` `RepositoryItem*` matrix with ProgressBar, ButtonEdit, MemoEdit,
  ImageComboBox, Sparkline, HyperLinkEdit, TokenEdit, and ColorEdit repository items.
- WinForms `ZGrid`: attach `AsyncVirtualGridSource` / `ChunkLoaded` with coalesced row-range
  invalidation (Core `"..."` shimmer until chunks load).
- WinForms `ZGrid` AdvBanded incremental layout: `BandRowCount` multiplies logical record height
  (`GetRecordHeight`), table paint places cell text by `ZeroColumn.BandRow`/`BandRowSpan`, and
  hit-test uses record height with `GetBandRowAt` / `GetBandRowAtClientY`. Limitations: sequential
  column X (no per-band-row horizontal reflow), selection fill covers the full record, header/band
  chrome and Card/Tile views are unchanged.
- WinForms `ZGrid.ShowNewItemRow` with `NewItemRowAdding`/`NewItemRowAdded` events.
- WinForms `ZGrid` row preview via `PreviewFieldName` / `RowPreviewContent`.

- `ZeroUI.Core`, `ZeroUI.Core.Adapters`, `ZeroUI.Historian.Sqlite`, both metapackages and all
  16 framework cluster packages (8 per framework) now take their version from
  `ZeroUI/Directory.Build.props` instead of the root `PlatformVersion`. Override for ad-hoc packs
  with `-p:UiVersion=X.Y.Z`.
- Move the optional heavy adapters (`SignalProcessingAdapter`, `ChartGeometryAdapter`,
  `DurableAuditLogger`) out of `ZeroUI.Core` into the new `ZeroUI.Core.Adapters` package, so UI
  consumers no longer transitively pull `ZeroSignal.Core`, `ZeroAudio.Core`, `ZeroGeometry.Core`
  or `ZeroStorage.Core`. Namespaces stay `ZeroUI.Core.*`, so no call-site changes are required.
- Move `D3DNative`, `ZeroD3D11Bridge` and `ZD3DCanvas` (`ZeroUI.Wpf.Rendering`) from
  `ZeroUI.Wpf.Common` to `ZeroUI.Wpf.Industrial`.
- Remove the obsolete `Editors -> Media` forwarding shims from `ZeroUI.WinForms.Editors` and
  `ZeroUI.Wpf.Editors`; reference `ZeroUI.*.Media` directly.
- Prune unused `ZeroGraphics.*` and cross-subsystem project references from `ZeroUI.*.Media`,
  `Charts`, `Data`, `Documents`, `Editors` and `ZeroUI.WinForms.Common`.
- Modernize `ZAiChatBox`: rounded bubbles, table clipboard copy, revised composer button.
- Add `HoverRow` to `ZGridCard` and `GetItemIndexAt` to `ZDescriptions`.
- `ZOcrRoiDialog`: default to Standard English, add `ZOcrRoiDialogStrings` localization reload,
  flow-layout toolbar without overlap or text clipping, and keyboard shortcuts.
- Add a bindable data surface to both `ZGrid` controls: `ItemsSource` plus `AutoGenerateColumns`,
  and a public `RefreshData()`. Sources implementing `INotifyCollectionChanged` or `IBindingList`
  refresh rows in place; the active grouping, sort, viewport offset and selection survive the
  mutation, and a refresh requested during an in-flight async sort is replayed when that sort
  lands. Non-`IList` enumerables (LINQ projections) are mirrored into a typed `List<T>` and
  re-evaluated on refresh. `SetDataSource` overloads keep their previous behavior.
- `ZeroUI.WinForms.Data` `ZGrid` now publishes an accessibility tree: the control reports as a
  table (a list in card/tile views) with a column-header strip and one row object per visual row,
  each row exposing named, bounded, selectable cells. Read-only and selected states are reported,
  and a writable cell accepts `Value` assignments through the bound source. Adds
  `VisibleColumnCount`, `IsGroupRow`, `GetCellText` and `GetRowText` for that purpose. `ZeroColumn` gained
  `AccessibleName` and `AccessibleDescription`, which the header, cell and group-row names honour, and the static
  `ZGrid.AccessibilityEnabled` switch falls back to the default control object for the whole process. MSAA change
  notifications are not pushed: .NET's WinForms does not expose the notification API publicly, so assistive
  technologies re-query the tree.
- `ZeroUI.WinForms.Data` `ZGrid` gained a two-level owner-draw layer: `RowStyle` and `CellStyle` recolour a row or
  a single cell and still let the grid paint it, while `CustomDrawCell`, `CustomDrawColumnHeader`,
  `CustomDrawGroupRow`, `CustomDrawFooterCell`, `CustomDrawCard` and `CustomDrawEmptySpace` take over a region's
  interior through `IZGridDrawTarget` and report `Handled`. Gridlines and borders stay with the grid, the event
  arguments are recycled per frame, and a grid with no handlers pays one null check per region.
- WinForms `ZGrid` applies `ConditionalRules` / `FormatRules` during paint via `FormatRuleEngine`
  and `CellStyleToken` (highlight, color-scale, data-bar) for visible cells only.
- `ZeroUI.WinForms.Data` `ZGrid` gained `BeginUpdate()`/`EndUpdate()`/`IsUpdating`. Inside a block the structure
  refresh from `ItemsSource` mutations, the scrollbar recalculation, the master-detail layout pass and every
  partial repaint are coalesced into one flush when the outermost `EndUpdate` exits; deferred repaint rectangles
  are unioned and promoted to a full repaint if the viewport moved meanwhile. Blocks nest, and surplus
  `EndUpdate()` calls are clamped instead of throwing.
- `ZeroUI.WinForms.Data` `ZGrid` separates targeted refresh from full rebuild: `RefreshCell`, `RefreshRow`,
  `RefreshHeader`, `RefreshColumnHeaders` and `RefreshCard` take data-source or view indices and repaint only the
  affected geometry, `GetVisualRowForModelRow` exposes the inverse of `GetModelRowIndex` for the current viewport,
  and new `RowCountChanged` / `DataSourceChanged` events report structural change without polling.
- WinForms `ZGrid` unbound columns: `ZeroColumn.IsUnbound` / `UnboundExpression` (`{FieldName}` placeholders)
  plus `CustomUnboundColumnData` and `GetModelCellDisplayText`.
- WinForms `ZGrid` overlay find panel: `ShowFindPanel`/`HideFindPanel`, `FindNext`/`FindPrevious`
  over visible cell text, and Ctrl+F to open the panel.
- WinForms `ZGrid` filter summary bar: `ShowFilterPanel` lists active auto-filter / column-filter
  criteria as chips with a `ClearFilters` action.
- `ZeroUI.WinForms.Data` `ZGrid.ShowEditForm(modelRow)` opens a modal form with text editors for each
  visible column (laid out with `ZLayoutControl`). OK writes through `IZeroEditableSource.SetCellValue`
  when available; otherwise raises `EditFormCommitted`. `CreateEditForm` / `CommitEditFormValues` support
  hosts and smoke tests that must not show the dialog.
- `ZeroUI.WinForms.Data` `ZGrid.ShowNewItemRow` reserves a top or bottom insert band, paints a
  clear add-row cue via `PaintNewItemRowIfEnabled`, and raises `NewItemRowAdding` /
  `NewItemRowCommitted` on click or Enter when no data row is focused.
- `ZeroUI.WinForms.Data` `ZGrid` row preview: set `PreviewFieldName` and/or handle
  `PreviewRowContent` to draw extra text under the focused/selected row (`PreviewRowExtraHeight`
  overlay band via `PaintRowPreviewIfEnabled`).

### Deprecated
- No new deprecations. The existing `Z*` renaming shims keep their removal target of `4.0.0`
  (see `README.md` §Canonical `Z*` Control Naming Standard).

## 3.0.0 — 2026-10-27

- Aligned the Tier 5 package family with the `ZeroPlatform` 3.x line: `ZeroUI.Core`,
  `ZeroUI.WinForms` and `ZeroUI.Wpf` published at 3.0.0, on top of Tier 0/1 primitives 3.0.0.
- **Known defect:** the release published only `ZeroUI.Core` and the two metapackages. The 14
  cluster packages (`ZeroUI.{WinForms,Wpf}.{Common,Editors,Data,Charts,Industrial,Media,Documents}`)
  stayed at 1.16.2 while the 3.0.0 metapackage `.nuspec` files require 3.0.0, so
  `Install-Package ZeroUI.WinForms` / `ZeroUI.Wpf` at 3.0.0 cannot restore. The next `ui-v*`
  release publishes every `ZeroUI.*` package at one lockstep version, which repairs the chain.
- `ZeroUI.Core.Adapters` was not published (it exists only in this repository).

## 1.16.2 — 2026-10-05

- Markdown parser loop resilience in `ZAiChatBox`, `WaitOverlay` z-order and STA context safety,
  1:1 ROI screen-coordinate mapping in `ZOcrViewer`. Full history is in
  [`README.md`](README.md) §Release History.
