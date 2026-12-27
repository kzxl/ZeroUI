using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZeroOcr.Core.Models;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    /// <summary>
    /// Structured field extracted from an OCR document and linked to its source bounding box.
    /// </summary>
    public sealed class OcrExtractedField
    {
        public string Name { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public float Confidence { get; set; }
        public OcrRect? BoundingBox { get; set; }
        public int WordIndex { get; set; } = -1;
    }

    /// <summary>
    /// Split workspace pairing <see cref="ZOcrViewer"/> with structured AI/deterministic field extraction.
    /// Selecting an extracted field highlights and focuses its bounding box on the viewer.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - AI & Agents")]
    [Description("Pairs ZOcrViewer with structured field extraction and click-to-focus bounding boxes")]
    public class ZAiOcrCapturePanel : ControlBase
    {
        private readonly SplitContainer _split;
        private readonly ZOcrViewer _viewer;
        private readonly Panel _rightPanel;
        private readonly Label _headerLabel;
        private readonly ListBox _fieldsList;
        private readonly List<OcrExtractedField> _fields = new List<OcrExtractedField>();
        private int _selectedFieldIndex = -1;

        public event EventHandler<OcrExtractedField>? FieldSelected;

        public ZAiOcrCapturePanel()
        {
            Size = new Size(760, 460);
            MinimumSize = new Size(400, 220);

            _viewer = new ZOcrViewer { Dock = DockStyle.Fill };

            _headerLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 32,
                Text = "Extracted Fields",
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 8, 0),
                Font = ZeroFontCache.Get("Segoe UI", 9.5f, FontStyle.Bold)
            };

            _fieldsList = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 46,
                IntegralHeight = false
            };
            _fieldsList.DrawItem += OnDrawFieldItem;
            _fieldsList.SelectedIndexChanged += (s, e) =>
            {
                if (_fieldsList.SelectedIndex >= 0 && _fieldsList.SelectedIndex < _fields.Count)
                {
                    SelectField(_fieldsList.SelectedIndex);
                }
            };

            _rightPanel = new Panel { Dock = DockStyle.Fill };
            _rightPanel.Controls.Add(_fieldsList);
            _rightPanel.Controls.Add(_headerLabel);

            _split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 4
            };
            _split.Panel1.Controls.Add(_viewer);
            _split.Panel2.Controls.Add(_rightPanel);
            Controls.Add(_split);

            ApplyThemeColors();
        }

        [Browsable(false)]
        public ZOcrViewer Viewer => _viewer;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IZeroAiClient? AiClient { get; set; }

        [Browsable(false)]
        public IReadOnlyList<OcrExtractedField> ExtractedFields => _fields;

        [Browsable(false)]
        public int SelectedFieldIndex => _selectedFieldIndex;

        public void LoadOcrResult(Bitmap? image, OcrResult? result)
        {
            _viewer.Image = image;
            _viewer.Result = result;
            _fields.Clear();
            _fieldsList.Items.Clear();
            _selectedFieldIndex = -1;
        }

        /// <summary>
        /// Extracts requested field names using <see cref="AiClient"/> if available, or deterministic line/key-value matching otherwise.
        /// </summary>
        public async Task<IReadOnlyList<OcrExtractedField>> ExtractFieldsAsync(
            IEnumerable<string> fieldNames,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var names = fieldNames?.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()).ToList()
                        ?? new List<string>();
            var result = _viewer.Result;
            var extracted = new List<OcrExtractedField>();

            if (result == null || names.Count == 0)
            {
                SetFields(extracted);
                return extracted;
            }

            Dictionary<string, string>? aiValues = null;
            if (AiClient != null)
            {
                try
                {
                    string prompt = $"Extract these fields as key: value lines (one per line) from the OCR text:\nFields: {string.Join(", ", names)}\n\nOCR Text:\n{result.Text}";
                    var response = await AiClient.CompleteAsync(new ZeroAiRequest
                    {
                        SystemPrompt = "Extract structured fields accurately. Reply strictly with FieldName: Value lines.",
                        Prompt = prompt,
                        Temperature = 0.0
                    }, cancellationToken).ConfigureAwait(true);

                    aiValues = ParseKeyValueLines(response?.Content);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    aiValues = null;
                }
            }

            for (int i = 0; i < names.Count; i++)
            {
                string fieldName = names[i];
                string value = string.Empty;
                if (aiValues != null && aiValues.TryGetValue(fieldName, out string? aiVal))
                {
                    value = aiVal;
                }
                else
                {
                    value = ExtractDeterministicValue(result, fieldName);
                }

                LocateMatch(result, value, out OcrRect? bbox, out float confidence, out int wordIndex);
                extracted.Add(new OcrExtractedField
                {
                    Name = fieldName,
                    Value = value,
                    Confidence = confidence,
                    BoundingBox = bbox,
                    WordIndex = wordIndex
                });
            }

            SetFields(extracted);
            return extracted;
        }

        public void SetFields(IEnumerable<OcrExtractedField>? fields)
        {
            _fields.Clear();
            _fieldsList.Items.Clear();
            _selectedFieldIndex = -1;

            if (fields != null)
            {
                foreach (var f in fields)
                {
                    _fields.Add(f);
                    _fieldsList.Items.Add(f);
                }
            }
        }

        /// <summary>
        /// Selects an extracted field and focuses its OCR bounding box in the embedded <see cref="ZOcrViewer"/>.
        /// </summary>
        public bool SelectField(int index)
        {
            if (index < 0 || index >= _fields.Count) return false;
            _selectedFieldIndex = index;
            if (_fieldsList.SelectedIndex != index)
            {
                _fieldsList.SelectedIndex = index;
            }

            var field = _fields[index];
            _viewer.SelectedRoi = field.BoundingBox;
            if (field.WordIndex >= 0 && _viewer.Result != null && field.WordIndex < _viewer.Result.Words.Count)
            {
                _viewer.SelectedWord = _viewer.Result.Words[field.WordIndex];
            }

            FieldSelected?.Invoke(this, field);
            return true;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_split != null && _split.Width > 320 && _split.SplitterDistance > _split.Width - 180)
            {
                _split.SplitterDistance = Math.Max(180, _split.Width - 260);
            }
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            ApplyThemeColors();
        }

        private void ApplyThemeColors()
        {
            if (_rightPanel == null || _headerLabel == null || _fieldsList == null || _split == null || IsDisposed) return;
            var p = ZeroTheme.Colors;
            BackColor = p.Surface;
            _rightPanel.BackColor = p.Surface;
            _headerLabel.BackColor = p.SurfaceElevated;
            _headerLabel.ForeColor = p.TextPrimary;
            _fieldsList.BackColor = p.Surface;
            _fieldsList.ForeColor = p.TextPrimary;
            _split.BackColor = p.Border;
            _fieldsList.Invalidate();
        }

        private void OnDrawFieldItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _fields.Count) return;
            var p = ZeroTheme.Colors;
            var field = _fields[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            using (var bg = new SolidBrush(selected ? p.SelectionBackground : p.Surface))
            {
                e.Graphics.FillRectangle(bg, e.Bounds);
            }

            using (var pen = new Pen(p.Divider, 1f))
            {
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            }

            var nameFont = ZeroFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold);
            var valFont = ZeroFontCache.Get("Segoe UI", 9.25f, FontStyle.Regular);
            var titleRect = new Rectangle(e.Bounds.Left + 10, e.Bounds.Top + 6, e.Bounds.Width - 68, 16);
            var confRect = new Rectangle(e.Bounds.Right - 56, e.Bounds.Top + 6, 48, 16);
            var valueRect = new Rectangle(e.Bounds.Left + 10, e.Bounds.Top + 23, e.Bounds.Width - 20, 18);

            TextRenderer.DrawText(e.Graphics, field.Name, nameFont, titleRect, p.TextSecondary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            string confText = $"{(int)(field.Confidence * 100)}%";
            Color confColor = field.Confidence >= 0.85f ? p.Success : (field.Confidence >= 0.65f ? p.Warning : p.TextMuted);
            TextRenderer.DrawText(e.Graphics, confText, nameFont, confRect, confColor, TextFormatFlags.Right | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(e.Graphics, string.IsNullOrEmpty(field.Value) ? "(not found)" : field.Value, valFont, valueRect, p.TextPrimary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static Dictionary<string, string> ParseKeyValueLines(string? content)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(content)) return dict;
            string[] lines = content!.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                int colon = lines[i].IndexOf(':');
                if (colon <= 0) continue;
                string key = lines[i].Substring(0, colon).Trim().Trim('-', '*', ' ');
                string val = lines[i].Substring(colon + 1).Trim();
                if (key.Length > 0) dict[key] = val;
            }
            return dict;
        }

        private static string ExtractDeterministicValue(OcrResult result, string fieldName)
        {
            string pattern = Regex.Escape(fieldName) + @"\s*[:#\-]\s*(.+)$";
            for (int i = 0; i < result.Lines.Count; i++)
            {
                string lineText = result.Lines[i].Text ?? string.Empty;
                var match = Regex.Match(lineText, pattern, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    return match.Groups[1].Value.Trim();
                }
            }
            return string.Empty;
        }

        private static void LocateMatch(OcrResult result, string value, out OcrRect? bbox, out float confidence, out int wordIndex)
        {
            bbox = null;
            confidence = 0f;
            wordIndex = -1;
            if (string.IsNullOrWhiteSpace(value) || result.Words.Count == 0) return;

            string token = value.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? value;
            for (int i = 0; i < result.Words.Count; i++)
            {
                var w = result.Words[i];
                if (w.Text != null && w.Text.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    bbox = w.BoundingBox;
                    confidence = w.Confidence;
                    wordIndex = i;
                    return;
                }
            }
        }
    }
}
