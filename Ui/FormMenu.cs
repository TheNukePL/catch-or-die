using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace CatchOrDie
{
    // главное меню: кнопки, панели настроек/информации/рекордов, переход в игру
    public class FormMenu : Form
    {
        // ── раскладка меню ──
        const float titleFontBase = 42f;   // базовый размер шрифта заголовка
        const float titleY = 0.08f;        // отступ заголовка от верха (доля высоты окна)
        const float btnStartY = 0.34f;     // Y первой кнопки (доля высоты окна)
        const float btnStepY = 0.12f;      // шаг между кнопками (доля высоты окна)

        const int PanelW = 360;
        const int PanelH = 500;
        const int AnimStep = 30;           // скорость выезда панели, px за тик
        int panelAnimMs = 10;

        // ── раскладка панелей: позиции и размеры правятся вручную ──
        // координаты внутри панели настроек (360 x 500)
        static int nameBoxX = 150, nameBoxY = 65, nameBoxW = 160;      // поле ника
        static int rowX = 40;                                          // левый край строк настроек
        static int diffLblY = 140, diffY = 168, diffW = 280, rowH = 30;   // выбор сложности
        static int bgLblY = 220, prevY = 245, prevW = 88, prevH = 50, prevGapX = 100;  // превью фонов
        static int resLblY = 315, resY = 343, resW = 280;              // выбор разрешения
        static int fullscreenY = 390, musicY = 425, soundY = 455;      // переключатели
        static int toggleW = 280, toggleH = 30;
        static int toggleBox = 24;         // сторона квадратика галочки
        static bool toggleShowBox = true;  // false — если галочка нарисована на png панели
        static int recordsX = 30, recordsY = 100, recordsLineH = 22, recordsFontPx = 13;
        static int rowFontPx = 14, labelFontPx = 13;

        PictureBox bg;
        Label title;
        PixelButton[] buttons = new PixelButton[5];
        string[] normalImgs = { "btn_play.png", "btn_settings.png", "btn_info.png", "btn_records.png", "btn_exit.png" };
        string[] hoverImgs  = { "btn_play_hover.png", "btn_settings_hover.png", "btn_info_hover.png", "btn_records_hover.png", "btn_exit_hover.png" };

        System.Windows.Forms.Timer animTimer;
        Panel panelSettings, panelInfo, panelRecords;
        Panel[] allPanels;
        Panel activePanel = null;
        bool panelOpen = false;

        TextBoxBase txtName;               // RichTextBox ради прозрачного фона
        TransparentSelector selDiff, selRes;
        TransparentToggle tglFullscreen, tglMusic, tglSound;
        PictureBox[] previews = new PictureBox[3];
        List<Size> resModes;               // разрешений, которые поддерживает монитор

        bool uiReady = false;

        Dictionary<Panel, Image> panelImages;

        public FormMenu()
        {
            Text = "Catch or die — Главное меню";
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(26, 28, 44);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);

            bg = new PictureBox();
            bg.SizeMode = PictureBoxSizeMode.StretchImage;
            bg.Image = Art.Background();
            Controls.Add(bg);
            bg.SendToBack();

            title = new Label();
            title.Text = "CATCH OR DIE";
            title.ForeColor = Color.FromArgb(255, 214, 120);
            title.BackColor = Color.Transparent;
            title.AutoSize = true;
            bg.Controls.Add(title);

            for (int i = 0; i < 5; i++)
            {
                buttons[i] = MakeButton(i);
                buttons[i].BringToFront();
            }

            CreateSettingsPanel();
            CreateInfoPanel();
            CreateRecordsPanel();
            allPanels = new Panel[] { panelSettings, panelInfo, panelRecords };

            // панели на задний план, кнопки на передний
            foreach (Panel p in allPanels) p.SendToBack();
            foreach (PixelButton b in buttons) b.BringToFront();

            animTimer = new System.Windows.Forms.Timer();
            animTimer.Interval = panelAnimMs;
            animTimer.Tick += AnimTick;

            ApplyWindowSize();
            InitialLayout();
            AudioManager.PlayBgm("mainmenu.wav");
        }

        PixelButton MakeButton(int index)
        {
            PixelButton pb = new PixelButton();
            pb.NormalImage = Art.Get(normalImgs[index]);
            pb.HoverImage  = Art.Get(hoverImgs[index]);
            pb.Click += (s, e) => OnButton(index);
            bg.Controls.Add(pb);
            return pb;
        }

        // ------------------------------------------------ панели

        // на панель вешается PNG-фон, который рисую сам в Paint
        void ApplyPanelStyle(Panel p, string bgFile)
        {
            p.BackgroundImage = null;
            p.BackColor = Color.Transparent;

            if (panelImages == null) panelImages = new Dictionary<Panel, Image>();

            Image img = Art.TryGet(bgFile);
            if (img != null)
                panelImages[p] = img;
            else
                panelImages.Remove(p);

            p.Paint -= Panel_Paint;
            p.Paint += Panel_Paint;

            p.Invalidate();
        }

        void Panel_Paint(object sender, PaintEventArgs e)
        {
            Panel p = (Panel)sender;
            if (panelImages != null && panelImages.ContainsKey(p))
            {
                e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                e.Graphics.DrawImage(panelImages[p], new Rectangle(0, 0, p.Width, p.Height));
            }

            if (p == panelRecords)
                DrawRecords(e.Graphics);
        }

        Panel MakePanel(string bgFile)
        {
            Panel p = new BufferedPanel();
            p.Size = new Size(PanelW, PanelH);
            ApplyPanelStyle(p, bgFile);
            p.BorderStyle = BorderStyle.None;
            bg.Controls.Add(p);
            p.BringToFront();

            return p;
        }

        void AddTitle(Panel p, string text)
        {
            Label t = new Label();
            t.Text = text;
            t.Font = UiFont.Pixel(22, FontStyle.Bold);
            t.ForeColor = AppSettings.UiAccent;
            t.BackColor = Color.Transparent;
            t.AutoSize = true;
            t.Location = new Point(30, 15);
            t.Tag = "accent";   // RecolorPanels такие метки не перекрашивает
            p.Controls.Add(t);
        }

        void AddLabel(Panel p, string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.ForeColor = AppSettings.UiText;
            l.BackColor = Color.Transparent;
            l.Font = UiFont.Pixel(labelFontPx);
            l.AutoSize = true;
            l.Location = new Point(x, y);
            p.Controls.Add(l);
        }

        LinkLabel MakeLink(Panel p, string text, int y)
        {
            LinkLabel lnk = new LinkLabel();
            lnk.Text = text;
            lnk.Font = UiFont.Pixel(labelFontPx);
            lnk.LinkColor = AppSettings.UiAccent;
            lnk.ActiveLinkColor = AppSettings.UiText;
            lnk.BackColor = Color.Transparent;
            lnk.AutoSize = true;
            lnk.Location = new Point(30, y);
            p.Controls.Add(lnk);
            return lnk;
        }

        void AddBackButton(Panel p)
        {
            PictureBox back = new PictureBox();
            back.Image = Art.Get("btn_close.png");
            back.SizeMode = PictureBoxSizeMode.StretchImage;
            back.Size = new Size(32, 32);
            back.Location = new Point(PanelW - 50, 12);
            back.BackColor = Color.Transparent;
            back.Click += (s, e) => ClosePanel();
            p.Controls.Add(back);
        }

        TransparentSelector MakeSelector(string[] items, int index, int x, int y, int w, int h)
        {
            TransparentSelector sel = new TransparentSelector();
            sel.Font = UiFont.Pixel(rowFontPx);
            sel.SetItems(items, index);
            sel.Location = new Point(x, y);
            sel.Size = new Size(w, h);
            return sel;
        }

        TransparentToggle MakeToggle(string text, bool state, int x, int y)
        {
            TransparentToggle t = new TransparentToggle();
            t.Text = text;
            t.Checked = state;
            t.BoxSize = toggleBox;
            t.ShowBox = toggleShowBox;
            t.Font = UiFont.Pixel(rowFontPx);
            t.Location = new Point(x, y);
            t.Size = new Size(toggleW, toggleH);
            return t;
        }

        void CreateSettingsPanel()
        {
            panelSettings = MakePanel("settings.png");

            // ник (текст "Ник" обычно нарисован на png панели)
            txtName = new TransparentTextBox();
            txtName.Font = UiFont.Pixel(rowFontPx);
            txtName.ForeColor = AppSettings.UiText;
            txtName.Location = new Point(nameBoxX, nameBoxY);
            txtName.Width = nameBoxW;
            txtName.Text = AppSettings.PlayerName;
            txtName.TextChanged += (s, e) => AppSettings.PlayerName = txtName.Text.Trim();
            panelSettings.Controls.Add(txtName);

            // сложность
            AddLabel(panelSettings, "Сложность:", rowX, diffLblY);
            selDiff = MakeSelector(new[] { "Easy", "Normal", "Hard" }, AppSettings.DifficultyIndex,
                rowX, diffY, diffW, rowH);
            selDiff.SelectedChanged += (s, e) => AppSettings.DifficultyIndex = selDiff.SelectedIndex;
            panelSettings.Controls.Add(selDiff);

            // фон
            AddLabel(panelSettings, "Фон:", rowX, bgLblY);
            for (int i = 0; i < 3; i++)
            {
                previews[i] = new PictureBox();
                previews[i].Image = Art.Get(AppSettings.BgFiles[i]);
                previews[i].SizeMode = PictureBoxSizeMode.StretchImage;
                previews[i].Size = new Size(prevW, prevH);
                previews[i].Location = new Point(rowX + i * prevGapX, prevY);
                previews[i].Tag = i;
                previews[i].Click += PreviewClick;
                panelSettings.Controls.Add(previews[i]);
            }
            HighlightPreview();

            // разрешение окна — список из режимов, которые монитор реально поддерживает
            AddLabel(panelSettings, "Разрешение окна:", rowX, resLblY);
            resModes = DisplayModes.Modes();
            string[] resTexts = new string[resModes.Count];
            for (int i = 0; i < resModes.Count; i++)
                resTexts[i] = resModes[i].Width + " x " + resModes[i].Height;

            Rectangle scr = Screen.PrimaryScreen.Bounds;
            int idx = resModes.FindIndex(m => m.Width == AppSettings.WindowWidth && m.Height == AppSettings.WindowHeight);
            if (idx < 0) idx = resModes.FindIndex(m => m.Width == scr.Width && m.Height == scr.Height);
            if (idx < 0) idx = 0;

            selRes = MakeSelector(resTexts, idx, rowX, resY, resW, rowH);
            selRes.SelectedChanged += (s, e) =>
            {
                if (!uiReady) return;   // выбор при создании панели ничего не должен менять
                Size m = resModes[selRes.SelectedIndex];
                AppSettings.WindowWidth = m.Width;
                AppSettings.WindowHeight = m.Height;
                ApplyWindowSize();
                ReflowLayout();
            };
            panelSettings.Controls.Add(selRes);

            // переключатели: полный экран, музыка, звук
            tglFullscreen = MakeToggle("Полный экран", AppSettings.Fullscreen, rowX, fullscreenY);
            tglFullscreen.CheckedChanged += (s, e) => { AppSettings.Fullscreen = tglFullscreen.Checked; ApplyWindowSize(); ReflowLayout(); };
            panelSettings.Controls.Add(tglFullscreen);

            tglMusic = MakeToggle("Музыка", AppSettings.MusicOn, rowX, musicY);
            tglMusic.CheckedChanged += (s, e) => { AppSettings.MusicOn = tglMusic.Checked; AudioManager.ApplyAudioSettings(); };
            panelSettings.Controls.Add(tglMusic);

            tglSound = MakeToggle("Звук", AppSettings.SoundOn, rowX, soundY);
            tglSound.CheckedChanged += (s, e) => AppSettings.SoundOn = tglSound.Checked;
            panelSettings.Controls.Add(tglSound);

            AddBackButton(panelSettings);
        }

        void CreateInfoPanel()
        {
            panelInfo = MakePanel("empty.png");
            AddTitle(panelInfo, "ИНФОРМАЦИЯ");

            Label lbl = new Label();
            lbl.Text = "Игра: Catch or die\nАвтор: [yu0m1]";
            lbl.Font = UiFont.Pixel(14);
            lbl.ForeColor = AppSettings.UiText;
            lbl.BackColor = Color.Transparent;
            lbl.Location = new Point(30, 100);
            lbl.AutoSize = true;
            panelInfo.Controls.Add(lbl);

            LinkLabel lnkTg = MakeLink(panelInfo, "Telegram: @yu0m1", 180);
            lnkTg.Click += (s, e) => Open("https://t.me/yu0m1");

            AddBackButton(panelInfo);
        }

        void CreateRecordsPanel()
        {
            panelRecords = MakePanel("empty.png");
            AddTitle(panelRecords, "РЕКОРДЫ");
            AddBackButton(panelRecords);
        }

        // рекорды рисую прямо на панели: обычный ListBox непрозрачный, а тут
        // сквозь список виден фон панели. Читаю файл на каждой перерисовке —
        // список всегда свежий и перезагрузка не нужна
        void DrawRecords(Graphics g)
        {
            using (Font f = UiFont.Pixel(recordsFontPx))
            using (SolidBrush b = new SolidBrush(AppSettings.UiText))
            {
                var records = RecordsStorage.Load();
                if (records.Count == 0)
                {
                    g.DrawString("Рекордов пока нет — сыграй первую партию!", f, b, recordsX, recordsY);
                    return;
                }

                int place = 1;
                int y = recordsY;
                foreach (var r in records)
                {
                    g.DrawString(place + ". " + r.Name.PadRight(12) + " " + r.Score + " очк.", f, b, recordsX, y);
                    place++;
                    y += recordsLineH;
                    if (y > PanelH - recordsLineH) break;   // рисую сколько влезает в панель
                }
            }
        }

        // путь со скругленными углами, им обрезается панель при анимации
        private System.Drawing.Drawing2D.GraphicsPath GetRoundedRect(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            Size size = new Size(diameter, diameter);
            Rectangle arc = new Rectangle(bounds.Location, size);
            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();

            if (radius == 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);

            path.CloseFigure();
            return path;
        }

        // ------------------------------------------------ анимация панелей

        void TogglePanel(Panel panel)
        {
            if (panelOpen && activePanel == panel)
            {
                ClosePanel();
                return;
            }
            activePanel = panel;
            panelOpen = true;
            panel.BringToFront();
            animTimer.Start();
        }

        void ClosePanel()
        {
            panelOpen = false;
            animTimer.Start();
        }

        int ButtonTargetX()
        {
            // в координатах bg: контролы лежат на нём, а он уезжает за края окна
            return (ClientSize.Width - buttons[0].Width) / 2 - bg.Left;
        }

        // панель либо спрятана под кнопками, либо выехала вправо
        int PanelTargetX(Panel panel)
        {
            int slideGap = 20;

            int bw = buttons[0].Width;
            int bx = ButtonTargetX();
            int buttonsRight = bx + bw;

            if (!panelOpen || panel != activePanel)
                return buttonsRight - panel.Width;
            return buttonsRight + slideGap;
        }

        int PanelTargetY()
        {
            int minGap = 10;

            int top = buttons[0].Top;
            int bottom = buttons[4].Top + buttons[4].Height;
            int groupCenter = (top + bottom) / 2;

            int y = groupCenter - PanelH / 2;

            // границы тоже в координатах bg: окно минус сдвиг фона
            int minY = -bg.Top + minGap;
            int maxY = ClientSize.Height - bg.Top - PanelH - minGap;
            return Math.Max(minY, Math.Min(y, maxY));
        }

        // панель видна только там, где она вылезла из-под кнопок
        void ApplyPanelClip(Panel panel)
        {
            int cornerRadius = 16;

            if (activePanel == null || panel != activePanel)
            {
                panel.Visible = false;
                return;
            }

            panel.Visible = true;

            int bx = ButtonTargetX();
            int buttonsRight = bx + buttons[0].Width;
            int localLeft = buttonsRight - panel.Left;

            if (localLeft < 0) localLeft = 0;
            if (localLeft > panel.Width) localLeft = panel.Width;

            int visibleWidth = panel.Width - localLeft;

            if (visibleWidth <= 0)
            {
                panel.Visible = false;
                return;
            }

            Rectangle visibleRect = new Rectangle(localLeft, 0, visibleWidth, panel.Height);
            using (var path = GetRoundedRect(visibleRect, cornerRadius))
            {
                panel.Region = new Region(path);
            }
        }

        // тик анимации: двигаю панели к целям, когда всё доехало — стопаю таймер
        void AnimTick(object sender, EventArgs e)
        {
            bool done = true;
            int py = PanelTargetY();

            foreach (Panel p in allPanels)
            {
                int px = PanelTargetX(p);
                if (p.Left != px)
                {
                    p.Left = MoveToward(p.Left, px);
                    done = false;
                }
                if (p.Top != py)
                {
                    p.Top = MoveToward(p.Top, py);
                    done = false;
                }
                ApplyPanelClip(p);
            }

            if (done)
            {
                foreach (Panel p in allPanels) ApplyPanelClip(p);

                if (!panelOpen)
                {
                    activePanel = null;
                    foreach (Panel p in allPanels) ApplyPanelClip(p);
                }

                animTimer.Stop();
            }
        }

        int MoveToward(int current, int target)
        {
            if (Math.Abs(current - target) <= AnimStep) return target;
            return current + Math.Sign(target - current) * AnimStep;
        }

        // ------------------------------------------------ размер окна и раскладка

        void ApplyWindowSize()
        {
            if (AppSettings.Fullscreen)
            {
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.FixedSingle;
                WindowState = FormWindowState.Normal;
                Size want = new Size(AppSettings.WindowWidth, AppSettings.WindowHeight);
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                if (want.Width > wa.Width) want.Width = wa.Width;     // окно не влезает — сжимаем до экрана
                if (want.Height > wa.Height) want.Height = wa.Height;
                ClientSize = want;
            }
        }

        // фон растягивается с сохранением пропорций, лишнее уходит за края окна.
        // на 4:3 картинка фона шире окна, и её Location уходит в минус
        void FitBackground(int w, int h)
        {
            Image img = Art.Background();
            float srcAspect = (float)img.Width / img.Height;
            float winAspect = (float)w / h;
            int bgW, bgH;
            if (winAspect > srcAspect) { bgW = w; bgH = (int)Math.Ceiling(w / srcAspect); }
            else { bgH = h; bgW = (int)Math.Ceiling(h * srcAspect); }
            bg.Location = new Point((w - bgW) / 2, (h - bgH) / 2);
            bg.Size = new Size(bgW, bgH);
        }

        // размер кнопок кратен исходнику, иначе пиксели плывут.
        // масштаб считаю от высоты окна: раскладка вертикальная, и на 4:3
        // кнопки должны расти вместе с ней
        void SizeButtons()
        {
            int srcW = 56;
            int srcH = 12;
            int minScale = 4;
            int scaleBaseH = 135;   // 1080/135 = 8x, 960/135 = 7x, 540/135 = 4x

            int scale = Math.Max(minScale, (int)Math.Round(ClientSize.Height / (float)scaleBaseH));
            int bw = srcW * scale;
            int bh = srcH * scale;
            for (int i = 0; i < 5; i++)
                buttons[i].Size = new Size(bw, bh);
        }

        // заголовок, фон и кнопки — общая часть InitialLayout и ReflowLayout
        void LayoutTitleAndButtons()
        {
            int w = ClientSize.Width, h = ClientSize.Height;

            FitBackground(w, h);

            // все контролы лежат на bg, а он при cover-обрезке уезжает за края окна
            // (на 4:3 он шире окна), поэтому из оконных координат вычитаю сдвиг фона
            int offX = bg.Left, offY = bg.Top;

            title.Font = UiFont.Pixel(titleFontBase * (h / 540f), FontStyle.Bold);
            Size tsize = TextRenderer.MeasureText(title.Text, title.Font);
            title.Size = tsize;
            title.Location = new Point((w - tsize.Width) / 2 - offX, (int)(h * titleY) - offY);

            SizeButtons();
            int bx = (w - buttons[0].Width) / 2 - offX;
            for (int i = 0; i < 5; i++)
            {
                buttons[i].Left = bx;
                buttons[i].Top = (int)(h * (btnStartY + i * btnStepY)) - offY;
                buttons[i].BringToFront();
            }
        }

        void InitialLayout()
        {
            LayoutTitleAndButtons();

            int py = PanelTargetY();
            foreach (Panel p in allPanels)
            {
                p.Top = py;
                p.Left = buttons[0].Right - p.Width;
                ApplyPanelClip(p);
            }

            uiReady = true;
        }

        void ReflowLayout()
        {
            if (!uiReady)
            {
                InitialLayout();
                return;
            }

            LayoutTitleAndButtons();

            int py = PanelTargetY();
            foreach (Panel p in allPanels) p.Top = py;

            if (!animTimer.Enabled)
            {
                foreach (Panel p in allPanels)
                {
                    p.Left = buttons[0].Right - p.Width;
                    ApplyPanelClip(p);
                }
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ReflowLayout();
        }

        // ------------------------------------------------ клики

        void PreviewClick(object sender, EventArgs e)
        {
            AppSettings.BgIndex = (int)((PictureBox)sender).Tag;
            HighlightPreview();
            bg.Image = Art.Background();
            RecolorPanels();
        }

        // смена фона — перекрашиваю панели и контролы под новую тему
        void RecolorPanels()
        {
            ApplyPanelStyle(panelSettings, "settings.png");
            ApplyPanelStyle(panelInfo,     "empty.png");
            ApplyPanelStyle(panelRecords,  "empty.png");

            txtName.ForeColor = AppSettings.UiText;
            txtName.Invalidate();

            // свои контролы и так читают цвета темы при отрисовке, их надо просто перерисовать
            foreach (Panel p in allPanels)
                foreach (Control c in p.Controls)
                {
                    if (c is Label && (c.Tag as string) != "accent") c.ForeColor = AppSettings.UiText;
                    if (c is LinkLabel) ((LinkLabel)c).LinkColor = AppSettings.UiAccent;
                    if (c is TransparentToggle || c is TransparentSelector) c.Invalidate();
                }

            panelRecords.Invalidate();   // рекорды рисуются в Paint панели
        }

        void HighlightPreview()
        {
            for (int i = 0; i < 3; i++)
                previews[i].BorderStyle = (i == AppSettings.BgIndex)
                    ? BorderStyle.FixedSingle : BorderStyle.None;
        }

        void Open(string url)
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
            catch { }
        }

        void OnButton(int index)
        {
            AudioManager.PlaySfx("click.wav");

            switch (index)
            {
                case 0:
                    // пока игра открыта, вторую не открываем
                    foreach (Form f in Application.OpenForms)
                        if (f is FormGame) return;

                    AudioManager.StopBgm();
                    FormGame game = new FormGame(AppSettings.PlayerName);
                    if (!AppSettings.Fullscreen)
                    {
                        game.StartPosition = FormStartPosition.Manual;
                        game.Bounds = this.Bounds;   // игра открывается ровно на месте меню
                    }
                    game.Show(this);
                    Hide();   // меню прячется сразу, не отдельным сообщением — переход без вспышки
                    game.Activate();
                    break;
                case 1:
                    TogglePanel(panelSettings);
                    break;
                case 2:
                    TogglePanel(panelInfo);
                    break;
                case 3:
                    TogglePanel(panelRecords);   // рекорды перечитываются при отрисовке панели
                    break;
                case 4:
                    Close();
                    break;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            AppSettings.Save();
            base.OnFormClosed(e);
            Application.Exit();
        }
    }
}
