using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Media;
using ZeroUI.Core.Rendering.Optimizer;

namespace ZeroUI.Wpf.Rendering.Optimizer
{
    /// <summary>
    /// Ambient frame-budget provider for WPF applications.
    /// Hooks into WPF's <see cref="CompositionTarget.Rendering"/> pipeline and drives
    /// the underlying <see cref="ZeroAdaptiveRenderMonitor"/> to throttle or promote rendering fidelity.
    /// </summary>
    /// <remarks>
    /// Subscribing to <see cref="CompositionTarget.Rendering"/> forces WPF to produce a frame on every vsync,
    /// even when nothing changes. The monitor therefore stays detached while the UI is idle and only hooks
    /// the render loop while it is explicitly started (<see cref="Start"/>) or while at least one active
    /// animation holds a frame-activity lease (<see cref="AcquireFrameActivity"/>).
    /// </remarks>
    public sealed class ZeroWpfRenderMonitor : IDisposable
    {
        private static readonly Lazy<ZeroWpfRenderMonitor> _instance =
            new Lazy<ZeroWpfRenderMonitor>(() => new ZeroWpfRenderMonitor());

        public static ZeroWpfRenderMonitor Instance => _instance.Value;

        private readonly ZeroAdaptiveRenderMonitor _coreMonitor;
        private readonly object _gate = new object();
        private long _lastTimestamp;
        private bool _isHooked;
        private bool _isExplicitlyStarted;
        private int _activityLeaseCount;
        private bool _isDisposed;

        public ZeroAdaptiveRenderMonitor CoreMonitor => _coreMonitor;

        public double CurrentFps => _coreMonitor.CurrentFps;
        public double RollingAverageFrameTimeMs => _coreMonitor.RollingAverageFrameTimeMs;
        public RenderFidelityTier CurrentFidelity => _coreMonitor.CurrentFidelity;

        /// <summary>
        /// Gets whether the monitor is currently attached to <see cref="CompositionTarget.Rendering"/>.
        /// </summary>
        public bool IsHooked
        {
            get { lock (_gate) return _isHooked; }
        }

        /// <summary>
        /// Gets the number of outstanding frame-activity leases held by running animations.
        /// </summary>
        public int ActiveLeaseCount
        {
            get { lock (_gate) return _activityLeaseCount; }
        }

        private ZeroWpfRenderMonitor()
        {
            // Intentionally not hooked here: the render loop is only woken by Start() or an activity lease.
            _coreMonitor = new ZeroAdaptiveRenderMonitor(targetFps: 60.0);
        }

        /// <summary>
        /// Explicitly enables frame sampling until <see cref="Stop"/> is called (for diagnostics overlays).
        /// </summary>
        public void Start()
        {
            lock (_gate)
            {
                if (_isDisposed) return;
                _isExplicitlyStarted = true;
                UpdateHookLocked();
            }
        }

        /// <summary>
        /// Disables explicit frame sampling. The monitor stays attached only while activity leases remain.
        /// </summary>
        public void Stop()
        {
            lock (_gate)
            {
                _isExplicitlyStarted = false;
                UpdateHookLocked();
            }
        }

        /// <summary>
        /// Registers an active animation or visual transition. The monitor samples frames while at least one
        /// lease is outstanding and detaches from the render loop as soon as the last lease is disposed.
        /// Must be called on the UI thread that owns the animated visuals.
        /// </summary>
        public IDisposable AcquireFrameActivity()
        {
            lock (_gate)
            {
                if (_isDisposed) return NoopLease.Instance;
                _activityLeaseCount++;
                UpdateHookLocked();
            }
            return new FrameActivityLease(this);
        }

        private void ReleaseFrameActivity()
        {
            lock (_gate)
            {
                if (_activityLeaseCount > 0) _activityLeaseCount--;
                UpdateHookLocked();
            }
        }

        private void UpdateHookLocked()
        {
            bool shouldHook = !_isDisposed && (_isExplicitlyStarted || _activityLeaseCount > 0);
            if (shouldHook == _isHooked) return;

            if (shouldHook)
            {
                _lastTimestamp = Stopwatch.GetTimestamp();
                CompositionTarget.Rendering += OnRendering;
                _isHooked = true;
            }
            else
            {
                CompositionTarget.Rendering -= OnRendering;
                _isHooked = false;
            }
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            long now = Stopwatch.GetTimestamp();
            long elapsedTicks = now - _lastTimestamp;
            _lastTimestamp = now;

            double frameTimeMs = (elapsedTicks * 1000.0) / Stopwatch.Frequency;
            if (frameTimeMs > 0.01 && frameTimeMs < 500.0)
            {
                _coreMonitor.RecordFrameTime(frameTimeMs);
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_isDisposed) return;
                _isDisposed = true;
                _isExplicitlyStarted = false;
                _activityLeaseCount = 0;
                UpdateHookLocked();
            }
        }

        private sealed class FrameActivityLease : IDisposable
        {
            private ZeroWpfRenderMonitor? _owner;

            public FrameActivityLease(ZeroWpfRenderMonitor owner) => _owner = owner;

            public void Dispose()
            {
                Interlocked.Exchange(ref _owner, null)?.ReleaseFrameActivity();
            }
        }

        private sealed class NoopLease : IDisposable
        {
            public static readonly NoopLease Instance = new NoopLease();
            public void Dispose() { }
        }
    }
}
