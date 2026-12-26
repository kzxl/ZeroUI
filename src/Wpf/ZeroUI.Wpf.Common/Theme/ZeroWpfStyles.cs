using System;
using System.IO.Packaging;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ZeroUI.Wpf.Theme
{
    /// <summary>
    /// Modern Fluent ControlTemplates and implicit Styles for WPF standard and ZeroUI controls.
    /// Loaded from compiled BAML <see cref="ResourceDictionary"/> resources with optional cluster style merging.
    /// </summary>
    public static class ZeroWpfStyles
    {
        private static readonly string[] OptionalClusterDictionaries =
        {
            "/ZeroUI.Wpf.Editors;component/Themes/ZeroWpfEditorStyles.xaml",
            "/ZeroUI.Wpf.Industrial;component/Themes/ZeroWpfIndustrialStyles.xaml",
            "/ZeroUI.Wpf.Media;component/Themes/ZeroWpfMediaStyles.xaml"
        };

        private static readonly object SyncRoot = new object();
        private static ResourceDictionary? _stylesDict;

        public static ResourceDictionary Dictionary
        {
            get
            {
                if (_stylesDict != null) return _stylesDict;
                lock (SyncRoot)
                {
                    return _stylesDict ??= LoadStylesDictionary();
                }
            }
        }

        public static Style ButtonStyle => (Style)Dictionary[typeof(Button)];
        public static Style ComboBoxStyle => (Style)Dictionary[typeof(ComboBox)];
        public static Style ComboBoxItemStyle => (Style)Dictionary[typeof(ComboBoxItem)];
        public static Style ScrollBarStyle => (Style)Dictionary[typeof(ScrollBar)];
        public static Style ScrollViewerStyle => (Style)Dictionary[typeof(ScrollViewer)];
        public static Style CheckBoxStyle => (Style)Dictionary[typeof(CheckBox)];
        public static Style RadioButtonStyle => (Style)Dictionary[typeof(RadioButton)];
        public static Style TextBoxStyle => (Style)Dictionary[typeof(TextBox)];
        public static Style ToolTipStyle => (Style)Dictionary[typeof(ToolTip)];
        public static Style ContextMenuStyle => (Style)Dictionary[typeof(ContextMenu)];
        public static Style MenuItemStyle => (Style)Dictionary[typeof(MenuItem)];
        public static Style TabControlStyle => (Style)Dictionary[typeof(TabControl)];
        public static Style TabItemStyle => (Style)Dictionary[typeof(TabItem)];

        public static Style PasswordBoxStyle => (Style)Dictionary[typeof(PasswordBox)];
        public static Style ListBoxStyle => (Style)Dictionary[typeof(ListBox)];
        public static Style ListBoxItemStyle => (Style)Dictionary[typeof(ListBoxItem)];
        public static Style ListViewStyle => (Style)Dictionary[typeof(ListView)];
        public static Style ListViewItemStyle => (Style)Dictionary[typeof(ListViewItem)];
        public static Style GridViewColumnHeaderStyle => (Style)Dictionary[typeof(GridViewColumnHeader)];
        public static Style TreeViewStyle => (Style)Dictionary[typeof(TreeView)];
        public static Style TreeViewItemStyle => (Style)Dictionary[typeof(TreeViewItem)];
        public static Style ProgressBarStyle => (Style)Dictionary[typeof(ProgressBar)];
        public static Style SliderStyle => (Style)Dictionary[typeof(Slider)];
        public static Style ExpanderStyle => (Style)Dictionary[typeof(Expander)];
        public static Style GroupBoxStyle => (Style)Dictionary[typeof(GroupBox)];
        public static Style DatePickerStyle => (Style)Dictionary[typeof(DatePicker)];
        public static Style CalendarStyle => (Style)Dictionary[typeof(Calendar)];
        public static Style StatusBarStyle => (Style)Dictionary[typeof(StatusBar)];
        public static Style StatusBarItemStyle => (Style)Dictionary[typeof(StatusBarItem)];
        public static Style SeparatorStyle => (Style)Dictionary[typeof(Separator)];

        public static Style ZTitleBarStyle => (Style)Dictionary[typeof(ZeroUI.Wpf.Layout.ZTitleBar)];
        public static Style ZWindowStyle => (Style)Dictionary[typeof(ZeroUI.Wpf.Layout.ZWindow)];
        public static Style ZInfoBarStyle => (Style)Dictionary[typeof(ZeroUI.Wpf.Feedback.ZInfoBar)];
        public static Style ZBadgeStyle => (Style)Dictionary[typeof(ZeroUI.Wpf.Feedback.ZBadge)];
        public static Style ZFlyoutStyle => (Style)Dictionary[typeof(ZeroUI.Wpf.Overlays.ZFlyout)];

        public static Style? ButtonEditStyle => GetStyleByName("ZeroUI.Wpf.Editors.ZButtonEdit");
        public static Style? PictureEditStyle => GetStyleByName("ZeroUI.Wpf.Media.ZPictureEdit");
        public static Style? IPAddressEditStyle => GetStyleByName("ZeroUI.Wpf.Editors.ZIPAddressEdit");
        public static Style? RangeSliderStyle => GetStyleByName("ZeroUI.Wpf.Editors.ZRangeSlider");
        public static Style? TokenEditStyle => GetStyleByName("ZeroUI.Wpf.Editors.ZTokenEdit");

        /// <summary>
        /// Dedicated <see cref="ZeroUI.Wpf.Editors.ZButton"/> style whose hover/pressed states preserve the variant styling.
        /// </summary>
        public static Style ZButtonStyle => (Style)Dictionary[typeof(ZeroUI.Wpf.Editors.ZButton)];

        /// <summary>
        /// Dedicated ZTextBox style (placeholder, leading text, clear button, corner radius, multiline scrolling).
        /// Returns <c>null</c> when the editors assembly is not available.
        /// </summary>
        public static Style? ZTextBoxStyle => GetStyleByName("ZeroUI.Wpf.Editors.ZTextBox");

        private static Style? GetStyleByName(string fullTypeName)
        {
            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = asm.GetType(fullTypeName);
                    if (t != null && Dictionary.Contains(t)) return (Style)Dictionary[t];
                }
            }
            catch
            {
                // Optional cluster assembly may not be loaded or resolvable in minimal deployments.
            }
            return null;
        }

        public static void ApplyStyles(Application? app = null)
        {
            var targetApp = app ?? Application.Current;
            if (targetApp == null) return;

            ZeroWpfTheme.UpdateApplicationResources();

            var dict = Dictionary;
            if (!targetApp.Resources.MergedDictionaries.Contains(dict))
            {
                targetApp.Resources.MergedDictionaries.Add(dict);
            }
        }

        private static ResourceDictionary LoadStylesDictionary()
        {
            // Ensure the pack:// URI scheme is registered in headless hosts (e.g., xUnit STA threads) when Application.Current is null.
            _ = PackUriHelper.UriSchemePack;

            var root = (ResourceDictionary)Application.LoadComponent(
                new Uri("/ZeroUI.Wpf.Common;component/Theme/Styles/ZeroWpfCommonStyles.xaml", UriKind.Relative));

            foreach (var uri in OptionalClusterDictionaries)
            {
                try
                {
                    var clusterDict = (ResourceDictionary)Application.LoadComponent(new Uri(uri, UriKind.Relative));
                    root.MergedDictionaries.Add(clusterDict);
                }
                catch
                {
                    // Optional cluster assemblies (Editors, Industrial, Media) are not required by standalone Common consumers.
                }
            }

            // Seal shared styles on the creating thread so controls on other STA threads can apply them safely.
            SealStylesRecursive(root);
            return root;
        }

        private static void SealStylesRecursive(ResourceDictionary dictionary)
        {
            foreach (object value in dictionary.Values)
            {
                if (value is Style style && !style.IsSealed)
                {
                    style.Seal();
                }
            }

            foreach (ResourceDictionary merged in dictionary.MergedDictionaries)
            {
                SealStylesRecursive(merged);
            }
        }
    }
}
