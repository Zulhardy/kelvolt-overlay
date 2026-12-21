using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Wv2Overlay.Ui
{
    /// <summary>Draws the right-click menu in the overlay's dark colours.</summary>
    public sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public static readonly Color Background = Color.FromArgb(0x16, 0x1F, 0x29);
        public static readonly Color Hover = Color.FromArgb(0x22, 0x30, 0x3F);
        public static readonly Color TextColor = Color.FromArgb(0xDF, 0xE7, 0xEF);
        public static readonly Color Secondary = Color.FromArgb(0x8F, 0xA3, 0xB8);
        public static readonly Color Border = Color.FromArgb(0x2E, 0x3B, 0x4A);
        public static readonly Color Accent = Color.FromArgb(0x17, 0xA9, 0xE1);
        public static readonly Color Ok = Color.FromArgb(0x2F, 0xCC, 0x71);

        public DarkMenuRenderer() { RoundedEdges = false; }

        /// <summary>The status line and the heading are labels: they never light up.</summary>
        private static bool IsLabel(ToolStripItem item) => item.Name == "status" || item.Name == "layoutHeader";

        private static void Fill(Graphics g, Color color, Rectangle area)
        {
            using var brush = new SolidBrush(color);
            g.FillRectangle(brush, area);
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) => Fill(e.Graphics, Background, e.AffectedBounds);

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) => Fill(e.Graphics, Background, e.AffectedBounds);

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using var pen = new Pen(Border);
            e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            bool lit = e.Item.Selected && e.Item.Enabled && !IsLabel(e.Item);
            Fill(e.Graphics, lit ? Hover : Background, new Rectangle(2, 0, e.Item.Width - 4, e.Item.Height));
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            bool shortcut = e.Text != e.Item.Text;
            e.TextColor = shortcut || e.Item.Name == "layoutHeader" ? Secondary : TextColor;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using var pen = new Pen(Border);
            int y = e.Item.Height / 2;
            e.Graphics.DrawLine(pen, 0, y, e.Item.Width, y);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Secondary;
            base.OnRenderArrow(e);
        }

        /// <summary>A dot for the layout in use, a tick for settings that are on.</summary>
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var name = e.Item.Name ?? "";
            bool dot = name.StartsWith("layout.") || name.StartsWith("custom.");
            var smoothing = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            TextRenderer.DrawText(e.Graphics, dot ? "●" : "✓", e.Item.Font, e.ImageRectangle, Accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            e.Graphics.SmoothingMode = smoothing;
        }
    }
}
