using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CatchOrDie
{
    // игровое окно: игровой цикл, спавн, коллизии и отрисовка
    public class FormGame : Form
    {
        // игрок
        int playerSize = 64;
        int playerStartX = (AppSettings.GameWidth - 64) / 2;
        int groundGap = 72;            // зазор между игроком и нижним краем поля
        int playerSpeed = 15;          // пикселей за тик
        int walkAnimFrames = 8;        // раз в сколько тиков меняется кадр ходьбы
        int idleAnimFrames = 15;       // раз в сколько тиков меняется кадр покоя

        int startLives = 5;
        int catchAnimFrames = 10;      // длина анимации поимки в тиках
        int hurtAnimFrames = 15;       // длина анимации урона в тиках

        int bonusDuration = 150;       // сколько тиков живут магнит и замедление
        float slowFactor = 0.5f;
        int magnetPull = 2;            // сколько пикселей за тик магнит тянет предмет

        // спавн
        double spawnChance = 0.03;     // шанс спавна за тик
        int spawnGapTicks = 12;        // пауза после спавна, без неё предметы летят "пачкой"
        int maxItemsOnScreen = 6;      // сколько предметов может висеть одновременно
        int[] spawnReach = { 370, 330, 300 };  // максимальный отлёт предмета от игрока (Easy/Normal/Hard)
        int speedBonusFromScore = 40;  // каждые сколько очков скорость падения +1
        int spawnCooldown = 0;

        System.Windows.Forms.Timer gameTimer;
        Random rnd = new Random();

        List<Item> items = new List<Item>();

        Rectangle playerBox;
        bool moveLeft = false, moveRight = false;
        int walkFrame = 0;             // 0..2 — кадры ходьбы walk1-walk3
        int idleFrame = 0;             // 0..1 — кадры покоя stand/stand2
        int frameCounter = 0;
        int catchAnim = 0;
        int hurtAnim = 0;

        int score = 0, lives;
        int slowTimer = 0, magnetTimer = 0;
        string playerName;

        bool paused = false, gameOver = false;

        Rectangle btnResume, btnPauseMenu, btnRetry, btnOverMenu;
        int hoveredButton = -1;

        Image pauseBg;
        Image gameOverBg;

        public FormGame(string name)
        {
            playerName = name;
            Text = "Catch or die — игрок: " + name;
            DoubleBuffered = true;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

            playerBox = new Rectangle(playerStartX, 404, playerSize, playerSize);
            lives = startLives;

            pauseBg    = Art.TryGet("panel_pause.png") ?? Art.TryGet("empty.png");
            gameOverBg = Art.TryGet("panel_gameover.png") ?? Art.TryGet("empty.png");

            if (AppSettings.Fullscreen)
            {
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.FixedSingle;
                Size want = new Size(AppSettings.WindowWidth, AppSettings.WindowHeight);
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                if (want.Width > wa.Width) want.Width = wa.Width;     // окно должно влезать в экран
                if (want.Height > wa.Height) want.Height = wa.Height;
                ClientSize = want;
            }
            SyncField();

            gameTimer = new System.Windows.Forms.Timer();
            gameTimer.Interval = AppSettings.TimerInterval;
            gameTimer.Tick += GameTick;
            gameTimer.Start();

            StartGame();
            AudioManager.PlayBgm("playing.wav");
        }

        // высота поля следует за пропорциями окна: 16:9 даёт 540, 4:3 даёт 720,
        // поэтому поле заполняет экран целиком
        void SyncField()
        {
            AppSettings.UpdateFieldHeight(ClientSize.Width, ClientSize.Height);
            playerBox.Y = AppSettings.GameHeight - playerSize - groundGap;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (ClientSize.Width > 10 && ClientSize.Height > 10) SyncField();
        }

        void StartGame()
        {
            score = 0;
            lives = startLives;
            slowTimer = 0;
            magnetTimer = 0;
            items.Clear();
            playerBox.X = playerStartX;
            paused = false;
            gameOver = false;
            hoveredButton = -1;
            gameTimer.Start();
        }

        // один тик игры: движение, спавн, коллизии, перерисовка
        void GameTick(object sender, EventArgs e)
        {
            if (paused || gameOver) return;

            MovePlayer();
            MoveObjects();
            SpawnItem();
            CheckCollision();
            UpdateHud();
            Invalidate();
        }

        void MovePlayer()
        {
            // A и D зажаты вместе — стоим на месте, анимация ходьбы не включается
            bool walking = moveLeft != moveRight;
            if (moveLeft && !moveRight) playerBox.X -= playerSpeed;
            if (moveRight && !moveLeft) playerBox.X += playerSpeed;
            if (playerBox.X < 0) playerBox.X = 0;
            if (playerBox.X > AppSettings.GameWidth - playerBox.Width)
                playerBox.X = AppSettings.GameWidth - playerBox.Width;

            frameCounter++;
            if (frameCounter >= (walking ? walkAnimFrames : idleAnimFrames))
            {
                frameCounter = 0;
                if (walking) walkFrame = (walkFrame + 1) % 3;
                else idleFrame = (idleFrame + 1) % 3;
            }
            if (catchAnim > 0) catchAnim--;
            if (hurtAnim > 0) hurtAnim--;
        }

        void MoveObjects()
        {
            // иду с конца списка, чтобы удалять элементы прямо во время обхода
            for (int i = items.Count - 1; i >= 0; i--)
            {
                Item it = items[i];
                it.Speed = Math.Min(Item.MaxFallSpeed, it.Speed + Item.Accel);

                float speed = it.Speed;
                if (slowTimer > 0) speed = Math.Max(1f, speed * slowFactor);

                // магнит тянет только очковые предметы
                if (magnetTimer > 0 && it.IsGood)
                    it.Bounds.X += Math.Sign(playerBox.X - it.Bounds.X) * magnetPull;

                it.Bounds.Y += (int)Math.Round(speed);

                if (it.Bounds.Y > AppSettings.GameHeight)
                {
                    items.RemoveAt(i);
                    if (it.IsGood) OnMiss();   // упущенный годный предмет — минус жизнь
                }
            }
        }

        void SpawnItem()
        {
            if (items.Count >= maxItemsOnScreen) return;
            if (spawnCooldown > 0) { spawnCooldown--; return; }
            if (rnd.NextDouble() > spawnChance) return;

            // проценты выпадения: яблоко 35, монета 20, кристалл 10, мусор 15,
            // бомба 10, магнит 5, часы 5
            int roll = rnd.Next(100);
            ItemKind kind;
            if (roll < 35) kind = ItemKind.Apple;
            else if (roll < 55) kind = ItemKind.Coin;
            else if (roll < 65) kind = ItemKind.Crystal;
            else if (roll < 80) kind = ItemKind.Trash;
            else if (roll < 90) kind = ItemKind.Bomb;
            else if (roll < 95) kind = ItemKind.Magnet;
            else kind = ItemKind.Clock;

            // спавним в радиусе от игрока: предмет из другого конца поля
            // физически не успеть поймать, игра превратилась бы в лотерею
            int reach = spawnReach[AppSettings.DifficultyIndex];
            int minX = Math.Max(0, playerBox.X - reach);
            int maxX = Math.Min(AppSettings.GameWidth - Item.Size, playerBox.Right + reach);
            int x = rnd.Next(minX, maxX + 1);

            int speed = AppSettings.BaseFallSpeed + rnd.Next(0, 2) + score / speedBonusFromScore;
            if (speed > Item.MaxFallSpeed) speed = (int)Item.MaxFallSpeed;

            items.Add(new Item(kind, x, -Item.Size, speed));
            spawnCooldown = spawnGapTicks;
        }

        void CheckCollision()
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                Item it = items[i];
                if (playerBox.IntersectsWith(it.Bounds))
                {
                    items.RemoveAt(i);
                    OnCatch(it);
                }
            }
        }

        void OnCatch(Item it)
        {
            if (it.IsGood)
            {
                AudioManager.PlaySfx("orb.wav");
                score += it.Points;
                catchAnim = catchAnimFrames;
            }
            else if (it.IsBonus)
            {
                AudioManager.PlaySfx("orb.wav");
                if (it.Kind == ItemKind.Magnet) magnetTimer = bonusDuration;
                if (it.Kind == ItemKind.Clock) slowTimer = bonusDuration;
            }
            else
            {
                if (it.Kind == ItemKind.Bomb) AudioManager.PlaySfx("explode.wav");
                else AudioManager.PlaySfx("damage.wav");
                LoseLife();
            }
        }

        void OnMiss()
        {
            AudioManager.PlaySfx("damage.wav");
            LoseLife();
        }

        void LoseLife()
        {
            lives--;
            hurtAnim = hurtAnimFrames;
            if (lives <= 0)
            {
                lives = 0;
                EndGame();
            }
        }

        void EndGame()
        {
            gameOver = true;
            paused = false;
            gameTimer.Stop();
            RecordsStorage.Add(playerName, score);
            AudioManager.PlaySfx("death.wav");
        }

        void UpdateHud()
        {
            if (slowTimer > 0) slowTimer--;
            if (magnetTimer > 0) magnetTimer--;
        }

        // ------------------------------------------------ отрисовка

        // масштаб и сдвиг: логическое поле 960 x GameHeight вписывается в окно
        void ComputeScale(out float k, out float offX, out float offY)
        {
            float kx = (float)ClientSize.Width / AppSettings.GameWidth;
            float ky = (float)ClientSize.Height / AppSettings.GameHeight;
            k = Math.Min(kx, ky);
            offX = (ClientSize.Width - AppSettings.GameWidth * k) / 2f;
            offY = (ClientSize.Height - AppSettings.GameHeight * k) / 2f;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.SmoothingMode = SmoothingMode.None;

            ComputeScale(out float k, out float offX, out float offY);

            g.Clear(Color.Black);
            // подложка на всё окно: там, где поле не дотягивается, видно продолжение фона
            g.DrawImage(Art.Background(), 0, 0, ClientSize.Width, ClientSize.Height);

            g.TranslateTransform(offX, offY);
            g.ScaleTransform(k, k);
            g.PixelOffsetMode = PixelOffsetMode.Half;

            g.DrawImage(Art.Background(), 0, 0, AppSettings.GameWidth, AppSettings.GameHeight);

            foreach (Item it in items)
                g.DrawImage(ItemImage(it.Kind), it.Bounds);

            // при движении влево спрайт зеркалится
            Image playerImg = GetPlayerImage();
            if (moveLeft && !moveRight)
            {
                var state = g.Save();
                g.TranslateTransform(playerBox.Right, playerBox.Top);
                g.ScaleTransform(-1, 1);
                g.DrawImage(playerImg, new Rectangle(0, 0, playerBox.Width, playerBox.Height));
                g.Restore(state);
            }
            else
            {
                g.DrawImage(playerImg, playerBox);
            }

            DrawHearts(g);
            DrawHudText(g);

            if (paused) DrawPause(g);
            if (gameOver) DrawGameOver(g);
        }

        void DrawHearts(Graphics g)
        {
            int startX = 10;
            int startY = 10;
            int heartSize = 16;
            int heartGap = 24;

            for (int i = 0; i < startLives; i++)
            {
                Image heart = (i < lives) ? Art.Get("heart_full.png") : Art.Get("heart_empty.png");
                g.DrawImage(heart, new Rectangle(startX + i * heartGap, startY, heartSize, heartSize));
            }
        }

        void DrawHudText(Graphics g)
        {
            int fontPx = 14;
            int scoreX = 140;
            int scoreY = 8;
            int bonusRightPad = 20;
            int slowY = 8;
            int magnetY = 32;

            using (Font f = UiFont.Pixel(fontPx, FontStyle.Bold))
            using (SolidBrush scoreBrush = new SolidBrush(Color.FromArgb(255, 230, 150)))
            using (SolidBrush bonusBrush = new SolidBrush(AppSettings.UiAccent))
            {
                g.DrawString("Очки: " + score, f, scoreBrush, scoreX, scoreY);

                if (slowTimer > 0)
                {
                    string text = "Время замедлено!";
                    SizeF sz = g.MeasureString(text, f);
                    g.DrawString(text, f, bonusBrush, AppSettings.GameWidth - sz.Width - bonusRightPad, slowY);
                }

                if (magnetTimer > 0)
                {
                    string text = "Магнит!";
                    SizeF sz = g.MeasureString(text, f);
                    g.DrawString(text, f, bonusBrush, AppSettings.GameWidth - sz.Width - bonusRightPad, magnetY);
                }
            }
        }

        // вписывает картинку в прямоугольник с сохранением пропорций
        Rectangle ContainRect(Image img, Rectangle r)
        {
            if (img == null) return r;
            float scale = Math.Min((float)r.Width / img.Width, (float)r.Height / img.Height);
            int ww = (int)(img.Width * scale);
            int hh = (int)(img.Height * scale);
            return new Rectangle(r.X + (r.Width - ww) / 2, r.Y + (r.Height - hh) / 2, ww, hh);
        }

        void FillPanel(Graphics g, Rectangle r, string title, Image bg)
        {
            if (bg != null)
            {
                Rectangle cr = ContainRect(bg, r);
                g.DrawImage(bg, cr);
            }
            else
                using (SolidBrush b = new SolidBrush(AppSettings.UiBack))
                    g.FillRectangle(b, r);

            using (Font f = UiFont.Pixel(26, FontStyle.Bold))
            {
                SizeF sz = g.MeasureString(title, f);
                g.DrawString(title, f, new SolidBrush(AppSettings.UiText),
                    r.X + (r.Width - sz.Width) / 2, r.Y + 15);
            }
        }

        void DrawImageButton(Graphics g, Rectangle r, string png, bool hover)
        {
            Image img = Art.Get(png);
            if (hover)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(60, AppSettings.UiAccent)))
                    g.FillRectangle(b, r);
            }
            g.DrawImage(img, r);
        }

        // панель паузы (Esc)
        void DrawPause(Graphics g)
        {
            int dimAlpha = 150;
            int panelW = 400, panelH = 280;
            int panelX = (AppSettings.GameWidth - panelW) / 2;
            int panelY = (AppSettings.GameHeight - panelH) / 2;
            int bw = 214;
            int bh = 50;
            int btnOffsetY = 110;   // отступ первой кнопки от низа панели
            int btnGapY = 20;

            using (SolidBrush dim = new SolidBrush(Color.FromArgb(dimAlpha, 0, 0, 0)))
                g.FillRectangle(dim, 0, 0, AppSettings.GameWidth, AppSettings.GameHeight);

            Rectangle panel = new Rectangle(panelX, panelY, panelW, panelH);
            FillPanel(g, panel, "", pauseBg);

            // кнопки считаю от вписанной картинки панели, а не от прямоугольника
            Rectangle bgRect = ContainRect(pauseBg, panel);
            int btnX = panelX + (panelW - bw) / 2;
            btnResume    = new Rectangle(btnX, bgRect.Bottom - bh - btnOffsetY, bw, bh);
            btnPauseMenu = new Rectangle(btnX, bgRect.Bottom - bh - btnOffsetY + bh + btnGapY, bw, bh);

            DrawImageButton(g, btnResume, "btn_play.png", hoveredButton == 0);
            DrawImageButton(g, btnPauseMenu, "btn_exit.png", hoveredButton == 1);
        }

        // панель проигрыша
        void DrawGameOver(Graphics g)
        {
            int dimAlpha = 180;
            int panelW = 720, panelH = 360;
            int panelX = (AppSettings.GameWidth - panelW) / 2;
            int panelY = (AppSettings.GameHeight - panelH) / 2;

            int bw = 180;
            int bh = 42;
            int gap = 16;
            int btnOffsetY = 60;
            int txtOffsetY = 50;
            int txtFontPx = 18;

            using (SolidBrush dim = new SolidBrush(Color.FromArgb(dimAlpha, 0, 0, 0)))
                g.FillRectangle(dim, 0, 0, AppSettings.GameWidth, AppSettings.GameHeight);

            Rectangle panel = new Rectangle(panelX, panelY, panelW, panelH);
            FillPanel(g, panel, "", gameOverBg);

            Rectangle bg = ContainRect(gameOverBg, panel);

            int totalW = bw * 2 + gap;

            using (Font f = UiFont.Pixel(txtFontPx, FontStyle.Bold))
            {
                string info = "Имя: " + playerName + "    Очки: " + score;
                SizeF sz = g.MeasureString(info, f);
                g.DrawString(info, f, new SolidBrush(AppSettings.UiText),
                    bg.X + (bg.Width - sz.Width) / 2, bg.Bottom - txtOffsetY);
            }

            int bx = bg.X + (bg.Width - totalW) / 2;
            int by = bg.Bottom - bh - btnOffsetY;
            btnRetry    = new Rectangle(bx, by, bw, bh);
            btnOverMenu = new Rectangle(bx + bw + gap, by, bw, bh);

            DrawImageButton(g, btnRetry, "btn_play.png", hoveredButton == 2);
            DrawImageButton(g, btnOverMenu, "btn_exit.png", hoveredButton == 3);
        }

        Image GetPlayerImage()
        {
            if (hurtAnim > 0) return Art.Get("player_hurt.png");
            if (catchAnim > 0) return Art.Get("player_catch.png");

            if (moveLeft != moveRight)   // идёт: A и D вместе — стоит
                return GetWalkFrame();
            return GetIdleFrame();
        }

        // кадры ходьбы 1-2-3; третьего кадра может не быть в старых наборах
        // картинок — тогда цикл из двух кадров
        Image GetWalkFrame()
        {
            if (walkFrame == 1) return Art.Get("player_walk2.png");
            if (walkFrame == 2)
            {
                Image third = Art.TryGet("player_walk3.png");
                if (third != null) return third;
            }
            return Art.Get("player_walk1.png");
        }

        // покой: stand и stand2; второй кадр тоже опционален
        Image GetIdleFrame()
        {
            if (idleFrame == 1) return Art.Get("player_stand2.png");
            if (idleFrame == 2)
            {
                Image alt = Art.TryGet("player_stand3.png");
                if (alt != null) return alt;
            }
            return Art.Get("player_stand.png");
        }

        Image ItemImage(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.Apple: return Art.Get("item_apple.png");
                case ItemKind.Coin: return Art.Get("item_coin.png");
                case ItemKind.Crystal: return Art.Get("item_crystal.png");
                case ItemKind.Trash: return Art.Get("item_trash.png");
                case ItemKind.Bomb: return Art.Get("item_bomb.png");
                case ItemKind.Magnet: return Art.Get("item_magnet.png");
                default: return Art.Get("item_clock.png");
            }
        }

        // ------------------------------------------------ ввод

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                if (gameOver) return;
                paused = !paused;
                if (paused) gameTimer.Stop(); else gameTimer.Start();
                Invalidate();
                return;
            }
            if (paused || gameOver) return;

            if (e.KeyCode == Keys.A || e.KeyCode == Keys.Left) moveLeft = true;
            if (e.KeyCode == Keys.D || e.KeyCode == Keys.Right) moveRight = true;
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode == Keys.A || e.KeyCode == Keys.Left) moveLeft = false;
            if (e.KeyCode == Keys.D || e.KeyCode == Keys.Right) moveRight = false;
        }

        // мышь переводится в координаты поля, окно может быть любого размера
        Point ToGame(Point p)
        {
            ComputeScale(out float k, out float offX, out float offY);
            return new Point((int)((p.X - offX) / k), (int)((p.Y - offY) / k));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!paused && !gameOver) return;

            Point p = ToGame(e.Location);
            int newHover = -1;

            if (paused)
            {
                if (btnResume.Contains(p)) newHover = 0;
                else if (btnPauseMenu.Contains(p)) newHover = 1;
            }
            else if (gameOver)
            {
                if (btnRetry.Contains(p)) newHover = 2;
                else if (btnOverMenu.Contains(p)) newHover = 3;
            }

            if (newHover != hoveredButton)
            {
                hoveredButton = newHover;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (!paused && !gameOver) return;

            Point p = ToGame(e.Location);

            if (paused)
            {
                if (btnResume.Contains(p))
                {
                    paused = false;
                    gameTimer.Start();
                    Invalidate();
                }
                else if (btnPauseMenu.Contains(p))
                {
                    ReturnToMenu();
                }
            }
            else if (gameOver)
            {
                if (btnRetry.Contains(p))
                {
                    StartGame();
                    Invalidate();
                }
                else if (btnOverMenu.Contains(p))
                {
                    ReturnToMenu();
                }
            }
        }

        void ReturnToMenu()
        {
            gameTimer.Stop();
            AudioManager.PlayBgm("mainmenu.wav");

            FormMenu menu = null;
            foreach (Form f in Application.OpenForms)
                if (f is FormMenu) { menu = (FormMenu)f; break; }

            // меню показывается поверх игры, затем окно игры закрывается — без вспышек
            if (menu != null)
            {
                menu.Show();
                menu.Activate();
            }
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (gameTimer != null) gameTimer.Stop();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            foreach (Form f in Application.OpenForms)
            {
                if (f is FormMenu menu)
                {
                    if (!menu.Visible) { menu.Show(); menu.Activate(); }
                    return;
                }
            }
            Application.Exit();
        }
    }
}
