using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Forms;
using Xunit;
using Xunit.Abstractions;

namespace ZeroUI.Desktop.Tests
{
    public class ControlParityInspectionTests
    {
        private readonly ITestOutputHelper _output;

        public ControlParityInspectionTests(ITestOutputHelper output)
        {
            _output = output;
        }

        private static Assembly[] GetWinFormsClusterAssemblies() => new[]
        {
            typeof(ZeroUI.WinForms.Base.ControlBase).Assembly,        // Common
            typeof(ZeroUI.WinForms.Editors.ZTextBox).Assembly,        // Editors
            typeof(ZeroUI.WinForms.DataGrid.ZGrid).Assembly,          // Data
            typeof(ZeroUI.WinForms.Charts.ZChart).Assembly,           // Charts
            typeof(ZeroUI.WinForms.Industrial.ZLinearGauge).Assembly, // Industrial
            typeof(ZeroUI.WinForms.Reporting.ZPdfViewer).Assembly,    // Documents
            typeof(ZeroUI.WinForms.Media.ZImageViewer).Assembly       // Media
        };

        private static Assembly[] GetWpfClusterAssemblies() => new[]
        {
            typeof(ZeroUI.Wpf.Base.WpfControlBase).Assembly,          // Common
            typeof(ZeroUI.Wpf.Editors.ZTextBox).Assembly,             // Editors
            typeof(ZeroUI.Wpf.DataGrid.ZGrid).Assembly,               // Data
            typeof(ZeroUI.Wpf.Charts.ZChart).Assembly,                // Charts
            typeof(ZeroUI.Wpf.Industrial.ZLinearGauge).Assembly,      // Industrial
            typeof(ZeroUI.Wpf.Reporting.ZPdfViewer).Assembly,         // Documents
            typeof(ZeroUI.Wpf.Media.ZImageViewer).Assembly            // Media
        };

        [Fact]
        public void AuditCommonControlsParity_CoversAllEightClusters()
        {
            var winformsAssemblies = GetWinFormsClusterAssemblies();
            var wpfAssemblies = GetWpfClusterAssemblies();
            var designAssembly = typeof(ZeroUI.WinForms.Design.Data.ZGridDesigner).Assembly;

            Assert.Equal(7, winformsAssemblies.Length);
            Assert.Equal(7, wpfAssemblies.Length);
            Assert.NotEmpty(designAssembly.GetExportedTypes());

            var baseWfPropNames = typeof(Control).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Select(p => p.Name).ToHashSet();
            var baseWpfPropNames = typeof(FrameworkElement).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Select(p => p.Name).ToHashSet();

            baseWfPropNames.UnionWith(new[] { "DpiScale", "AutoScaleDimensions", "CurrentAutoScaleDimensions", "CustomSkin", "EffectiveSkin", "UseDefaultSkin" });
            baseWpfPropNames.UnionWith(new[] { "ClipToBounds" });

            var wfControls = winformsAssemblies
                .SelectMany(a => a.GetExportedTypes())
                .Where(t => !t.IsAbstract && typeof(Control).IsAssignableFrom(t))
                .GroupBy(t => t.Name)
                .ToDictionary(g => g.Key, g => g.OrderBy(t => t.GetCustomAttribute<ObsoleteAttribute>() != null ? 1 : 0).First());

            var wpfControls = wpfAssemblies
                .SelectMany(a => a.GetExportedTypes())
                .Where(t => !t.IsAbstract && typeof(FrameworkElement).IsAssignableFrom(t))
                .GroupBy(t => t.Name)
                .ToDictionary(g => g.Key, g => g.OrderBy(t => t.GetCustomAttribute<ObsoleteAttribute>() != null ? 1 : 0).First());

            var commonNames = wfControls.Keys.Intersect(wpfControls.Keys).OrderBy(n => n).ToList();
            var onlyWf = wfControls.Keys.Except(wpfControls.Keys).OrderBy(n => n).ToList();
            var onlyWpf = wpfControls.Keys.Except(wfControls.Keys).OrderBy(n => n).ToList();

            var reportBuilder = new StringBuilder();
            reportBuilder.AppendLine("# Cross-Platform Control Parity Audit Report (All 7 Runtime Clusters + Design)");
            reportBuilder.AppendLine($"Common Control Pairs: {commonNames.Count} | Only WF: {onlyWf.Count} | Only WPF: {onlyWpf.Count}");

            int synced = 0;
            foreach (var name in commonNames)
            {
                var wfProps = wfControls[name].GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => p.GetCustomAttribute<ObsoleteAttribute>() == null)
                    .Select(p => p.Name)
                    .Where(p => !baseWfPropNames.Contains(p) && !p.EndsWith("Property"))
                    .ToHashSet();

                var wpfProps = wpfControls[name].GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => p.GetCustomAttribute<ObsoleteAttribute>() == null)
                    .Select(p => p.Name)
                    .Where(p => !baseWpfPropNames.Contains(p) && !p.EndsWith("Property"))
                    .ToHashSet();

                if (wfProps.SetEquals(wpfProps)) synced++;
            }

            reportBuilder.AppendLine($"Fully Synchronized: {synced}/{commonNames.Count} ({(commonNames.Count > 0 ? synced * 100.0 / commonNames.Count : 0):F1}%)");
            _output.WriteLine(reportBuilder.ToString());

            Assert.True(commonNames.Count > 0, "Expected common controls across WinForms and WPF clusters.");
        }

        [Fact]
        public void CanonicalControlNaming_NoRedundantControlSuffixAliases()
        {
            var offenders = new List<string>();
            foreach (var asm in GetWinFormsClusterAssemblies().Concat(GetWpfClusterAssemblies()))
            {
                foreach (var t in asm.GetExportedTypes())
                {
                    if (!t.IsClass || t.IsAbstract) continue;
                    if (!t.Name.StartsWith("Z", StringComparison.Ordinal) || !t.Name.EndsWith("Control", StringComparison.Ordinal)) continue;
                    string expectedBase = t.Name.Substring(0, t.Name.Length - "Control".Length);
                    if (t.BaseType != null && string.Equals(t.BaseType.Name, expectedBase, StringComparison.Ordinal))
                    {
                        offenders.Add($"{asm.GetName().Name}: {t.Name} : {t.BaseType.Name}");
                    }
                }
            }

            Assert.True(offenders.Count == 0, "Found redundant Z*Control aliases: " + string.Join(", ", offenders));
        }

        [Fact]
        public void CanonicalClusterPlacement_RealignedControlsMatchAcrossFrameworks()
        {
            Assert.Equal("ZeroUI.WinForms.Common", typeof(ZeroUI.WinForms.Containers.ZGridCard).Assembly.GetName().Name);
            Assert.Equal("ZeroUI.Wpf.Common", typeof(ZeroUI.Wpf.Containers.ZGridCard).Assembly.GetName().Name);

            Assert.Equal("ZeroUI.WinForms.Common", typeof(ZeroUI.WinForms.Navigation.ZPagination).Assembly.GetName().Name);
            Assert.Equal("ZeroUI.Wpf.Common", typeof(ZeroUI.Wpf.Navigation.ZPagination).Assembly.GetName().Name);

            Assert.Equal("ZeroUI.WinForms.Charts", typeof(ZeroUI.WinForms.Charts.ZHeatmap).Assembly.GetName().Name);
            Assert.Equal("ZeroUI.Wpf.Charts", typeof(ZeroUI.Wpf.Charts.ZHeatmap).Assembly.GetName().Name);

            Assert.Equal("ZeroUI.WinForms.Editors", typeof(ZeroUI.WinForms.Editors.ZRangeControl).Assembly.GetName().Name);
            Assert.Equal("ZeroUI.Wpf.Editors", typeof(ZeroUI.Wpf.Range.ZRangeControl).Assembly.GetName().Name);

            Assert.Equal("ZeroUI.WinForms.Editors", typeof(ZeroUI.WinForms.Editors.ZFacetedFilterBar).Assembly.GetName().Name);
            Assert.Equal("ZeroUI.Wpf.Editors", typeof(ZeroUI.Wpf.Editors.ZFacetedFilterBar).Assembly.GetName().Name);
        }

        [Fact]
        public void MediaCluster_FullControlParity_WinFormsAndWpf()
        {
            var wfMedia = typeof(ZeroUI.WinForms.Media.ZImageViewer).Assembly.GetExportedTypes()
                .Where(t => !t.IsAbstract && typeof(Control).IsAssignableFrom(t) && t.Name.StartsWith("Z", StringComparison.Ordinal))
                .Select(t => t.Name)
                .ToHashSet(StringComparer.Ordinal);

            var wpfMedia = typeof(ZeroUI.Wpf.Media.ZImageViewer).Assembly.GetExportedTypes()
                .Where(t => !t.IsAbstract && typeof(FrameworkElement).IsAssignableFrom(t) && t.Name.StartsWith("Z", StringComparison.Ordinal))
                .Select(t => t.Name)
                .ToHashSet(StringComparer.Ordinal);

            var onlyWpf = wpfMedia.Except(wfMedia).OrderBy(n => n).ToList();
            Assert.True(onlyWpf.Count == 0, "WPF-only Media controls missing on WinForms: " + string.Join(", ", onlyWpf));
        }

        [Fact]
        public void Wave6_PortedWpfEditors_ExistOnBothFrameworks()
        {
            var required = new[]
            {
                "ZCalcEdit",
                "ZCheckedListBox",
                "ZImageComboBoxEdit",
                "ZMemoExEdit",
                "ZMruEdit",
                "ZPopupContainerEdit",
                "ZGridLookupEdit",
                "ZTreeListLookUpEdit"
            };

            var wfNames = GetWinFormsClusterAssemblies()
                .SelectMany(a => a.GetExportedTypes())
                .Where(t => t.IsClass && !t.IsAbstract)
                .Select(t => t.Name)
                .ToHashSet(StringComparer.Ordinal);

            var wpfNames = GetWpfClusterAssemblies()
                .SelectMany(a => a.GetExportedTypes())
                .Where(t => t.IsClass && !t.IsAbstract)
                .Select(t => t.Name)
                .ToHashSet(StringComparer.Ordinal);

            foreach (string name in required)
            {
                Assert.Contains(name, wfNames);
                Assert.Contains(name, wpfNames);
            }
        }

        [Fact]
        public void Wave6_SpecializedStubs_AreHiddenFromToolboxAndIntelliSense()
        {
            var offenders = new List<string>();
            foreach (var asm in GetWinFormsClusterAssemblies())
            {
                foreach (var t in asm.GetExportedTypes())
                {
                    if (!t.IsClass || t.IsAbstract) continue;
                    var eb = t.GetCustomAttribute<System.ComponentModel.EditorBrowsableAttribute>();
                    var tb = t.GetCustomAttribute<System.ComponentModel.ToolboxItemAttribute>();
                    if (eb?.State == System.ComponentModel.EditorBrowsableState.Never && tb != null && !string.IsNullOrEmpty(tb.ToolboxItemTypeName))
                    {
                        offenders.Add($"{asm.GetName().Name}.{t.Name}");
                    }
                }
            }
            Assert.True(offenders.Count == 0, "Stub controls marked EditorBrowsable.Never still visible in Toolbox: " + string.Join(", ", offenders));
        }

        [Fact]
        public void Wave7And8_EnterpriseShellAndDataControls_ExistOnBothFrameworks()
        {
            var required = new[]
            {
                "ZLayoutControl",
                "ZRibbon",
                "ZRibbonStatusBar",
                "ZDocumentHost",
                "ZDockManager",
                "ZTreeList",
                "ZScheduler",
                "ZPivotGrid",
                "ZVGrid"
            };

            var wfNames = GetWinFormsClusterAssemblies()
                .SelectMany(a => a.GetExportedTypes())
                .Where(t => t.IsClass && !t.IsAbstract)
                .Select(t => t.Name)
                .ToHashSet(StringComparer.Ordinal);

            var wpfNames = GetWpfClusterAssemblies()
                .SelectMany(a => a.GetExportedTypes())
                .Where(t => t.IsClass && !t.IsAbstract)
                .Select(t => t.Name)
                .ToHashSet(StringComparer.Ordinal);

            foreach (string name in required)
            {
                Assert.Contains(name, wfNames);
                Assert.Contains(name, wpfNames);
            }
        }
    }
}
