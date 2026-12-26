using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Reflection.Emit;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Rendering
{
    /// <summary>
    /// High-performance thread-safe GDI+ Font Cache with a bounded least-recently-used (LRU) eviction policy.
    /// Eliminates Win32 HFONT allocation and managed Font GC heap churn on hot rendering paths.
    /// </summary>
    /// <remarks>
    /// Family name lookups are case-insensitive. Each entry caches its font height so hot paths never
    /// re-query the native GDI+ metrics. Entries evicted by the LRU bound are detached from the cache but not
    /// disposed, because controls may still hold the instance as their <see cref="System.Windows.Forms.Control.Font"/>;
    /// the GDI+ finalizer reclaims the native handle once the instance becomes unreachable.
    /// </remarks>
    public static class ZeroFontCache
    {
        /// <summary>Default maximum number of cached font entries.</summary>
        public const int DefaultCapacity = 128;

        private const string FallbackFamily = "Segoe UI";

        private static readonly object _sync = new object();
        private static readonly Dictionary<FontKey, LinkedListNode<CacheEntry>> _map = new Dictionary<FontKey, LinkedListNode<CacheEntry>>();
        private static readonly LinkedList<CacheEntry> _lru = new LinkedList<CacheEntry>();
        private static readonly Func<Font, IntPtr>? _nativeHandleAccessor = CreateNativeHandleAccessor();
        private static int _capacity = DefaultCapacity;

        static ZeroFontCache()
        {
            ZeroUIConfig.FontChanged += (s, e) => Clear();
        }

        private sealed class CacheEntry
        {
            public readonly FontKey Key;
            public readonly Font Font;
            public readonly int Height;

            public CacheEntry(FontKey key, Font font, int height)
            {
                Key = key;
                Font = font;
                Height = height;
            }
        }

        private readonly struct FontKey : IEquatable<FontKey>
        {
            public readonly string Family;
            public readonly float Size;
            public readonly FontStyle Style;
            private readonly int _hashCode;

            public FontKey(string family, float size, FontStyle style)
            {
                Family = family;
                Size = size;
                Style = style;
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + (family != null ? StringComparer.OrdinalIgnoreCase.GetHashCode(family) : 0);
                    hash = hash * 31 + size.GetHashCode();
                    hash = hash * 31 + (int)style;
                    _hashCode = hash;
                }
            }

            public bool Equals(FontKey other) =>
                string.Equals(Family, other.Family, StringComparison.OrdinalIgnoreCase) &&
                Size.Equals(other.Size) &&
                Style == other.Style;

            public override bool Equals(object? obj) => obj is FontKey other && Equals(other);
            public override int GetHashCode() => _hashCode;
        }

        /// <summary>
        /// Gets or sets the maximum number of cached entries. Lowering the value evicts least-recently-used entries immediately.
        /// </summary>
        public static int Capacity
        {
            get { lock (_sync) return _capacity; }
            set
            {
                if (value < 1) throw new ArgumentOutOfRangeException(nameof(value), "Capacity must be at least 1.");
                lock (_sync)
                {
                    _capacity = value;
                    TrimToCapacity();
                }
            }
        }

        /// <summary>Gets the number of fonts currently held by the cache.</summary>
        public static int Count
        {
            get { lock (_sync) return _map.Count; }
        }

        /// <summary>
        /// Retrieves or creates a cached Font instance.
        /// </summary>
        public static Font Get(string family, float size, FontStyle style = FontStyle.Regular)
        {
            return GetEntry(family, size, style).Font;
        }

        /// <summary>
        /// Retrieves or creates a cached Font instance using the global ZeroUIConfig default family.
        /// </summary>
        public static Font Get(float size, FontStyle style = FontStyle.Regular)
        {
            return Get(DefaultFamilyName(), size, style);
        }

        /// <summary>
        /// Returns the cached line height (in pixels) of the requested font without re-querying native GDI+ metrics.
        /// </summary>
        public static int GetHeight(string family, float size, FontStyle style = FontStyle.Regular)
        {
            return GetEntry(family, size, style).Height;
        }

        /// <summary>
        /// Returns the cached line height (in pixels) of the requested font using the global default family.
        /// </summary>
        public static int GetHeight(float size, FontStyle style = FontStyle.Regular)
        {
            return GetHeight(DefaultFamilyName(), size, style);
        }

        /// <summary>
        /// Clears all cached fonts and disposes native GDI handles.
        /// </summary>
        public static void Clear()
        {
            List<Font> toDispose;
            lock (_sync)
            {
                toDispose = new List<Font>(_lru.Count);
                foreach (var entry in _lru)
                {
                    toDispose.Add(entry.Font);
                }
                _lru.Clear();
                _map.Clear();
            }

            foreach (var font in toDispose)
            {
                try { font.Dispose(); } catch { }
            }
        }

        private static CacheEntry GetEntry(string family, float size, FontStyle style)
        {
            var key = new FontKey(family ?? FallbackFamily, size, style);

            lock (_sync)
            {
                if (_map.TryGetValue(key, out var node))
                {
                    if (IsAlive(node.Value.Font))
                    {
                        if (!ReferenceEquals(_lru.First, node))
                        {
                            _lru.Remove(node);
                            _lru.AddFirst(node);
                        }
                        return node.Value;
                    }

                    // The instance was disposed by a consumer; drop it and rebuild below.
                    _lru.Remove(node);
                    _map.Remove(key);
                }
            }

            // Create outside the lock: GDI+ font creation is comparatively slow.
            Font created = CreateFont(key);
            int height = created.Height;

            lock (_sync)
            {
                if (_map.TryGetValue(key, out var raced) && IsAlive(raced.Value.Font))
                {
                    // Another thread won the race; keep its instance and discard ours.
                    try { created.Dispose(); } catch { }
                    if (!ReferenceEquals(_lru.First, raced))
                    {
                        _lru.Remove(raced);
                        _lru.AddFirst(raced);
                    }
                    return raced.Value;
                }

                if (raced != null)
                {
                    _lru.Remove(raced);
                    _map.Remove(key);
                }

                var entry = new CacheEntry(key, created, height);
                var newNode = _lru.AddFirst(entry);
                _map[key] = newNode;
                TrimToCapacity();
                return entry;
            }
        }

        private static void TrimToCapacity()
        {
            while (_map.Count > _capacity && _lru.Last != null)
            {
                var last = _lru.Last;
                _lru.RemoveLast();
                _map.Remove(last.Value.Key);
            }
        }

        private static Font CreateFont(FontKey key)
        {
            FontFamily? family = null;
            try
            {
                family = new FontFamily(key.Family);
            }
            catch (ArgumentException)
            {
                family = null;
            }

            if (family != null)
            {
                // The Font clones the native family handle, so the temporary FontFamily is released immediately.
                using (family)
                {
                    return new Font(family, key.Size, key.Style, GraphicsUnit.Point);
                }
            }

            // Unknown family: let GDI+ substitute its default family.
            return new Font(key.Family, key.Size, key.Style);
        }

        private static string DefaultFamilyName()
        {
            try
            {
                return ZeroUIConfig.DefaultFont.Name;
            }
            catch (Exception)
            {
                return FallbackFamily;
            }
        }

        private static bool IsAlive(Font font)
        {
            var accessor = _nativeHandleAccessor;
            if (accessor != null)
            {
                try
                {
                    return accessor(font) != IntPtr.Zero;
                }
                catch (Exception)
                {
                    return false;
                }
            }

            try
            {
                _ = font.Height;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Builds a managed accessor for the native GDI+ font handle so cache hits can detect instances disposed by
        /// consumers without a native metrics query. Returns null when the runtime layout is unknown, in which case
        /// the cache falls back to a height probe.
        /// </summary>
        private static Func<Font, IntPtr>? CreateNativeHandleAccessor()
        {
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                FieldInfo? field = typeof(Font).GetField("_nativeFont", flags) ?? typeof(Font).GetField("nativeFont", flags);
                if (field == null || (field.FieldType != typeof(IntPtr) && !field.FieldType.IsPointer)) return null;

                var method = new DynamicMethod(
                    "ZeroFontCache_ReadNativeFont",
                    typeof(IntPtr),
                    new[] { typeof(Font) },
                    typeof(ZeroFontCache).Module,
                    skipVisibility: true);
                ILGenerator il = method.GetILGenerator();
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldfld, field);
                il.Emit(OpCodes.Conv_U);
                il.Emit(OpCodes.Ret);

                var accessor = (Func<Font, IntPtr>)method.CreateDelegate(typeof(Func<Font, IntPtr>));

                // Validate the accessor against a live and a disposed instance before trusting it.
                using (var probe = new Font(FontFamily.GenericSansSerif, 8f))
                {
                    if (accessor(probe) == IntPtr.Zero) return null;
                    probe.Dispose();
                    if (accessor(probe) != IntPtr.Zero) return null;
                }

                return accessor;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
