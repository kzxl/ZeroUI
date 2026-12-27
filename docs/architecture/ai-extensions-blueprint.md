# ZeroUI AI Extensions & Agentic Controls Blueprint (Wave 3.5)

## 1. Purpose

This document defines the architecture and phased rollout for the **ZeroUI AI Extensions & Agentic Controls Suite**, connecting `ZeroUI` cleanly to `ZeroAgent`, `ZeroLlm`, `ZeroOcr`, and `ZeroStorage` without introducing external SDK dependencies into `ZeroUI.Core`.

## 2. Three-Layer Architecture

### Layer 1 — Pure-BCL Core Foundation (`ZeroUI.Core.AiMl`)

All contracts and safety pipelines live in `ZeroUI.Core.AiMl` with zero third-party packages (`netstandard2.0;net462;net8.0;net10.0`). Provider adapters (`ZeroLlm`, `ZeroAgent`, OpenAI/Gemini/Ollama) belong in optional adapter packages (`ZeroUI.Core.Adapters`).

| Component | Responsibility |
| :--- | :--- |
| `IZeroAiClient` | Unified contract for text completion, structured JSON output, streaming chunks, tool definitions/calls, and embeddings. |
| `ZeroAiGuardrailPipeline` | Composable pre-/post-execution safety pipeline: PII/secret redaction (`ZeroAiPiiRedactionGuardrail`), token budget enforcement (`ZeroAiTokenBudgetGuardrail`), approval policies (`AutoApprove`, `RequireHumanApproval`, `Deny`), and durable audit trail hooks. |
| `ZeroAiControlModels` | Shared UI-agnostic models: `SmartPasteFieldSchema`, `SmartPasteProposal`, `SmartSearchTranslation`, `AiDiffItem`, `AgentRunStep`, and `AgentRunTrace`. |
| Extenders & Behaviors | Opt-in attachment pattern (`IExtenderProvider` on WinForms, attached properties on WPF) so existing controls (`ZGrid`, `ZTextBox`, `ZLayoutControl`) gain AI features with zero overhead when detached. |

### Layer 2 — Enterprise AI Behaviors & Assistants

| Control / Behavior | Target Controls | Capability |
| :--- | :--- | :--- |
| `ZSmartPasteBehavior` | `ZLayoutControl`, `ZPropertyGrid`, `ZGrid` (`NewItemRow`) | Maps clipboard text/email/tables onto target field schemas, highlights proposed values, and supports single-click undo. |
| `ZSmartSearchBehavior` | `ZGrid`, `ZTreeList`, `ZLookUpEdit` | Translates natural-language queries into structured `FilterCriteria` and SIMD `SelectionMask` filters. |
| `ZAiWritingBehavior` | `ZTextBox`, `ZMemoEdit`, `ZRichTextEditor` | Inline actions (summarize, proofread, tone shift, translate, expand) and tab-to-accept ghost text. |
| `ZAiDocumentAssistant` | `ZPdfViewer`, `ZSpreadsheet`, `ZMarkdownViewer` | Grounded Q&A with click-to-jump citations and natural-language formula authoring. |
| `ZAiAnalyticsPromptBar` | `ZChart`, `ZPivotGrid` | Converts analytical questions into pivot/series configurations and anomaly annotations. |

### Layer 3 — Agentic, Document & Industrial Controls

| Control | Cluster | Key Differentiator |
| :--- | :--- | :--- |
| `ZAgentRunInspector` | `Documents` (WinForms & WPF) | Visualizes `AgentRunTrace` steps (thinking, tool calls, results, latency, token cost) with inline **Approve / Reject** Human-in-the-Loop actions. |
| `ZAiDiffReviewOverlay` | `Common` / `Data` | Displays inline before/after diffs for bulk AI edits with accept-all, per-item review, and rollback. |
| `ZAiOcrCapturePanel` | `Media` | Pairs `ZOcrViewer` with structured extraction: clicking any extracted field zooms directly to its OCR bounding box. |
| `ZScadaCopilotStrip` | `Industrial` | Groups alarm floods, links SOP/history RAG suggestions, and highlights suspect nodes directly on `ZProcessMap`. |
| `ZAiCommandPalette` | `Common` | Intent-aware `Ctrl+K` command runner targeting `IUICommand` with confirmation before side effects. |
| `ZPromptStudio` | `Design` / `Documents` | In-app prompt template editor (`{{variables}}`), JSON output schema tester, and model comparison console. |
| `ZVoiceInputButton` | `Editors` | Hands-free dictation trigger paired with `ZAudioWaveform` for shop-floor HMI terminals. |

## 3. Rollout Slices

| Slice | Scope | Status |
| :--- | :--- | :---: |
| **Wave 3.5A** | `IZeroAiClient`, `ZeroAiGuardrailPipeline`, `ZeroAiControlModels`, and WinForms/WPF `ZAgentRunInspector` MVP + unit/desktop tests | Completed (PR #16) |
| **Wave 3.5B** | `SmartSearchEngine`, `SmartPasteEngine`, WPF `ZGrid` expression filters, `ZSmartSearchBehavior`, `ZSmartPasteBehavior`, and `ZAiDiffReviewOverlay` (WinForms/WPF) | Completed (PR #20 + 3.5B-UI) |
| **Wave 3.5C** | `ZAiWritingBehavior`, `ZAiOcrCapturePanel`, `ZScadaCopilotStrip`, `ZAiCommandPalette`, `ZPromptStudio`, `ZVoiceInputButton` | Completed (PR #22 + 3.5C-UI) |

## 4. Non-Negotiable Safety & Quality Rules

- **Opt-In Zero Overhead**: Controls with no attached `IZeroAiClient` incur zero allocations, timers, or network calls.
- **Human-in-the-Loop & Audit**: Write/mutation actions execute only after explicit approval under `RequireHumanApproval` and emit auditable records.
- **Theme & Icon Parity**: All AI controls consume the 33-token Wave 2 palette, `ZeroSvgPaths` / `ZeroWpfVectorIcons`, and `ZeroFontCache` (WinForms). No chrome emoji or hardcoded UI colors.
- **Zero External SDK Leakage**: Keep `ZeroUI.Core` pure BCL; place vendor SDK integrations strictly in adapter assemblies.
