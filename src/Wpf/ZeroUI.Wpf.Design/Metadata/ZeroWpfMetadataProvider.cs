using System;
using System.ComponentModel;
using System.Windows;
using ZeroUI.Wpf.Charts;
using ZeroUI.Wpf.Data;
using ZeroUI.Wpf.DataGrid;
using ZeroUI.Wpf.Docking;
using ZeroUI.Wpf.Documents;
using ZeroUI.Wpf.Editors;
using ZeroUI.Wpf.Industrial;
using ZeroUI.Wpf.Layout;
using ZeroUI.Wpf.Media;
using ZeroUI.Wpf.Overlays;
using ZeroUI.Wpf.PivotGrid;
using ZeroUI.Wpf.Ribbon;
using ZeroUI.Wpf.TreeList;

namespace ZeroUI.Wpf.Design.Metadata
{
    /// <summary>
    /// Enterprise WPF Designer Metadata Registration Provider.
    /// Provides rich property category grouping, tooltips, and default values to Visual Studio XAML Designer.
    /// </summary>
    public static class ZeroWpfMetadataProvider
    {
        private static bool _isRegistered;
        private static readonly object _syncLock = new object();

        /// <summary>
        /// Registers design-time metadata attributes for all ZeroUI WPF components.
        /// </summary>
        public static void Register() => RegisterMetadata();

        /// <summary>
        /// Registers design-time metadata attributes for all ZeroUI WPF components.
        /// </summary>
        public static void RegisterMetadata()
        {
            if (_isRegistered) return;

            lock (_syncLock)
            {
                if (_isRegistered) return;

                // 1. ZGrid Metadata
                RegisterAttribute(typeof(ZGrid), new CategoryAttribute("ZeroUI - DataGrid"));
                RegisterAttribute(typeof(ZGrid), new DescriptionAttribute("Enterprise high-performance virtual WPF DataGrid"));

                // 2. ZChart Metadata
                RegisterAttribute(typeof(ZChart), new CategoryAttribute("ZeroUI - Charts & Analytics"));
                RegisterAttribute(typeof(ZChart), new DescriptionAttribute("High-performance zero-allocation universal WPF Chart control"));

                // 3. ZRadialGauge Metadata
                RegisterAttribute(typeof(ZRadialGauge), new CategoryAttribute("ZeroUI - Industrial & SCADA"));
                RegisterAttribute(typeof(ZRadialGauge), new DescriptionAttribute("High-precision circular industrial dial gauge for SCADA telemetry"));

                // 4. ZSevenSegment Metadata
                RegisterAttribute(typeof(ZSevenSegment), new CategoryAttribute("ZeroUI - Industrial & SCADA"));
                RegisterAttribute(typeof(ZSevenSegment), new DescriptionAttribute("Industrial 7-Segment Digital LED Display for SCADA & MES telemetry"));

                // 5. ZImageViewer Metadata
                RegisterAttribute(typeof(ZImageViewer), new CategoryAttribute("ZeroUI - Media"));
                RegisterAttribute(typeof(ZImageViewer), new DescriptionAttribute("Enterprise high-performance interactive image viewer control"));

                // 6. ZDateEdit Metadata
                RegisterAttribute(typeof(ZDateEdit), new CategoryAttribute("ZeroUI - Editors"));
                RegisterAttribute(typeof(ZDateEdit), new DescriptionAttribute("Modern date picker with custom popup calendar and quick-select presets"));

                // 7. Layout & Containers Metadata
                RegisterAttribute(typeof(ZFlowLayout), new CategoryAttribute("ZeroUI - Layout"));
                RegisterAttribute(typeof(ZCollapsibleToolCard), new CategoryAttribute("ZeroUI - Layout"));
                RegisterAttribute(typeof(ZLayoutControl), new CategoryAttribute("ZeroUI - Layout"));
                RegisterAttribute(typeof(ZLayoutControl), new DescriptionAttribute("Enterprise form layout builder with collapsible groups and JSON persistence"));
                RegisterAttribute(typeof(ZDockManager), new CategoryAttribute("ZeroUI - Layout"));
                RegisterAttribute(typeof(ZDocumentHost), new CategoryAttribute("ZeroUI - Layout"));

                // 8. Shell & Navigation Metadata
                RegisterAttribute(typeof(ZRibbon), new CategoryAttribute("ZeroUI - Navigation"));
                RegisterAttribute(typeof(ZRibbon), new DescriptionAttribute("Enterprise Ribbon bar with Quick Access Toolbar, Backstage, and merging"));
                RegisterAttribute(typeof(ZRibbonStatusBar), new CategoryAttribute("ZeroUI - Navigation"));

                // 9. Data, Scheduling & Vertical Grid Metadata
                RegisterAttribute(typeof(ZTreeList), new CategoryAttribute("ZeroUI - Data"));
                RegisterAttribute(typeof(ZPivotGrid), new CategoryAttribute("ZeroUI - Data"));
                RegisterAttribute(typeof(ZScheduler), new CategoryAttribute("ZeroUI - Data"));
                RegisterAttribute(typeof(ZVGrid), new CategoryAttribute("ZeroUI - Data"));
                RegisterAttribute(typeof(ZCardView), new CategoryAttribute("ZeroUI - Data"));
                RegisterAttribute(typeof(ZMasterDetail), new CategoryAttribute("ZeroUI - Data"));

                // 10. Editors, Documents & Overlays Metadata
                RegisterAttribute(typeof(ZCalcEdit), new CategoryAttribute("ZeroUI - Editors"));
                RegisterAttribute(typeof(ZGridLookupEdit), new CategoryAttribute("ZeroUI - Editors"));
                RegisterAttribute(typeof(ZTreeListLookUpEdit), new CategoryAttribute("ZeroUI - Editors"));
                RegisterAttribute(typeof(ZRichTextViewer), new CategoryAttribute("ZeroUI - Documents"));
                RegisterAttribute(typeof(ZPopover), new CategoryAttribute("ZeroUI - Overlays"));

                _isRegistered = true;
            }
        }

        private static void RegisterAttribute(Type type, Attribute attribute)
        {
            TypeDescriptor.AddAttributes(type, attribute);
        }
    }
}
