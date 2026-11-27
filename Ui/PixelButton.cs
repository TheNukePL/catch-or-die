using System.Drawing;
using System.Windows.Forms;

namespace CatchOrDie
{
    // кнопка-картинка. Region вырезается по непрозрачным пикселям, поэтому клик
    // работает только по нарисованной части кнопки, а не по всему прямоугольнику
    public class PixelButton : Control
    {
        public Image NormalImage;
        public Image HoverImage;
        public bool Hovered = false;

        public PixelButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.SupportsTransparentBackColor |
                    ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        private void UpdateRegion()
        {
            Image img = Hovered ? HoverImage : NormalImage;
            if (img == null) { Region = null; return; }

            using (Bitmap bmp = new Bitmap(img, Width, Height))
            {
                System.Drawing.Drawing2D.GraphicsPath path =
                    new System.Drawing.Drawing2D.GraphicsPath();

                // идем по строкам и добавляем в path полоски непрозрачных пикселей
                for (int y = 0; y < bmp.Height; y++)
                {
                    int startX = -1;
                    for (int x = 0; x < bmp.Width; x++)
                    {
                        bool opaque = bmp.GetPixel(x, y).A > 10;
                        if (opaque && startX < 0) startX = x;
                        if ((!opaque || x == bmp.Width - 1) && startX >= 0)
                        {
                            int endX = opaque ? x : x - 1;
                            path.AddRectangle(new Rectangle(startX, y, endX - startX + 1, 1));
                            startX = -1;
                        }
                    }
                }
                Region = new Region(path);
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateRegion();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // без NearestNeighbor картинка мылится
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;

            Image img = Hovered ? HoverImage : NormalImage;
            if (img != null)
                e.Graphics.DrawImage(img, new Rectangle(0, 0, Width, Height));
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            Hovered = true;
            UpdateRegion();
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            Hovered = false;
            UpdateRegion();
            Invalidate();
            base.OnMouseLeave(e);
        }
    }
}
