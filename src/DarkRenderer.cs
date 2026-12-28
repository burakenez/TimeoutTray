using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

/// <summary>Draws the menu to match the Windows dark theme.</summary>
class DarkRenderer : ToolStripProfessionalRenderer
{
    static readonly Color Text = Color.White;
    static readonly Color Highlight = Color.FromArgb(65, 65, 65);
    static readonly Color DisabledText = Color.FromArgb(170, 170, 170);

    public DarkRenderer() : base(new DarkColors())
    {
        RoundedEdges = false;
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected || !e.Item.Enabled) return;
        using (Brush brush = new SolidBrush(Highlight))
            e.Graphics.FillRectangle(brush, 2, 0, e.Item.Width - 3, e.Item.Height);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        // Drawn here because the base class uses a fixed, too dark gray for disabled items.
        TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle,
            e.Item.Enabled ? Text : DisabledText, e.TextFormat);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = Text;
        base.OnRenderArrow(e);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        // The built-in checkmark is a black image, so draw a white one.
        Rectangle r = e.ImageRectangle;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (Pen pen = new Pen(Text, r.Width / 9f))
            e.Graphics.DrawLines(pen, new[] {
                new PointF(r.X + r.Width * 0.2f, r.Y + r.Height * 0.5f),
                new PointF(r.X + r.Width * 0.42f, r.Y + r.Height * 0.72f),
                new PointF(r.X + r.Width * 0.8f, r.Y + r.Height * 0.28f)
            });
        e.Graphics.SmoothingMode = SmoothingMode.Default;
    }

    class DarkColors : ProfessionalColorTable
    {
        static readonly Color Background = Color.FromArgb(43, 43, 43);
        static readonly Color Line = Color.FromArgb(80, 80, 80);

        public override Color ToolStripDropDownBackground { get { return Background; } }
        public override Color ImageMarginGradientBegin { get { return Background; } }
        public override Color ImageMarginGradientMiddle { get { return Background; } }
        public override Color ImageMarginGradientEnd { get { return Background; } }
        public override Color MenuBorder { get { return Line; } }
        public override Color SeparatorDark { get { return Line; } }
    }
}
