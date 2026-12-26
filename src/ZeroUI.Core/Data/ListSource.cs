using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using ZeroUI.Core.Common;

namespace ZeroUI.Core.Data
{
    /// <summary>
    /// Universal high-performance data adapter wrapping IList{T}.
    /// Automatically manages compiled property access, zero-copy formatting,
    /// type-safe sorting, and in-place editing.
    /// </summary>
    /// <remarks>
    /// Cell reads use compiled, strongly typed getters (cached per property) instead of per-cell
    /// reflection. Sorting uses typed comparers, so value-type properties are never boxed.
    /// On .NET 6+ primitive values are formatted through <c>ISpanFormattable</c> into a reusable
    /// per-thread scratch ring, avoiding a string allocation per cell. Text written to
    /// <see cref="CellValueBuffer.Text"/> must be consumed before further reads on the same thread
    /// (the standard renderer contract).
    /// </remarks>
    public class ListSource<T> : IZeroVirtualSource, IZeroSortableSource, IZeroEditableSource, IZeroItemSource
    {
        // Compiled getter cache shared by all ListSource<T> instances of the same T.
        private static readonly ConcurrentDictionary<PropertyInfo, Delegate> s_getterCache =
            new ConcurrentDictionary<PropertyInfo, Delegate>();

        private static readonly MethodInfo s_createTypedBinding =
            typeof(ListSource<T>).GetMethod(nameof(CreateTypedBinding), BindingFlags.NonPublic | BindingFlags.Static)!;

        private readonly IList<T> _items;
        private readonly List<ColumnBinding> _bindings = new List<ColumnBinding>();

        public IList<T> Items => _items;

        public int TotalRowCount => _items.Count;
        public int TotalColumnCount => _bindings.Count;

        public ListSource(IList<T> items)
        {
            _items = items ?? throw new ArgumentNullException(nameof(items));
            AutoGenerateBindings();
        }

        public ListSource(IList<T> items, IEnumerable<ZeroColumn> columns)
        {
            _items = items ?? throw new ArgumentNullException(nameof(items));
            if (columns != null)
            {
                ConfigureFromColumns(columns);
            }
            else
            {
                AutoGenerateBindings();
            }
        }

        public T GetItem(int index) => _items[index];

        object? IZeroItemSource.GetItem(int index) => (index >= 0 && index < _items.Count) ? (object?)_items[index] : null;

        public void GetCellValue(int rowIndex, int columnIndex, ref CellValueBuffer buffer)
        {
            if (rowIndex < 0 || rowIndex >= _items.Count || columnIndex < 0 || columnIndex >= _bindings.Count)
            {
                return;
            }

            var item = _items[rowIndex];
            var binding = _bindings[columnIndex];

            binding.Read(item, ref buffer);
            buffer.Alignment = binding.Alignment;
        }

        public int CompareRows(int rowA, int rowB, int columnIndex)
        {
            if (rowA < 0 || rowA >= _items.Count || rowB < 0 || rowB >= _items.Count ||
                columnIndex < 0 || columnIndex >= _bindings.Count)
            {
                return 0;
            }

            return _bindings[columnIndex].Compare(_items[rowA], _items[rowB]);
        }

        public bool IsCellEditable(int rowIndex, int columnIndex)
        {
            if (columnIndex < 0 || columnIndex >= _bindings.Count) return false;
            return _bindings[columnIndex].CanWrite;
        }

        public bool SetCellValue(int rowIndex, int columnIndex, string textValue)
        {
            if (rowIndex < 0 || rowIndex >= _items.Count || columnIndex < 0 || columnIndex >= _bindings.Count)
            {
                return false;
            }

            var binding = _bindings[columnIndex];
            if (!binding.CanWrite || binding.Setter == null) return false;

            try
            {
                binding.Setter(_items[rowIndex], textValue);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public List<ZeroColumn> GenerateColumns()
        {
            var cols = new List<ZeroColumn>();
            foreach (var b in _bindings)
            {
                var col = new ZeroColumn(b.FieldName, b.DisplayName, b.SuggestedWidth, b.Alignment)
                {
                    ReadOnly = !b.CanWrite,
                    ColumnType = b.ColumnType,
                    DisplayFormat = b.DisplayFormat
                };
                cols.Add(col);
            }
            return cols;
        }

        private void AutoGenerateBindings()
        {
            _bindings.Clear();
            var props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var p in props)
            {
                if (!p.CanRead) continue;
                _bindings.Add(CreateBinding(p, null));
            }
        }

        private void ConfigureFromColumns(IEnumerable<ZeroColumn> columns)
        {
            _bindings.Clear();
            var type = typeof(T);

            int colIndex = 0;
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var col in columns)
            {
                PropertyInfo? prop = null;
                if (!string.IsNullOrEmpty(col.FieldName))
                {
                    prop = type.GetProperty(col.FieldName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                }

                if (prop == null && colIndex < props.Length)
                {
                    prop = props[colIndex];
                }

                if (prop != null && prop.CanRead)
                {
                    var binding = CreateBinding(prop, col);
                    _bindings.Add(binding);
                }
                colIndex++;
            }
        }

        private ColumnBinding CreateBinding(PropertyInfo prop, ZeroColumn? colOverride)
        {
            var propType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
            string displayName = prop.Name;
            var dispAttr = prop.GetCustomAttribute<DisplayNameAttribute>();
            if (dispAttr != null && !string.IsNullOrEmpty(dispAttr.DisplayName))
            {
                displayName = dispAttr.DisplayName;
            }

            if (colOverride != null && !string.IsNullOrEmpty(colOverride.HeaderText))
            {
                displayName = colOverride.HeaderText;
            }

            CellAlignment align = CellAlignment.Left;
            GridColumnType colType = GridColumnType.Text;
            int width = 120;

            if (propType == typeof(int) || propType == typeof(long) || propType == typeof(short) || propType == typeof(byte))
            {
                align = CellAlignment.Right;
                colType = GridColumnType.Numeric;
                width = 85;
            }
            else if (propType == typeof(double) || propType == typeof(float) || propType == typeof(decimal))
            {
                align = CellAlignment.Right;
                colType = GridColumnType.Numeric;
                width = 110;
            }
            else if (propType == typeof(DateTime))
            {
                align = CellAlignment.Center;
                colType = GridColumnType.DateTime;
                width = 130;
            }
            else if (propType == typeof(bool))
            {
                align = CellAlignment.Center;
                colType = GridColumnType.Boolean;
                width = 75;
            }

            if (colOverride != null)
            {
                align = colOverride.Alignment;
                if (colOverride.Width > 0) width = colOverride.Width;
            }

            string? format = colOverride?.DisplayFormat;

            ColumnBinding binding = CreateValueBinding(prop, format);

            // Setter (edit path, not hot): reflection-based text conversion preserved for compatibility.
            Action<T, string>? setter = null;
            bool canWrite = prop.CanWrite && (colOverride == null || !colOverride.ReadOnly);
            if (canWrite)
            {
                setter = (item, txt) =>
                {
                    if (item == null) return;
                    if (string.IsNullOrWhiteSpace(txt))
                    {
                        if (propType == typeof(string)) prop.SetValue(item, string.Empty, null);
                        else if (Nullable.GetUnderlyingType(prop.PropertyType) != null) prop.SetValue(item, null, null);
                        return;
                    }

                    object converted = Convert.ChangeType(txt.Trim(), propType, CultureInfo.InvariantCulture);
                    prop.SetValue(item, converted, null);
                };
            }

            binding.FieldName = prop.Name;
            binding.DisplayName = displayName;
            binding.PropertyType = propType;
            binding.Alignment = align;
            binding.ColumnType = colType;
            binding.SuggestedWidth = width;
            binding.DisplayFormat = format;
            binding.CanWrite = canWrite;
            binding.Setter = setter;
            return binding;
        }

        /// <summary>
        /// Builds a strongly typed binding for the property, falling back to a reflection binding
        /// when the property cannot be expressed as a generic argument (e.g. pointer or by-ref-like types)
        /// or a compiled getter cannot be produced (e.g. indexers).
        /// </summary>
        private static ColumnBinding CreateValueBinding(PropertyInfo prop, string? format)
        {
            try
            {
                if (prop.GetIndexParameters().Length == 0 && !prop.PropertyType.IsByRef && !prop.PropertyType.IsPointer)
                {
                    var factory = s_createTypedBinding.MakeGenericMethod(prop.PropertyType);
                    return (ColumnBinding)factory.Invoke(null, new object?[] { prop, format })!;
                }
            }
            catch
            {
                // Fall through to the reflection binding.
            }

            return new ReflectionColumnBinding(prop, format);
        }

        private static ColumnBinding CreateTypedBinding<TValue>(PropertyInfo prop, string? format)
        {
            var getter = (Func<T, TValue>)s_getterCache.GetOrAdd(prop, p => CompileGetter<TValue>(p));
            return new TypedColumnBinding<TValue>(getter, format);
        }

        private static Delegate CompileGetter<TValue>(PropertyInfo prop)
        {
            try
            {
                var param = Expression.Parameter(typeof(T), "item");
                Expression instance = param;
                if (prop.DeclaringType != null && prop.DeclaringType != typeof(T))
                {
                    instance = Expression.Convert(param, prop.DeclaringType);
                }
                var body = Expression.Property(instance, prop);
                return Expression.Lambda<Func<T, TValue>>(body, param).Compile();
            }
            catch
            {
                // Platforms without dynamic code fall back to a cached reflection delegate.
                return new Func<T, TValue>(item => (TValue)prop.GetValue(item, null)!);
            }
        }

        private abstract class ColumnBinding
        {
            public string FieldName { get; set; } = string.Empty;
            public string DisplayName { get; set; } = string.Empty;
            public Type PropertyType { get; set; } = typeof(string);
            public CellAlignment Alignment { get; set; }
            public GridColumnType ColumnType { get; set; }
            public int SuggestedWidth { get; set; }
            public string? DisplayFormat { get; set; }
            public bool CanWrite { get; set; }
            public Action<T, string>? Setter { get; set; }

            public abstract void Read(T item, ref CellValueBuffer buffer);

            public abstract int Compare(T a, T b);
        }

        /// <summary>
        /// Strongly typed binding: compiled getter, typed comparer, allocation-free span formatting where available.
        /// </summary>
        private sealed class TypedColumnBinding<TValue> : ColumnBinding
        {
            private readonly Func<T, TValue> _getter;
            private readonly SpanValueFormatter<TValue>? _spanFormatter;
            private readonly string? _compositeFormat;
            private readonly IComparer<TValue>? _comparer;

            public TypedColumnBinding(Func<T, TValue> getter, string? format)
            {
                _getter = getter;
                _comparer = CellValueComparers.Resolve<TValue>();

                if (string.IsNullOrEmpty(format))
                {
                    // Matches value.ToString(): default format, current culture.
                    _spanFormatter = CellTextFormatter.CreateSpanFormatter<TValue>(null, null);
                }
                else if (CellTextFormatter.TryExtractSingleArgumentSpec(format!, out string? spec))
                {
                    // Matches string.Format(InvariantCulture, "{0:spec}", value).
                    _spanFormatter = CellTextFormatter.CreateSpanFormatter<TValue>(spec, CultureInfo.InvariantCulture);
                    _compositeFormat = format;
                }
                else
                {
                    _compositeFormat = format;
                }
            }

            public override void Read(T item, ref CellValueBuffer buffer)
            {
                if (item == null)
                {
                    buffer.Text = ReadOnlySpan<char>.Empty;
                    return;
                }

                TValue value = _getter(item);
                if (value == null)
                {
                    buffer.Text = ReadOnlySpan<char>.Empty;
                    return;
                }

                if (_spanFormatter != null && CellTextFormatter.TryFormat(_spanFormatter, value, out ReadOnlySpan<char> text))
                {
                    buffer.Text = text;
                    return;
                }

                string str = _compositeFormat != null
                    ? string.Format(CultureInfo.InvariantCulture, _compositeFormat, value)
                    : value.ToString() ?? string.Empty;
                buffer.Text = str.AsSpan();
            }

            public override int Compare(T a, T b)
            {
                if (a == null && b == null) return 0;
                if (a == null) return -1;
                if (b == null) return 1;

                TValue valA = _getter(a);
                TValue valB = _getter(b);

                if (_comparer != null)
                {
                    return _comparer.Compare(valA, valB);
                }

                return CellValueComparers.CompareLegacy(valA, valB);
            }
        }

        /// <summary>
        /// Reflection fallback preserving the original per-cell semantics for exotic property shapes.
        /// </summary>
        private sealed class ReflectionColumnBinding : ColumnBinding
        {
            private readonly PropertyInfo _prop;
            private readonly string? _format;

            public ReflectionColumnBinding(PropertyInfo prop, string? format)
            {
                _prop = prop;
                _format = format;
            }

            public override void Read(T item, ref CellValueBuffer buffer)
            {
                if (item == null)
                {
                    buffer.Text = ReadOnlySpan<char>.Empty;
                    return;
                }

                var val = _prop.GetValue(item, null);
                if (val == null)
                {
                    buffer.Text = ReadOnlySpan<char>.Empty;
                    return;
                }

                string str = !string.IsNullOrEmpty(_format)
                    ? string.Format(CultureInfo.InvariantCulture, _format!, val)
                    : val.ToString() ?? string.Empty;
                buffer.Text = str.AsSpan();
            }

            public override int Compare(T a, T b)
            {
                if (a == null && b == null) return 0;
                if (a == null) return -1;
                if (b == null) return 1;

                return CellValueComparers.CompareLegacy(_prop.GetValue(a, null), _prop.GetValue(b, null));
            }
        }
    }

    /// <summary>
    /// Obsolete alias for <see cref="ListSource{T}"/> to maintain backward compatibility.
    /// </summary>
    [Obsolete("Use ListSource<T> instead.")]
    public class ZeroListSource<T> : ListSource<T>
    {
        public ZeroListSource(IList<T> items) : base(items) { }
        public ZeroListSource(IList<T> items, IEnumerable<ZeroColumn> columns) : base(items, columns) { }
    }

    /// <summary>
    /// Formats a value into a destination span without allocating.
    /// </summary>
    internal delegate bool SpanValueFormatter<TValue>(TValue value, Span<char> destination, out int charsWritten);

    /// <summary>
    /// Typed comparer resolution shared by grid data adapters.
    /// </summary>
    internal static class CellValueComparers
    {
        /// <summary>
        /// Returns <see cref="Comparer{T}.Default"/> when <typeparamref name="TValue"/> (or its nullable
        /// underlying type) is comparable; otherwise null so callers can apply the legacy rule.
        /// </summary>
        public static IComparer<TValue>? Resolve<TValue>()
        {
            var type = typeof(TValue);
            var core = Nullable.GetUnderlyingType(type) ?? type;

            if (core.IsValueType || core.IsSealed)
            {
                bool comparable = typeof(IComparable).IsAssignableFrom(core) ||
                                  typeof(IComparable<>).MakeGenericType(core).IsAssignableFrom(core);
                return comparable ? Comparer<TValue>.Default : null;
            }

            // Non-sealed reference types (object, interfaces, base classes) are compared by runtime
            // type through the legacy rule, matching the original semantics.
            return null;
        }

        /// <summary>
        /// Original comparison rule: values that are not <see cref="IComparable"/> are treated as null.
        /// </summary>
        public static int CompareLegacy(object? a, object? b)
        {
            var valA = a as IComparable;
            var valB = b as IComparable;

            if (valA == null && valB == null) return 0;
            if (valA == null) return -1;
            if (valB == null) return 1;

            return valA.CompareTo(valB);
        }
    }

    /// <summary>
    /// Allocation-free cell text formatting helpers shared by grid data adapters.
    /// </summary>
    internal static class CellTextFormatter
    {
        /// <summary>Capacity of a single scratch slot in characters.</summary>
        internal const int SlotLength = 64;

        /// <summary>Number of rotating slots per thread (power of two).</summary>
        internal const int SlotCount = 16;

        [ThreadStatic] private static char[]? t_scratch;
        [ThreadStatic] private static int t_slot;

        /// <summary>
        /// Rents the next scratch slot of the calling thread. A slot stays valid until
        /// <see cref="SlotCount"/> further rentals happen on the same thread.
        /// </summary>
        internal static Span<char> RentSlot()
        {
            var scratch = t_scratch ??= new char[SlotLength * SlotCount];
            int slot = t_slot;
            t_slot = (slot + 1) & (SlotCount - 1);
            return new Span<char>(scratch, slot * SlotLength, SlotLength);
        }

        internal static bool TryFormat<TValue>(SpanValueFormatter<TValue> formatter, TValue value, out ReadOnlySpan<char> text)
        {
            var slot = RentSlot();
            if (formatter(value, slot, out int written))
            {
                text = slot.Slice(0, written);
                return true;
            }

            text = default;
            return false;
        }

        /// <summary>
        /// Recognizes composite formats of the exact shape "{0}" or "{0:spec}".
        /// </summary>
        internal static bool TryExtractSingleArgumentSpec(string format, out string? spec)
        {
            spec = null;
            if (format == "{0}") return true;

            if (format.Length > 4 && format.StartsWith("{0:", StringComparison.Ordinal) && format[format.Length - 1] == '}')
            {
                string inner = format.Substring(3, format.Length - 4);
                if (inner.IndexOf('{') >= 0 || inner.IndexOf('}') >= 0) return false;
                spec = inner;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Creates an allocation-free formatter for primitive span-formattable types on .NET 6+.
        /// Returns null when no allocation-free path exists for <typeparamref name="TValue"/>.
        /// A null <paramref name="provider"/> uses the current culture at format time.
        /// </summary>
        internal static SpanValueFormatter<TValue>? CreateSpanFormatter<TValue>(string? formatSpec, IFormatProvider? provider)
        {
#if NET6_0_OR_GREATER
            var type = typeof(TValue);
            var underlying = Nullable.GetUnderlyingType(type);
            var core = underlying ?? type;
            if (!IsSpanFormattablePrimitive(core)) return null;

            try
            {
                var helper = underlying == null
                    ? typeof(SpanFormatHelper<>).MakeGenericType(core)
                    : typeof(NullableSpanFormatHelper<>).MakeGenericType(core);
                var create = helper.GetMethod("Create", BindingFlags.Public | BindingFlags.Static)!;
                return (SpanValueFormatter<TValue>)create.Invoke(null, new object?[] { formatSpec, provider })!;
            }
            catch
            {
                return null;
            }
#else
            return null;
#endif
        }

#if NET6_0_OR_GREATER
        private static bool IsSpanFormattablePrimitive(Type t)
        {
            return t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte) ||
                   t == typeof(uint) || t == typeof(ulong) || t == typeof(ushort) || t == typeof(sbyte) ||
                   t == typeof(double) || t == typeof(float) || t == typeof(decimal) ||
                   t == typeof(DateTime) || t == typeof(DateTimeOffset) || t == typeof(TimeSpan) ||
                   t == typeof(Guid);
        }

        private static class SpanFormatHelper<TV> where TV : struct, ISpanFormattable
        {
            public static SpanValueFormatter<TV> Create(string? formatSpec, IFormatProvider? provider)
            {
                return new Instance(formatSpec, provider).Format;
            }

            private sealed class Instance
            {
                private readonly string? _spec;
                private readonly IFormatProvider? _provider;

                public Instance(string? spec, IFormatProvider? provider)
                {
                    _spec = spec;
                    _provider = provider;
                }

                public bool Format(TV value, Span<char> destination, out int charsWritten)
                {
                    return value.TryFormat(destination, out charsWritten, _spec.AsSpan(), _provider);
                }
            }
        }

        private static class NullableSpanFormatHelper<TV> where TV : struct, ISpanFormattable
        {
            public static SpanValueFormatter<TV?> Create(string? formatSpec, IFormatProvider? provider)
            {
                return new Instance(formatSpec, provider).Format;
            }

            private sealed class Instance
            {
                private readonly string? _spec;
                private readonly IFormatProvider? _provider;

                public Instance(string? spec, IFormatProvider? provider)
                {
                    _spec = spec;
                    _provider = provider;
                }

                public bool Format(TV? value, Span<char> destination, out int charsWritten)
                {
                    if (!value.HasValue)
                    {
                        charsWritten = 0;
                        return true;
                    }

                    return value.GetValueOrDefault().TryFormat(destination, out charsWritten, _spec.AsSpan(), _provider);
                }
            }
        }
#endif
    }
}
