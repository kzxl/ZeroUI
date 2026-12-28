using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace ZeroUI.WinForms.Industrial
{    public class Recipe { public string Name { get; set; } = string.Empty; public System.Collections.Generic.List<string> Steps { get; set; } = new System.Collections.Generic.List<string>(); public System.Collections.Generic.Dictionary<string, object> Parameters { get; set; } = new System.Collections.Generic.Dictionary<string, object>(); }
    /// <summary>
    /// ZRecipeBrowser WinForms control.
    /// </summary>
    [ToolboxItem(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZRecipeBrowser : Control
    {        public System.Collections.Generic.List<Recipe> Recipes { get; set; } = new System.Collections.Generic.List<Recipe>();
        public Recipe SelectedRecipe { get; set; }
        public event EventHandler RecipeSelected;
        protected virtual void OnRecipeSelected(EventArgs e) => RecipeSelected?.Invoke(this, e);
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
        }
    }

}
