using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CatchOrDie
{
    // однострочное поле ввода с прозрачным фоном. RichTextBox взят потому что
    // обычный TextBox не умеет Color.Transparent, а с WS_EX_TRANSPARENT сквозь
    // него видна панель
    class TransparentTextBox : RichTextBox
    {
        [DllImport("user32.dll")]
        static extern bool MoveWindow(IntPtr hWnd, int x, int y, int w, int h, bool repaint);

        public TransparentTextBox()
        {
            BorderStyle = BorderStyle.None;
            Multiline = false;   // чтобы Enter не делал новую строку
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x20;   // WS_EX_TRANSPARENT
                return cp;
            }
        }

        // у RichTextBox высота всегда под многострочность, поэтому задаю сам по тексту
        void ApplyHeight()
        {
            if (!IsHandleCreated) return;
            int h = TextRenderer.MeasureText("Ag", Font).Height + 2;
            MoveWindow(Handle, Left, Top, Width, h, true);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyHeight();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            ApplyHeight();
        }

        // с WS_EX_TRANSPARENT контрол сам не перерисовывается при смене фокуса,
        // без этого текст залипает после клика мимо
        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }
    }
}
