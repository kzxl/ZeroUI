# ZeroUI v4.0.0 Master Architecture, Design System & Performance Plan

## 1. Executive Summary

This document defines the phased restructuring plan to elevate **ZeroUI** into a cohesive, enterprise-grade, high-performance dual-platform (WinForms & WPF) UI suite targeting **`v4.0.0`**.

Key objectives:

1. **Wave 1 — P0 Performance, Resource Safety & Broken Flagship Visuals — COMPLETED (`6f49797`..`e95a3ed`)**: Eliminated frame-loop CPU waste, hot-path GC allocations, GDI/Font leaks, `NU1903` vulnerable transitive dependencies (`SQLitePCLRaw.bundle_e_sqlite3 3.0.3`), and broken dark/light flagship visuals across Core, WinForms, and WPF.
2. **Wave 1.5 — v4.0 Clean Slate (`[Obsolete]` Shim Pruning) — COMPLETED (`a55694f`..`29b0030`)**: Removed all 1,113 `[Obsolete]` shims (`10,670+` lines deleted), removed `<NoWarn>CS0618</NoWarn>` from all 13 `.csproj` files, eliminated all `57` `CS0067` and `2` `CS0414` warnings, canonicalized `ZeroWpfStyles` XAML, and published `docs/MIGRATION_V4.md`.
3. **Wave 2 — Unified Design System, WCAG 2.1 AA, Vector Icons & Compiled XAML — COMPLETED (PR #8, #9, #10 + Wave 2D)**: Expanded to 33 semantic tokens + `ZeroDesignMetrics`, achieved WCAG 2.1 AA across all 9 built-in skins, added `ZeroSvgPaths`/`ZeroWpfVectorIcons` and removed flagship chrome emoji, added solid 1.5px WinForms focus rings, compiled `ZeroWpfStyles` into 8 BAML `ResourceDictionary` files (fixing 4 dead `DynamicResource` keys and capping shadow opacity `<= 0.16`), and tokenized flagship chrome colors/cached WinForms paint fonts.
4. **Wave 3 — Core Engine Extraction & Monolith Decomposition — COMPLETED (PR #12, #13, #14 + Wave 3D)**: Extracted pure-BCL `GridFilterEngine`, `GridSummaryEngine`, `GridLayoutSerializer`, and `ProcessMapEngine` into `ZeroUI.Core`; decomposed WinForms `ZGrid.cs` (5,769 -> 657 lines, 6 partials), WinForms `ZProcessMap.cs` (3,349 -> 888 lines, 4 partials), and WPF `ZProcessMap.cs` (1,945 -> 439 lines, 4 partials); removed 313 empty legacy compatibility regions.
5. **Wave 3.5 — ZeroUI AI Extensions & Agentic Controls Suite**: Pure-BCL `IZeroAiClient` + `ZeroAiGuardrailPipeline` + `ZeroAiControlModels`, `ZAgentRunInspector` (WinForms/WPF), and phased rollout of smart search/paste/diff/OCR/SCADA AI controls (see [`docs/architecture/ai-extensions-blueprint.md`](ai-extensions-blueprint.md)).
5. **Wave 4 — Full WinForms & WPF Parity (8 Clusters)**: Achieve feature and control parity across all 8 cluster packages (`Common`, `Design`, `Editors`, `Data`, `Charts`, `Industrial`, `Documents`, `Media`), including porting missing WPF-only creative/inspection `Media` editors to WinForms and hardening automated parity inspection tests.
6. **Wave 5 — Modular Demos, CI Benchmarks & Release Readiness**: Decompose monolithic demo hosts into feature-area modules, add real CI regression benchmarks, and complete `v4.0.0` pre-release verification.

### Wave 1 & Wave 1.5 Verified Outcomes

| Metric | Baseline | After Wave 1 + 1.5 |
| --- | --- | --- |
| `[Obsolete]` declarations in `ZeroUI/src/` | 1,113 | **0** |
| `<NoWarn>CS0618</NoWarn>` entries | 13 `.csproj` | **0** |
| `CS0067` unused event warnings | 57 unique (342 across TFMs) | **0** |
| `CS0414` unused field warnings | 2 unique (12 across TFMs) | **0** |
| `NU1903` SQLite vulnerability | Active (`lib.e_sqlite3 2.1.6`) | **0** (`bundle_e_sqlite3 3.0.3`) |
| `ZeroUI.Core.Tests` (`net8.0` / `net10.0`) | 656/656 | **688/688** & **688/688** (after Wave 2) |
| `ZeroUI.Desktop.Tests` (`net8.0-windows` / `net10.0-windows`) | 401/401 | **447/447** & **447/447** (after Wave 2) |
| Remaining `CS0618` | Masked | 10 upstream `ZeroPrimitives` parity tests + 67 `net462` WPF `FormattedText` |

## 2. Baseline Findings

| Dimension | Baseline Snapshot |
| --- | --- |
| Codebase Volume | `ZeroUI.Core` ~49.0k LOC, `WinForms/*` ~136.2k LOC, `Wpf/*` ~90.3k LOC, `demo/*` ~21.5k LOC (~297k total) |
| Top Monoliths | `WinformDemo/Forms/MainForm.cs` (9,201), `WinForms ZGrid.cs` (5,444), `WinForms ZProcessMap.cs` (3,368), `WpfDemo/MainWindow.xaml.cs` (2,800), `ZeroWpfStyles.cs` (2,728 inline XAML), `WpfDemo/MainWindow.xaml` (2,690), `WPF ZProcessMap.cs` (1,960) |
| Deprecation & Warnings | 1,113 `[Obsolete]` shims masked by `<NoWarn>CS0618</NoWarn>`, 34 `CS0067` unused events, 2 `CS0414` fields, 702 `CS8618` uninitialized fields, 9 uninitialized events |
| Security Advisory | `ZeroUI.Historian.Sqlite` pinned `Microsoft.Data.Sqlite 8.0.8` -> transitive `SQLitePCLRaw.lib.e_sqlite3 2.1.6` (`NU1903`) |
| Theme & Contrast | 24 core color tokens; WinForms drops 8/24; 2,177 `Color.FromArgb` & 886 `new Font` (WF); 948 `Color.FromRgb` (WPF); `CleanLight` `TextMuted` 2.56:1 and `ObsidianDark` button white text 1.55–3.16:1 |
| Parity Gaps | WPF `ZGrid` missing 16 features vs WinForms `ZGrid`; WinForms `Media` missing 18 creative/inspection editors vs WPF `Media`; 5 misplaced controls; `ControlParityInspectionTests` omits `Media` and `Design` |

## 3. Wave Execution Roadmap

### Wave 1 — P0 Performance, Resource Leaks, `NU1903` & Broken Visuals

Executed as 3 parallel disjoint worktrees:

- **Slice 1A — Core Engine, Virtual Data, Runtime & Security**
  - `src/ZeroUI.Core/Data/ListSource.cs`, `src/ZeroUI.Core/Data/DataFrameSource.cs`: Replace per-cell `PropertyInfo.GetValue` reflection and boxing with compiled delegate getters/comparers and `ISpanFormattable` formatting paths.
  - `src/ZeroUI.Core/DataGrid/IAsyncVirtualSource.cs`: Bound `AsyncVirtualGridSource<T>` cache with deterministic LRU eviction and propagate `CancellationToken`.
  - `src/ZeroUI.Core/Rendering/ZeroAnimationClock.cs`: Eliminate duplicate `System.Threading.Timer` spawning when `TargetFps` is configured alongside an active runtime subscription.
  - `src/ZeroUI.Core/Runtime/ZeroRuntime.cs`: Stop idle 120 Hz `UiDispatcher.Post`, busy-yielding, and holding `timeBeginPeriod(1)` when no animations/subscribers are active.
  - `src/ZeroUI.Core/Runtime/ZeroTelemetryBus.cs`: Fix lock-free iteration race using immutable copy-on-write subscriber snapshots.
  - `src/ZeroUI.Core/Scada/ZeroTagEngine.cs`: Reduce boxing allocations and global lock contention on hot tag updates.
  - `src/ZeroUI.Historian.Sqlite/ZeroUI.Historian.Sqlite.csproj`: Upgrade `Microsoft.Data.Sqlite` / `SQLitePCLRaw` (>= 2.1.10) to eliminate `NU1903`.
  - Verification: `tests/ZeroUI.Core.Tests/Wave1CorePerfRegressionTests.cs`.

- **Slice 1B — WinForms GDI/DIB, `ZGrid` Hot Paths & Flagship Visuals**
  - `src/WinForms/ZeroUI.WinForms.Common/Rendering/MemoryDIBSection.cs`, `src/WinForms/ZeroUI.WinForms.Common/Native/NativeMethods.cs`: Set `SetLastError = false` on hot GDI P/Invokes, use `SetTextAlign` instead of double draw calls for Center/Right text, round buffer growth to 256 px blocks with shrink policy, and deduplicate `SelectFont`.
  - `src/WinForms/ZeroUI.WinForms.Common/Rendering/ZeroFontCache.cs`: Convert to bounded LRU cache, fix case-sensitive hash key mismatch, eliminate `FontFamily` leaks, and cache font height metrics.
  - `src/WinForms/ZeroUI.WinForms.Common/Base/VisualControlBase.cs`: Guard animation/invalidation ticks against invisible handles and thread-marshaling overhead.
  - `src/WinForms/ZeroUI.WinForms.Common/Base/BaseForm.cs`: Sync dark DWM titlebar (`DWMWA_USE_IMMERSIVE_DARK_MODE = 20`) and `BackColor` with active theme tokens.
  - `src/WinForms/ZeroUI.WinForms.Common/Buttons/ZButton.cs`: Provide distinct Hover/Pressed visual states and properly dispose `Region`/event subscriptions.
  - `src/WinForms/ZeroUI.WinForms.Common/Navigation/ZSideNav.cs`: Fix DPI font double-scaling (`9.5f * scaleFactor`).
  - `src/WinForms/ZeroUI.WinForms.Data/DataGrid/ZGrid.cs`, `ZGrid.Accessibility.cs`, `ZGrid.Unbound.cs`:
    - Clear `_summariesDirty = false` for `<= 50k` row datasets; use span parsing and dispose CTS cleanly.
    - Guard `cellBuffer.Text.ToString()` behind `CustomDrawCell != null`.
    - Cache `_visibleColWidths` and font height across paint/hit-test passes.
    - Pre-parse filter criteria and eliminate per-cell `StringBuilder`/`Substring`/event-arg churn in unbound mode.
    - Reduce Master-Detail row lookup from `O(startRow * E)` / `O(N)` to `O(log E)` binary search.
    - Reuse a 1-row buffer for `AllowCellMerge` instead of reading cells 4x per frame.
    - Always deselect `_hFont` before `DeleteObject` and dispose owned `Font` instances.
    - Replace hardcoded beige/CardView hex literals with semantic `ZeroTheme` tokens.
  - Verification: `tests/ZeroUI.Desktop.Tests/WinFormsWave1PerfVisualTests.cs`.

- **Slice 1C — WPF `ZGrid` Rendering, Idle Frame Gate & Template Fixes**
  - `src/Wpf/ZeroUI.Wpf.Data/DataGrid/ZGrid.DataOperations.cs`: Clear `_summariesDirty = false` for `<= 50k` rows, add `_isSorting` re-entrancy guard, dispose CTS properly, and use safe collection snapshots.
  - `src/Wpf/ZeroUI.Wpf.Data/DataGrid/ZGrid.Rendering.cs`: Replace full-clear `_formattedTextCache` (`Count > 512`) with bounded LRU (cap 4,096) and `MaxTextWidth` clipping; pool frozen `SolidColorBrush`/`Pen`/checkmark `StreamGeometry` instances; fix `ReferenceEquals` brush cache miss; cache `_visibleColWidths`.
  - `src/Wpf/ZeroUI.Wpf.Common/Base/WpfVisualBase.cs`, `src/Wpf/ZeroUI.Wpf.Common/Rendering/Optimizer/ZeroWpfRenderMonitor.cs`: Gate idle `AutoAnimate` and `CompositionTarget.Rendering` hooks when nothing is animating.
  - `src/Wpf/ZeroUI.Wpf.Common/Buttons/ZButton.cs`, `src/Wpf/ZeroUI.Wpf.Common/Theme/ZeroWpfStyles.cs`: Fix gray-hover trigger regression on `ZButton`.
  - `src/Wpf/ZeroUI.Wpf.Editors/Editors/ZTextBox.cs`: Provide dedicated `ControlTemplate` supporting `Placeholder`, `LeadingText`, `ShowClearButton`, `CornerRadius`, and multiline scrollbar.
  - `src/Wpf/ZeroUI.Wpf.Common/Docking/ZDockManager.cs`: Subscribe to `ThemeChanged` and unsubscribe on `Unloaded` to avoid stale skins and leaks.
  - Verification: `tests/ZeroUI.Desktop.Tests/WpfWave1PerfVisualTests.cs`.

### Wave 1.5 — v4.0 Clean Slate (`[Obsolete]` Shim Pruning)

- Prune all 1,113 `[Obsolete]` compatibility shims and drop `<NoWarn>CS0618</NoWarn>`.
- Remove 34 `CS0067` unused events and 2 `CS0414` dead fields (`Wpf ZCommandPalette.cs`, `Wpf ZAiChatBox.cs`).
- Resolve uninitialized event warnings and high-impact `CS8618` nullable defects.
- Note: Version/tag bumps remain gated on explicit release approval.

### Wave 2 — Unified Design System, WCAG 2.1 AA, Vector Icons & BAML (COMPLETED)

- **Wave 2A — Semantic Tokens, WCAG 2.1 AA & Focus Rings (PR #8, `84e7c83`)**: Added 9 tokens (`OnPrimary`, `OnSuccess`, `OnWarning`, `OnDanger`, `OnInfo`, `SurfaceElevated`, `FocusRing`, `Divider`, `OverlayBackdrop`) for a 33-token contract plus `ZeroDesignMetrics`; fixed `ZeroColorUtils.GetBestContrastTextColor` and added `EnsureContrast`; achieved 0 WCAG 2.1 AA failures across all 9 built-in skins; fixed `ZeroWpfTheme.ApplyPalette` `OnPrimary` recomputation on `SecondaryAccent` fallback; eliminated `ControlBase` double-firing `OnThemeChanged`; upgraded `PaintHelper.DrawFocusRing` to a solid 1.5px anti-aliased ring and wired it across flagship WinForms/WPF controls.
- **Wave 2B — Vector Icons & Chrome Emoji Removal (PR #9, `f95f296`)**: Added `ZeroSvgPaths` (normalized 16x16 SVG paths for every `IconKey`), `MenuIcons.TryGetIconKey`, and `ZeroWpfVectorIcons` (thread-safe frozen `Geometry` cache); replaced chrome emoji across flagship WinForms and WPF `ZSideNav`, `ZEmptyState`, `ZAlertBanner`, `ZToastNotification`, and `ZModalDialog`; softened WPF toast shadow opacity to `0.16`.
- **Wave 2C — Compiled WPF BAML Styles (PR #10, `c81ae64`)**: Extracted 2,700+ lines of inline XAML from `ZeroWpfStyles.cs` into 8 compiled BAML `ResourceDictionary` files across `Common`, `Editors`, `Industrial`, and `Media`; fixed 4 dead `DynamicResource` keys (`TextPlaceholder`, `FocusBorder`, `BorderHover`, `BgDarker`); capped popup/menu/flyout `DropShadowEffect` opacity at `<= 0.16`; replaced `ZInfoBar` emoji with vector `<Path>` elements and `ZeroUI.On*` tokens; added `PackUriHelper.UriSchemePack` registration and recursive `Style.Seal()` for headless STA safety.
- **Wave 2D — Flagship Chrome Tokenization, Font-Cache Cleanup & Docs (`feat/wave2d-token-cleanup-docs`)**: Reduced hardcoded color literals across `WinForms.Common`, `WinForms.Editors`, `Wpf.Common`, and `Wpf.Editors` from **650 -> 519** (`-131`, keeping intentional swatches in `ZColorPicker`, diagnostic HUDs, and semantic alpha overlays) and per-control/per-paint `new Font(...)` calls from **248 -> 170** (`-78`) via `ZeroFontCache.Get(...)`. Updated theming, UI standards, roadmap, changelog, and README.

### Wave 3 — Core Engine Extraction & Monolith Decomposition (COMPLETED)

- **Wave 3A — Shared Core Engines (PR #12, `46e6c33`)**: Extracted pure-BCL `GridFilterEngine`, `GridSummaryEngine`, `GridLayoutSerializer`, and `ProcessMapEngine` into `ZeroUI.Core` (`netstandard2.0;net462;net8.0;net10.0`). Wired WinForms `ZGrid`, WPF `ZGrid.DataOperations` (eliminating per-cell summary string allocations), and WinForms/WPF `ZProcessMap`. Added `tests/ZeroUI.Core.Tests/Wave3CoreEnginesTests.cs` (`692/692` Core tests).
- **Wave 3B — WinForms `ZGrid` Decomposition (PR #13, `77563fa`)**: Split `ZGrid.cs` (5,435 lines after 3A) into 6 partial modules (`ZGrid.cs` 657, `DataOperations` 1,453, `Rendering` 1,192, `Input` 1,252, `Editing` 620, `MasterDetail` 452) with zero API/behavioral change.
- **Wave 3C — WinForms & WPF `ZProcessMap` Decomposition (PR #14, `aaf85fa`)**: Split WinForms `ZProcessMap.cs` (3,334 -> 4 partials: 888 / 1,010 / 1,189 / 311) and WPF `ZProcessMap.cs` (1,930 -> 4 partials: 439 / 563 / 799 / 189).
- **Wave 3D — Hygiene & Docs (`chore/wave3d-hygiene-and-docs`)**: Removed 313 empty legacy `#region Backward Compatibility Shims` blocks across `ZeroUI/src/`, published [`docs/architecture/ai-extensions-blueprint.md`](ai-extensions-blueprint.md), and synced architecture/roadmap/changelog docs.

### Wave 3.5 — ZeroUI AI Extensions & Agentic Controls Suite

See [`docs/architecture/ai-extensions-blueprint.md`](ai-extensions-blueprint.md) for the complete 3-layer design:
- **Wave 3.5A (Core Foundation & Inspector MVP — COMPLETED, PR #16, `9a12c89`)**: Added pure-BCL `IZeroAiClient`, `ZeroAiGuardrailPipeline`, `ZeroAiControlModels`, WinForms & WPF `ZAgentRunInspector` controls, and `Wave35AiCoreFoundationTests` / `Wave35AiControlsDesktopTests`.
- **Wave 3.5B (Enterprise Behaviors & Diff Review — COMPLETED)**: Added pure-BCL `SmartSearchEngine` & `SmartPasteEngine` (PR #20, `3fc11c2`), WPF `ZGrid` expression filter parity, and WinForms/WPF `ZSmartSearchBehavior`, `ZSmartPasteBehavior` (with atomic undo), and `ZAiDiffReviewOverlay`.
- **Wave 3.5C (Document, Media & Industrial AI — COMPLETED)**: Added pure-BCL `AiWritingEngine`, `AiPromptTemplateEngine`, `ScadaCopilotEngine`, and `AiCommandIntentEngine` (PR #22, `b0b243b`) plus WinForms & WPF parity controls `ZAiWritingBehavior`, `ZVoiceInputButton`, `ZAiOcrCapturePanel`, `ZScadaCopilotStrip`, `ZAiCommandPalette`, and `ZPromptStudio`.

### Wave 3.6 — Final API Hygiene, Cluster Realignment & Repo Normalization (COMPLETED)

- **Wave 3.6A — Legacy Subclass Alias Cleanup (PR #17, `7bc6171`)**: Removed 44 empty subclass aliases across 37 files, canonicalized WPF `ZGanttControl` -> `ZGantt`, and updated `docs/MIGRATION_V4.md`.
- **Wave 3.6B — Cluster Realignment & 8-Cluster Parity Tests (PR #18, `95a48a1`)**: Moved `ZGridCard` & `ZPagination` -> `Common`, `ZHeatmap` -> `Charts`, `ZRangeControl` & `ZFacetedFilterBar` -> `Editors`, relocated `ZGridCard` BAML style into `ShellAndOverlays.xaml`, removed duplicate WPF `ZFacetedFilterBar` stub, and added hard naming/placement regression assertions to `ControlParityInspectionTests` (`451/451` Desktop tests).
- **Wave 3.6C — Chrome Emoji Cleanup & `.gitattributes` (`refactor/wave36c-chrome-emoji-and-gitattributes`)**: Removed chrome emoji across flagship `ZPdfViewer`, `ZAiChatBox`, `ZFileAttachmentBox`, and `ZGridSearchBar` controls (WinForms & WPF), and standardized EOLs via `.gitattributes`.

### Wave 4 — Full WinForms & WPF Parity (All 8 Clusters — COMPLETED)

- **Wave 4A (WPF `ZGrid` Parity — PR #24, `15411ac`)**: Added 11 modular partial files (`SuspendUpdate`, `Layout` via Core `GridLayoutSerializer`, `FindPanel`, `FilterPanel`, `Unbound`, `FormatRules`, `CustomDraw`, `NewItemRow`, `RowPreview`, `EditForm`, `Export` CSV + `PdfSimpleWriter` PDF) with zero-alloc fast-path rendering hooks and `WpfGridWave4ParityTests`.
- **Wave 4B (Shared `CurveMath` + 10 WinForms Media Controls — PR #25, `8fb0ee4`)**: Extracted Fritsch-Carlson `CurveMath` to `ZeroUI.Core.Media` (with WPF delegating facade) and ported `ZColorWheel`, `ZCurveEditor`, `ZDominantPalette`, `ZHistogramScope`, `ZCropBox`, `ZMaskGizmoOverlay`, `ZMiniMapNavigator`, `ZWatermarkOverlay`, `ZAnnotationCanvas`, and `ZMeasurementRuler` to `ZeroUI.WinForms.Media`.
- **Wave 4C (9 WinForms Media Controls & Strict Parity Gate)**: Ported `ZCompareViewer`, `ZFilmstripScroller`, `ZThumbnailGrid`, `ZBatchTaskQueue`, `ZExifTelemetryCard`, `ZHistoryTimeline`, `ZTokenPatternEditor`, `ZAudioWaveform`, and `ZVideoPlayer` to `ZeroUI.WinForms.Media`, achieving 100% Media control parity enforced by `ControlParityInspectionTests.MediaCluster_FullControlParity_WinFormsAndWpf`.

### Wave 5 — Modular Demos, CI Benchmarks & v4.0.0 Verification (COMPLETED)

- **Wave 5A (Modular Demo Decomposition — PR #27, `c4668bf`)**: Split `WinformDemo/Forms/MainForm.cs` (`9,201 -> 1,236` LOC across 9 partials) and `WpfDemo/MainWindow.xaml.cs` (`2,800 -> 1,113` LOC across 5 partials) and cleaned 8 legacy third-party brand strings in demo comments/labels.
- **Wave 5B (CI Regression Gates & Pack Check)**: Added `tests/ZeroUI.Core.Tests/Wave5PerformanceRegressionTests.cs` (100k sort/filter throughput, hot-path cell allocation budget `<= 64 B/cell`, 1,000 viewport scroll passes `< 100 ms`, and idle `ZeroRuntime` wakeup guard). Verified lockstep `dotnet pack` producing all **21/21** `ZeroUI.*.3.1.0.nupkg` packages (`<VersionPrefix>` remains `3.1.0` awaiting explicit release approval to bump/tag `v4.0.0`) and standalone property evaluation (`UseLocalZeroPlatform=false`).

## 4. Non-Negotiable Engineering Gates

- Zero external commercial UI library brand names in code, docs, comments, commit messages, or UI strings.
- Zero GC allocations on hot paint/scroll paths where `Span<T>`, `ArrayPool<T>`, pooling, or value types apply.
- Strict Standard Technical English across all library components, docs, and demo apps.
- Dual-mode MSBuild compatibility (`UseLocalZeroPlatform=true` inside `ZeroPlatform` submodule; `false` standalone).
- Full test gate before merging every wave:
  - `dotnet build ZeroUI.slnx -c Release` (0 errors, 0 `NU1903`)
  - `dotnet test tests/ZeroUI.Core.Tests/ZeroUI.Core.Tests.csproj -c Release` (`net8.0` & `net10.0`)
  - `dotnet test tests/ZeroUI.Desktop.Tests/ZeroUI.Desktop.Tests.csproj -c Release` (`net8.0-windows` & `net10.0-windows`)
