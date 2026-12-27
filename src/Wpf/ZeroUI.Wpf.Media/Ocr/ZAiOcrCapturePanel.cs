using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ZeroOcr.Core.Models;
using ZeroUI.Core.AiMl;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Media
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
    /// Split workspace pairing <see cref="ZOcrViewer"/> with structured AI/deterministic field extraction (WPF).
    /// </summary>
    public class ZAiOcrCapturePanel : WpfControlBase
    {
        private readonly Border _root;
        private readonly ZOcrViewer _viewer;
        private readonly Border _headerBorder;
        private readonly TextBlock _headerText;
        private readonly ListBox _fieldsList;
        private readonly List<OcrExtractedField> _fields = new List<OcrExtractedField>();
        private int _selectedFieldIndex = -1;

        public event EventHandler<OcrExtractedField>? FieldSelected;

        public ZAiOcrCapturePanel()
        {
            MinWidth = 400;
            MinHeight = 220;

            _viewer = new ZOcrViewer();
            _headerText = new TextBlock { Text = "Extracted Fields", FontSize = 12.5, FontWeight = FontWeights.SemiBold };
            _headerBorder = new Border
            {
                Padding = new Thickness(10, 7, 10, 7),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = _headerText
            };

            _fieldsList = new ListBox { BorderThickness = new Thickness(0) };
            _fieldsList.SelectionChanged += (s, e) =>
            {
                if (_fieldsList.SelectedIndex >= 0 && _fieldsList.SelectedIndex < _fields.Count)
                {
                    SelectField(_fieldsList.SelectedIndex);
                }
            };

            var rightDock = new DockPanel();
            DockPanel.SetDock(_headerBorder, Dock.Top);
            rightDock.Children.Add(_headerBorder);
            rightDock.Children.Add(_fieldsList);

            var rightBorder = new Border { BorderThickness = new Thickness(1, 0, 0, 0), Child = rightDock };
            rightBorder.SetValue(Grid.ColumnProperty, 1);

            var layout = new Grid();
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star), MinWidth = 180 });
            layout.Children.Add(_viewer);
            layout.Children.Add(rightBorder);

            _root = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Child = layout };
            AddVisualChild(_root);
            AddLogicalChild(_root);

            ApplyTheme();
        }

        public ZOcrViewer Viewer => _viewer;
        public IZeroAiClient? AiClient { get; set; }
        public IReadOnlyList<OcrExtractedField> ExtractedFields => _fields;
        public int SelectedFieldIndex => _selectedFieldIndex;

        public void LoadOcrResult(BitmapSource? image, OcrResult? result)
        {
            _viewer.Source = image;
            _viewer.Result = result;
            SetFields(Array.Empty<OcrExtractedField>());
        }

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
                string value = (aiValues != null && aiValues.TryGetValue(fieldName, out string? aiVal))
                    ? aiVal
                    : ExtractDeterministicValue(result, fieldName);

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
            if (fields == null) return;

            foreach (var f in fields)
            {
                _fields.Add(f);
                _fieldsList.Items.Add(BuildFieldRow(f));
            }
        }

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

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            if (_root == null) return;
            _root.Background = ZeroWpfTheme.BgCard;
            _root.BorderBrush = ZeroWpfTheme.BorderDefault;
            _headerBorder.Background = ZeroWpfTheme.BgPrimary;
            _headerBorder.BorderBrush = ZeroWpfTheme.BorderDefault;
            _headerText.Foreground = ZeroWpfTheme.TextPrimary;
            _fieldsList.Background = ZeroWpfTheme.BgCard;
            _fieldsList.Foreground = ZeroWpfTheme.TextPrimary;
        }

        private static UIElement BuildFieldRow(OcrExtractedField f)
        {
            var stack = new StackPanel { Margin = new Thickness(4, 3, 4, 3) };
            var top = new DockPanel();
            var name = new TextBlock { Text = f.Name, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = ZeroWpfTheme.TextSecondary };
            var conf = new TextBlock { Text = $"{(int)(f.Confidence * 100)}%", FontSize = 10.5, Foreground = f.Confidence >= 0.85f ? ZeroWpfTheme.SuccessAccent : ZeroWpfTheme.WarningAccent };
            DockPanel.SetDock(conf, Dock.Right);
            top.Children.Add(conf);
            top.Children.Add(name);
            stack.Children.Add(top);
            stack.Children.Add(new TextBlock { Text = string.IsNullOrEmpty(f.Value) ? "(not found)" : f.Value, FontSize = 12, Foreground = ZeroWpfTheme.TextPrimary });
            return stack;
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
                if (match.Success) return match.Groups[1].Value.Trim();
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

        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => index == 0 ? _root : throw new ArgumentOutOfRangeException(nameof(index));
        protected override Size MeasureOverride(Size constraint) { _root.Measure(constraint); return _root.DesiredSize; }
        protected override Size ArrangeOverride(Size arrangeBounds) { _root.Arrange(new Rect(arrangeBounds)); return arrangeBounds; }
    }
}
