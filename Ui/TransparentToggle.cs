using System;
using System.Drawing;
using System.Windows.Forms;

namespace CatchOrDie
{
    // прозрачный переключатель вместо CheckBox: рисую только квадратик с крестиком
    // и текст, без подложки — сквозь контрол видна png-панель.
    // размер квадратика меняется через BoxSize; если галочка нарисована на самой
    // панели, ставим ShowBox = false и остаётся просто кликабельная зона с текстом
    class TransparentToggle : Control
    {
        public bool Checked;
        public int BoxSize = 24;
        public bool ShowBox = true;

        public event EventHandler CheckedChanged;

        public TransparentToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            Color c = AppSettings.UiText;
            if (!Enabled) c = Color.FromArgb(120, c);

            int boxY = (Height - BoxSize) / 2;
            int textX = 0;

            if (ShowBox)
            {
                using (Pen p = new Pen(c, 2))
                    e.Graphics.DrawRectangle(p, 1, boxY, BoxSize - 2, BoxSize - 2);

                // крестик внутри рисую линиями, чтоб не зависеть от глифов шрифта
                if (Checked)
                {
                    int m = BoxSize / 4;
                    using (Pen p = new Pen(c, 3))
                    {
                        e.Graphics.DrawLine(p, m, boxY + m, BoxSize - m, boxY + BoxSize - m);
                        e.Graphics.DrawLine(p, BoxSize - m, boxY + m, m, boxY + BoxSize - m);
                    }
                }
                textX = BoxSize + 10;
            }

            TextRenderer.DrawText(e.Graphics, Text, Font,
                new Rectangle(textX, 0, Width - textX, Height),
                c, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Checked = !Checked;
            Invalidate();
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }
    }
}
