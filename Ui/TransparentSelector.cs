using System;
using System.Drawing;
using System.Windows.Forms;

namespace CatchOrDie
{
    // прозрачный выбор значения вместо ComboBox: рисую только две стрелки и текст.
    // клик по левой половине возвращает к предыдущему значению, по правой — к следующему,
    // список по кругу. Стрелки нарисованы треугольниками, поэтому не зависят от шрифта
    class TransparentSelector : Control
    {
        public string[] Items = new string[0];
        public int SelectedIndex = -1;

        public event EventHandler SelectedChanged;

        public TransparentSelector()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public void SetItems(string[] items, int index)
        {
            Items = items;
            SelectedIndex = index;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            if (SelectedIndex < 0 || SelectedIndex >= Items.Length) return;

            Color text = AppSettings.UiText;
            Color arrow = AppSettings.UiAccent;
            int cy = Height / 2;

            DrawLeftArrow(e.Graphics, 6, cy, arrow);
            DrawRightArrow(e.Graphics, Width - 14, cy, arrow);

            TextRenderer.DrawText(e.Graphics, Items[SelectedIndex], Font,
                new Rectangle(24, 0, Width - 48, Height),
                text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        void DrawLeftArrow(Graphics g, int x, int cy, Color c)
        {
            using (SolidBrush b = new SolidBrush(c))
            {
                Point[] pts = { new Point(x + 8, cy - 7), new Point(x + 8, cy + 7), new Point(x, cy) };
                g.FillPolygon(b, pts);
            }
        }

        void DrawRightArrow(Graphics g, int x, int cy, Color c)
        {
            using (SolidBrush b = new SolidBrush(c))
            {
                Point[] pts = { new Point(x, cy - 7), new Point(x, cy + 7), new Point(x + 8, cy) };
                g.FillPolygon(b, pts);
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (Items.Length == 0) return;

            int dir = e.X < Width / 2 ? -1 : 1;
            SelectedIndex = (SelectedIndex + dir + Items.Length) % Items.Length;
            Invalidate();
            if (SelectedChanged != null) SelectedChanged(this, EventArgs.Empty);
        }
    }
}
