using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace PixelPunchPetApp
{
    public class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            PetWindow win = new PetWindow();
            app.Run(win);
        }
    }

    public class PetWindow : Window
    {
        private static readonly FontFamily EditorialSerif = new FontFamily("Georgia, STZhongsong, SimSun, Microsoft YaHei UI");
        private static readonly FontFamily TermMono = new FontFamily("Consolas");

        // Base logical canvas size (scaled via ScaleTransform for 75% / 100% / 130%)
        private const double BaseW = 460.0;
        private const double BaseH = 340.0;

        // Win32 Global Keyboard Hook & Window Styles (Keyboard-Only Mode)
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
        private HookProc _kbProc;
        private IntPtr _kbHookId = IntPtr.Zero;

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        // Left-side Virtual Key codes
        private static readonly HashSet<int> LeftKeys = new HashSet<int>
        {
            0x51, 0x57, 0x45, 0x52, 0x54, // Q W E R T
            0x41, 0x53, 0x44, 0x46, 0x47, // A S D F G
            0x5A, 0x58, 0x43, 0x56, 0x42, // Z X C V B
            0x31, 0x32, 0x33, 0x34, 0x35, // 1 2 3 4 5
            0x09, 0x14, 0xA0, 0xA2, 0x1B, 0xC0 // Tab Caps LShift LCtrl Esc `
        };

        // Visuals & Assets
        private string _assetsDir;
        private Dictionary<string, BitmapImage> _imgs = new Dictionary<string, BitmapImage>();
        private Canvas _rootCanvas;
        private Canvas _stageCanvas;
        private ScaleTransform _uiScale;
        private TranslateTransform _shakeTx;

        // Super Backdrop & Flash
        private Border _superAura;
        private Rectangle _flashRect;
        private Border _cmdPill;
        private Grid _cutInStrip;
        private TranslateTransform _cutInTx;

        // Rig Elements
        private Canvas _rigRoot;
        private TranslateTransform _rigTx;
        private RotateTransform _rigRot;
        private ScaleTransform _rigScale;
        private Image _headImg;
        private TranslateTransform _headTx;
        private RotateTransform _headRot;
        private ScaleTransform _headScale;
        private Image _suitImg;
        private TranslateTransform _suitTx;
        private ScaleTransform _suitScale;
        private Image _idleFullImg;
        private Border _charredTint;

        // Gloves
        private Image _gloveL;
        private TranslateTransform _glTx;
        private RotateTransform _glRot;
        private ScaleTransform _glScale;
        private Image _gloveR;
        private TranslateTransform _grTx;
        private RotateTransform _grRot;
        private ScaleTransform _grScale;

        // Impact Sparks
        private Image _starSparkL;
        private ScaleTransform _ssLScale;
        private RotateTransform _ssLRot;
        private Image _starSparkR;
        private ScaleTransform _ssRScale;
        private RotateTransform _ssRRot;
        private Image _fireSpark;
        private ScaleTransform _fsScale;
        private Image _megaStar;
        private ScaleTransform _msScale;
        private RotateTransform _msRot;

        // Swarm Entrance Beams & 9 Bots
        private Rectangle[] _beams = new Rectangle[5];
        private Image[] _swarmBots = new Image[9];
        private TranslateTransform[] _sbTx = new TranslateTransform[9];
        private RotateTransform[] _sbRot = new RotateTransform[9];
        private ScaleTransform[] _sbScale = new ScaleTransform[9];
        private double[] _sbHomeX = { 24, 72, 46, 376, 326, 354, 198, 12, 386 };
        private double[] _sbHomeY = { 174, 134, 46, 174, 134, 46, 20, 108, 108 };

        // Finisher 1: Self-Destruct Bomb Bot + Mushroom Cloud + Smoke
        private Image _bombBot;
        private TranslateTransform _bombTx;
        private ScaleTransform _bombScale;
        private Border _bombWarn;
        private Canvas _mushroomCloud;
        private ScaleTransform _mushScale;
        private TextBlock _smokeTxt;

        // Finisher 2: Flying Kick Bot + Trail + Sky Twinkle
        private Image _kickerBot;
        private TranslateTransform _kickTx;
        private RotateTransform _kickRot;
        private ScaleTransform _kickScale;
        private Rectangle _kickTrail;
        private Image _skyTwinkle;
        private ScaleTransform _twinkleScale;
        private RotateTransform _twinkleRot;
        private TextBlock _skyDing;

        // Victory Dance Bots + Orbiting K.O. Clawd Stars + K.O. Banner + Combo
        private Image[] _victoryBots = new Image[5];
        private TranslateTransform[] _vbTx = new TranslateTransform[5];
        private Image[] _orbitStars = new Image[3];
        private RotateTransform[] _orbitRot = new RotateTransform[3];
        private TextBlock _koText;
        private ScaleTransform _koScale;
        private Rectangle _koSlash;
        private StackPanel _comboPanel;
        private TextBlock _comboNumTxt;
        private TextBlock _comboSubTxt;

        // Bottom SF6/KOF Dynamic Clawd HUD
        private Rectangle _hpFillRect;
        private Rectangle _hpTrailRect;
        private Rectangle _hpSheenRect;
        private TranslateTransform _sheenTx;
        private Rectangle _powerFillRect;
        private TextBlock _hudStatusTxt;
        private double _hpBarMaxW = 336.0;
        private double _powBarMaxW = 248.0;

        // Gameplay State Machine
        private enum PetState { Idle, Combat, SwarmSuper }
        private PetState _state = PetState.Idle;
        private int _superFinisherMode = 0; // 0 = Self-Destruct Bomb, 1 = Flying Kick Sky
        private double _superTimer = 0.0;
        private double _timeSinceInput = 10.0;
        private double _idleCycleTimer = 0.0;
        private double _smugTimer = 0.0;
        private double _sheenTimer = 0.0;

        private int _comboCount = 0;
        private double _hp = 100.0;
        private double _hpTrail = 100.0;
        private double _power = 0.0; // 0..100 (auto triggers Swarm at 100 = 20 hits!)
        private bool _altPunchLeft = true;
        private bool _isLocked = false;
        private double _currentScale = 0.90;

        // Real-time Punch & Spring Physics
        private double _hitstopTimer = 0.0;
        private double _punchTimerL = 0.0;
        private double _punchTimerR = 0.0;
        private double _sparkTimerL = 0.0;
        private double _sparkTimerR = 0.0;
        private double _impactFaceTimer = 0.0;
        private int _impactDir = 0; // +1 hit from left (whip right), -1 hit from right (whip left)
        private double _headX = 0.0, _headVX = 0.0;
        private double _headAngle = 0.0, _headVAngle = 0.0;
        private double _suitJolt = 0.0;
        private double _shakeMag = 0.0;

        private Stopwatch _clock = new Stopwatch();
        private double _lastTime = 0.0;
        private Random _rng = new Random();
        private MenuItem _lockMenuItem;
        private MenuItem _sizeSmallItem, _sizeMedItem, _sizeLargeItem;

        public PetWindow()
        {
            _assetsDir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets");
            Title = "PixelPunchPet";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = true;
            ShowActivated = false;

            LoadAssets();
            if (_imgs.ContainsKey("app-icon.png")) Icon = _imgs["app-icon.png"];
            BuildVisualTree();
            ApplyScale(0.90);
            PositionBottomRight();
            BuildContextMenu();

            Loaded += OnWindowLoaded;
            Closing += OnWindowClosing;
            MouseLeftButtonDown += OnMouseDragStart;
        }

        private void LoadAssets()
        {
            string[] files = {
                "rig-suit.png", "expr-fawning.png", "expr-happy.png", "expr-laughing.png", "expr-confused.png",
                "head-happy.png", "head-fawning.png", "head-furious.png", "head-surprised.png",
                "head-hysterical.png", "head-blackeye.png", "head-confused.png",
                "head-impact-r.png", "head-impact-l.png", "head-impact-up.png",
                "sf-glove-orange.png", "sf-hitspark.png", "clawd-star.png",
                "clawd-fighter.png", "clawd-happy.png", "clawd-kicker.png", "app-icon.png"
            };
            System.Reflection.Assembly asm = System.Reflection.Assembly.GetExecutingAssembly();
            foreach (string f in files)
            {
                Stream resStream = asm.GetManifestResourceStream(f);
                if (resStream != null)
                {
                    using (resStream)
                    {
                        BitmapImage bi = new BitmapImage();
                        bi.BeginInit();
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.StreamSource = resStream;
                        bi.EndInit();
                        bi.Freeze();
                        _imgs[f] = bi;
                    }
                    continue;
                }
                string path = System.IO.Path.Combine(_assetsDir, f);
                if (File.Exists(path))
                {
                    BitmapImage bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.UriSource = new Uri(path, UriKind.Absolute);
                    bi.EndInit();
                    bi.Freeze();
                    _imgs[f] = bi;
                }
            }
        }

        private Image MakeSprite(string key, double w, double h, bool pixelArt)
        {
            Image img = new Image();
            if (_imgs.ContainsKey(key)) img.Source = _imgs[key];
            img.Width = w;
            img.Height = h;
            img.Stretch = Stretch.Uniform;
            img.IsHitTestVisible = false;
            RenderOptions.SetBitmapScalingMode(img, pixelArt ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
            return img;
        }

        private void BuildVisualTree()
        {
            _rootCanvas = new Canvas();
            _rootCanvas.Width = BaseW;
            _rootCanvas.Height = BaseH;
            _uiScale = new ScaleTransform(1.0, 1.0);
            _rootCanvas.LayoutTransform = _uiScale;

            _stageCanvas = new Canvas();
            _stageCanvas.Width = BaseW;
            _stageCanvas.Height = BaseH;
            _stageCanvas.ClipToBounds = false;
            _shakeTx = new TranslateTransform(0, 0);
            _stageCanvas.RenderTransform = _shakeTx;
            _rootCanvas.Children.Add(_stageCanvas);

            // Subtle invisible hit-test target over Target + HUD so dragging & right-click feel effortless
            Border hitArea = new Border();
            hitArea.Width = 360;
            hitArea.Height = 285;
            hitArea.Background = new SolidColorBrush(Color.FromArgb(2, 0, 0, 0));
            hitArea.CornerRadius = new CornerRadius(24);
            Canvas.SetLeft(hitArea, 50);
            Canvas.SetTop(hitArea, 48);
            _stageCanvas.Children.Add(hitArea);

            // Super Art Dramatic Dark Vignette Backdrop (hidden during normal play!)
            _superAura = new Border();
            _superAura.Width = BaseW - 12;
            _superAura.Height = BaseH - 12;
            _superAura.CornerRadius = new CornerRadius(20);
            _superAura.BorderBrush = new SolidColorBrush(Color.FromArgb(200, 217, 119, 87));
            _superAura.BorderThickness = new Thickness(2);
            RadialGradientBrush auraBg = new RadialGradientBrush();
            auraBg.GradientStops.Add(new GradientStop(Color.FromArgb(215, 45, 24, 16), 0.0));
            auraBg.GradientStops.Add(new GradientStop(Color.FromArgb(238, 12, 10, 9), 0.85));
            _superAura.Background = auraBg;
            _superAura.Opacity = 0;
            _superAura.IsHitTestVisible = false;
            Canvas.SetLeft(_superAura, 6);
            Canvas.SetTop(_superAura, 6);
            _stageCanvas.Children.Add(_superAura);

            // 5 Vertical Orange Teleport Drop-Beams for Swarm Entrance
            double[] beamXs = { 48, 96, 218, 340, 388 };
            for (int i = 0; i < 5; i++)
            {
                Rectangle bm = new Rectangle();
                bm.Width = 26;
                bm.Height = 240;
                LinearGradientBrush bb = new LinearGradientBrush();
                bb.StartPoint = new Point(0, 0.5);
                bb.EndPoint = new Point(1, 0.5);
                bb.GradientStops.Add(new GradientStop(Color.FromArgb(0, 217, 119, 87), 0.0));
                bb.GradientStops.Add(new GradientStop(Color.FromArgb(230, 217, 119, 87), 0.25));
                bb.GradientStops.Add(new GradientStop(Color.FromArgb(255, 255, 251, 235), 0.5));
                bb.GradientStops.Add(new GradientStop(Color.FromArgb(230, 217, 119, 87), 0.75));
                bb.GradientStops.Add(new GradientStop(Color.FromArgb(0, 217, 119, 87), 1.0));
                bm.Fill = bb;
                bm.Opacity = 0;
                bm.IsHitTestVisible = false;
                Canvas.SetLeft(bm, beamXs[i]);
                Canvas.SetTop(bm, 18);
                _beams[i] = bm;
                _stageCanvas.Children.Add(bm);
            }

            // =================================================================
            // 2-LAYER LIVE2D CHARACTER RIG (Fixed Navy Suit + Independent Head)
            // =================================================================
            _rigRoot = new Canvas();
            _rigRoot.Width = 176;
            _rigRoot.Height = 207;
            _rigRoot.IsHitTestVisible = false;
            _rigRoot.RenderTransformOrigin = new Point(0.5, 0.55);
            TransformGroup rigTg = new TransformGroup();
            _rigScale = new ScaleTransform(1, 1);
            _rigRot = new RotateTransform(0);
            _rigTx = new TranslateTransform(0, 0);
            rigTg.Children.Add(_rigScale);
            rigTg.Children.Add(_rigRot);
            rigTg.Children.Add(_rigTx);
            _rigRoot.RenderTransform = rigTg;
            Canvas.SetLeft(_rigRoot, (BaseW - 176) / 2.0);
            Canvas.SetTop(_rigRoot, 56);
            _stageCanvas.Children.Add(_rigRoot);

            // Head layer (pivots at exact neck joint inside V-neck collar!)
            _headImg = MakeSprite("head-furious.png", 176, 207, true);
            _headImg.RenderTransformOrigin = new Point(0.5, 0.79);
            TransformGroup headTg = new TransformGroup();
            _headScale = new ScaleTransform(1, 1);
            _headRot = new RotateTransform(0);
            _headTx = new TranslateTransform(0, 0);
            headTg.Children.Add(_headScale);
            headTg.Children.Add(_headRot);
            headTg.Children.Add(_headTx);
            _headImg.RenderTransform = headTg;
            _rigRoot.Children.Add(_headImg);

            // Fixed Navy Suit Collar Foreground Layer
            _suitImg = MakeSprite("rig-suit.png", 176, 207, true);
            _suitImg.RenderTransformOrigin = new Point(0.5, 1.0);
            TransformGroup suitTg = new TransformGroup();
            _suitScale = new ScaleTransform(1, 1);
            _suitTx = new TranslateTransform(0, 0);
            suitTg.Children.Add(_suitScale);
            suitTg.Children.Add(_suitTx);
            _suitImg.RenderTransform = suitTg;
            _rigRoot.Children.Add(_suitImg);

            // Full Idle Expression Layer (shows Fawning rubbing hands / Happy / Laughing)
            _idleFullImg = MakeSprite("expr-fawning.png", 176, 207, true);
            _rigRoot.Children.Add(_idleFullImg);

            // Subtle charred soot tint after Self-Destruct Bomb K.O.
            _charredTint = new Border();
            _charredTint.Width = 112;
            _charredTint.Height = 148;
            _charredTint.CornerRadius = new CornerRadius(52);
            RadialGradientBrush sootBrush = new RadialGradientBrush();
            sootBrush.GradientStops.Add(new GradientStop(Color.FromArgb(145, 22, 16, 12), 0.0));
            sootBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 22, 16, 12), 1.0));
            _charredTint.Background = sootBrush;
            _charredTint.Opacity = 0;
            _charredTint.IsHitTestVisible = false;
            Canvas.SetLeft(_charredTint, 32);
            Canvas.SetTop(_charredTint, 16);
            _rigRoot.Children.Add(_charredTint);

            // =================================================================
            // Clawd ORANGE 16-BIT BOXING GLOVES (Left & Right)
            // =================================================================
            _gloveL = MakeSprite("sf-glove-orange.png", 124, 88, true);
            _gloveL.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup glTg = new TransformGroup();
            _glScale = new ScaleTransform(0.75, 0.75);
            _glRot = new RotateTransform(6);
            _glTx = new TranslateTransform(0, 0);
            glTg.Children.Add(_glScale);
            glTg.Children.Add(_glRot);
            glTg.Children.Add(_glTx);
            _gloveL.RenderTransform = glTg;
            _gloveL.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 4, Opacity = 0.65 };
            Canvas.SetLeft(_gloveL, 28);
            Canvas.SetTop(_gloveL, 132);
            _stageCanvas.Children.Add(_gloveL);

            _gloveR = MakeSprite("sf-glove-orange.png", 124, 88, true);
            _gloveR.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup grTg = new TransformGroup();
            _grScale = new ScaleTransform(-0.75, 0.75); // Mirrored symmetrically around center!
            _grRot = new RotateTransform(-6);
            _grTx = new TranslateTransform(0, 0);
            grTg.Children.Add(_grScale);
            grTg.Children.Add(_grRot);
            grTg.Children.Add(_grTx);
            _gloveR.RenderTransform = grTg;
            _gloveR.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 4, Opacity = 0.65 };
            Canvas.SetLeft(_gloveR, BaseW - 152);
            Canvas.SetTop(_gloveR, 132);
            _stageCanvas.Children.Add(_gloveR);

            // =================================================================
            // 9 FIGHTING Clawd ROBOTS (SWARM)
            // =================================================================
            for (int i = 0; i < 9; i++)
            {
                double sz = (i == 0 || i == 3 || i == 6) ? 68 : 56;
                Image bot = MakeSprite("clawd-fighter.png", sz, sz * 0.85, true);
                bot.RenderTransformOrigin = new Point(0.5, 0.8);
                TransformGroup btg = new TransformGroup();
                double flipX = (i == 3 || i == 4 || i == 5 || i == 8) ? -1.0 : 1.0;
                _sbScale[i] = new ScaleTransform(flipX, 1.0);
                _sbRot[i] = new RotateTransform(0);
                _sbTx[i] = new TranslateTransform(0, 0);
                btg.Children.Add(_sbScale[i]);
                btg.Children.Add(_sbRot[i]);
                btg.Children.Add(_sbTx[i]);
                bot.RenderTransform = btg;
                bot.Opacity = 0;
                Canvas.SetLeft(bot, _sbHomeX[i]);
                Canvas.SetTop(bot, _sbHomeY[i]);
                _swarmBots[i] = bot;
                _stageCanvas.Children.Add(bot);
            }

            // =================================================================
            // IMPACT SPARKS (Clawd Starburst + Fire Spark + Mega Star)
            // =================================================================
            _fireSpark = MakeSprite("sf-hitspark.png", 170, 170, true);
            _fireSpark.RenderTransformOrigin = new Point(0.5, 0.5);
            _fsScale = new ScaleTransform(1, 1);
            _fireSpark.RenderTransform = _fsScale;
            _fireSpark.Opacity = 0;
            Canvas.SetLeft(_fireSpark, (BaseW - 170) / 2.0);
            Canvas.SetTop(_fireSpark, 56);
            _stageCanvas.Children.Add(_fireSpark);

            _starSparkL = MakeSprite("clawd-star.png", 112, 112, false);
            _starSparkL.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup sslTg = new TransformGroup();
            _ssLScale = new ScaleTransform(0.3, 0.3);
            _ssLRot = new RotateTransform(0);
            sslTg.Children.Add(_ssLScale);
            sslTg.Children.Add(_ssLRot);
            _starSparkL.RenderTransform = sslTg;
            _starSparkL.Opacity = 0;
            Canvas.SetLeft(_starSparkL, 128);
            Canvas.SetTop(_starSparkL, 84);
            _stageCanvas.Children.Add(_starSparkL);

            _starSparkR = MakeSprite("clawd-star.png", 112, 112, false);
            _starSparkR.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup ssrTg = new TransformGroup();
            _ssRScale = new ScaleTransform(0.3, 0.3);
            _ssRRot = new RotateTransform(0);
            ssrTg.Children.Add(_ssRScale);
            ssrTg.Children.Add(_ssRRot);
            _starSparkR.RenderTransform = ssrTg;
            _starSparkR.Opacity = 0;
            Canvas.SetLeft(_starSparkR, 220);
            Canvas.SetTop(_starSparkR, 84);
            _stageCanvas.Children.Add(_starSparkR);

            _megaStar = MakeSprite("clawd-star.png", 210, 210, false);
            _megaStar.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup msTg = new TransformGroup();
            _msScale = new ScaleTransform(0.2, 0.2);
            _msRot = new RotateTransform(0);
            msTg.Children.Add(_msScale);
            msTg.Children.Add(_msRot);
            _megaStar.RenderTransform = msTg;
            _megaStar.Opacity = 0;
            Canvas.SetLeft(_megaStar, (BaseW - 210) / 2.0);
            Canvas.SetTop(_megaStar, 40);
            _stageCanvas.Children.Add(_megaStar);

            // =================================================================
            // FINISHER 1: SELF-DESTRUCT BOMB BOT + Clawd MUSHROOM CLOUD + SMOKE
            // =================================================================
            _bombBot = MakeSprite("clawd-fighter.png", 86, 74, true);
            _bombBot.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup bbtg = new TransformGroup();
            _bombScale = new ScaleTransform(1, 1);
            _bombTx = new TranslateTransform(0, 0);
            bbtg.Children.Add(_bombScale);
            bbtg.Children.Add(_bombTx);
            _bombBot.RenderTransform = bbtg;
            _bombBot.Opacity = 0;
            Canvas.SetLeft(_bombBot, (BaseW - 86) / 2.0);
            Canvas.SetTop(_bombBot, 118);
            _stageCanvas.Children.Add(_bombBot);

            _bombWarn = new Border();
            _bombWarn.Background = new SolidColorBrush(Color.FromRgb(220, 38, 38));
            _bombWarn.BorderBrush = new SolidColorBrush(Color.FromRgb(255, 251, 235));
            _bombWarn.BorderThickness = new Thickness(2);
            _bombWarn.CornerRadius = new CornerRadius(6);
            _bombWarn.Padding = new Thickness(8, 2, 8, 2);
            _bombWarn.Child = new TextBlock
            {
                Text = "SELF-DESTRUCT!!",
                FontFamily = EditorialSerif,
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138))
            };
            _bombWarn.Opacity = 0;
            _bombWarn.IsHitTestVisible = false;
            Canvas.SetLeft(_bombWarn, (BaseW - 134) / 2.0);
            Canvas.SetTop(_bombWarn, 62);
            _stageCanvas.Children.Add(_bombWarn);

            BuildMushroomCloud();

            _smokeTxt = new TextBlock();
            _smokeTxt.Text = "~  ~  ~";
            _smokeTxt.FontFamily = new FontFamily("Consolas");
            _smokeTxt.FontWeight = FontWeights.Black;
            _smokeTxt.FontSize = 22;
            _smokeTxt.Foreground = new SolidColorBrush(Color.FromArgb(215, 214, 211, 209));
            _smokeTxt.Opacity = 0;
            _smokeTxt.IsHitTestVisible = false;
            Canvas.SetLeft(_smokeTxt, (BaseW - 92) / 2.0);
            Canvas.SetTop(_smokeTxt, 38);
            _stageCanvas.Children.Add(_smokeTxt);

            // =================================================================
            // FINISHER 2: FLAMING FLYING KICK BOT + TRAIL + SKY TWINKLE
            // =================================================================
            _kickTrail = new Rectangle();
            _kickTrail.Width = 220;
            _kickTrail.Height = 44;
            _kickTrail.RadiusX = 22;
            _kickTrail.RadiusY = 22;
            LinearGradientBrush ktBrush = new LinearGradientBrush();
            ktBrush.StartPoint = new Point(0, 0.5);
            ktBrush.EndPoint = new Point(1, 0.5);
            ktBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 217, 119, 87), 0));
            ktBrush.GradientStops.Add(new GradientStop(Color.FromArgb(215, 217, 119, 87), 0.5));
            ktBrush.GradientStops.Add(new GradientStop(Color.FromArgb(255, 254, 240, 138), 1.0));
            _kickTrail.Fill = ktBrush;
            _kickTrail.RenderTransform = new RotateTransform(-8);
            _kickTrail.Opacity = 0;
            _kickTrail.IsHitTestVisible = false;
            Canvas.SetLeft(_kickTrail, 20);
            Canvas.SetTop(_kickTrail, 128);
            _stageCanvas.Children.Add(_kickTrail);

            _kickerBot = MakeSprite("clawd-kicker.png", 118, 86, true);
            _kickerBot.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup kbtg = new TransformGroup();
            _kickScale = new ScaleTransform(1, 1);
            _kickRot = new RotateTransform(0);
            _kickTx = new TranslateTransform(0, 0);
            kbtg.Children.Add(_kickScale);
            kbtg.Children.Add(_kickRot);
            kbtg.Children.Add(_kickTx);
            _kickerBot.RenderTransform = kbtg;
            _kickerBot.Opacity = 0;
            Canvas.SetLeft(_kickerBot, 16);
            Canvas.SetTop(_kickerBot, 110);
            _stageCanvas.Children.Add(_kickerBot);

            _skyTwinkle = MakeSprite("clawd-star.png", 76, 76, false);
            _skyTwinkle.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup twTg = new TransformGroup();
            _twinkleScale = new ScaleTransform(0.1, 0.1);
            _twinkleRot = new RotateTransform(0);
            twTg.Children.Add(_twinkleScale);
            twTg.Children.Add(_twinkleRot);
            _skyTwinkle.RenderTransform = twTg;
            _skyTwinkle.Opacity = 0;
            Canvas.SetLeft(_skyTwinkle, BaseW - 96);
            Canvas.SetTop(_skyTwinkle, 16);
            _stageCanvas.Children.Add(_skyTwinkle);

            _skyDing = new TextBlock();
            _skyDing.Text = "* DING! *";
            _skyDing.FontFamily = EditorialSerif;
            _skyDing.FontWeight = FontWeights.Bold;
            _skyDing.FontSize = 13;
            _skyDing.Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138));
            _skyDing.Effect = new DropShadowEffect { Color = Color.FromRgb(124, 45, 18), BlurRadius = 4, ShadowDepth = 2 };
            _skyDing.Opacity = 0;
            _skyDing.IsHitTestVisible = false;
            Canvas.SetLeft(_skyDing, BaseW - 92);
            Canvas.SetTop(_skyDing, 86);
            _stageCanvas.Children.Add(_skyDing);

            // =================================================================
            // ORBITING K.O. Clawd STARS + 5 VICTORY DANCE BOTS
            // =================================================================
            double[] ox = { 174, 218, 262 };
            for (int i = 0; i < 3; i++)
            {
                Image st = MakeSprite("clawd-star.png", 24, 24, false);
                st.RenderTransformOrigin = new Point(0.5, 0.5);
                _orbitRot[i] = new RotateTransform(0);
                st.RenderTransform = _orbitRot[i];
                st.Opacity = 0;
                Canvas.SetLeft(st, ox[i]);
                Canvas.SetTop(_orbitStars[i] = st, 42);
                _stageCanvas.Children.Add(st);
            }

            double[] vx = { 96, 152, 204, 264, 316 };
            for (int i = 0; i < 5; i++)
            {
                double vsz = (i == 2) ? 58 : 48;
                Image vb = MakeSprite("clawd-happy.png", vsz, vsz * 0.85, true);
                _vbTx[i] = new TranslateTransform(0, 0);
                vb.RenderTransform = _vbTx[i];
                vb.Opacity = 0;
                Canvas.SetLeft(vb, vx[i]);
                Canvas.SetTop(vb, 214 + (i == 2 ? -6 : 0));
                _victoryBots[i] = vb;
                _stageCanvas.Children.Add(vb);
            }

            // =================================================================
            // SWARM COMMAND PILL + KOF DIAGONAL CUT-IN + COMBO + K.O. BANNER
            // =================================================================
            _cmdPill = new Border();
            _cmdPill.Background = new SolidColorBrush(Color.FromArgb(240, 20, 15, 13));
            _cmdPill.BorderBrush = new SolidColorBrush(Color.FromRgb(217, 119, 87));
            _cmdPill.BorderThickness = new Thickness(2);
            _cmdPill.CornerRadius = new CornerRadius(7);
            _cmdPill.Padding = new Thickness(10, 3, 10, 3);
            _cmdPill.Child = new TextBlock
            {
                Text = "> /swarm --agents=9 --target=boss",
                FontFamily = new FontFamily("Consolas"),
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138))
            };
            _cmdPill.Opacity = 0;
            _cmdPill.IsHitTestVisible = false;
            Canvas.SetLeft(_cmdPill, (BaseW - 256) / 2.0);
            Canvas.SetTop(_cmdPill, 16);
            _stageCanvas.Children.Add(_cmdPill);

            BuildCutInStrip();

            _comboPanel = new StackPanel();
            _comboPanel.IsHitTestVisible = false;
            _comboPanel.Opacity = 0;
            _comboNumTxt = new TextBlock
            {
                Text = "5 HITS!",
                FontFamily = EditorialSerif,
                FontWeight = FontWeights.Bold,
                FontSize = 30,
                FontStyle = FontStyles.Italic,
                Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138)),
                Effect = new DropShadowEffect { Color = Color.FromRgb(124, 45, 18), BlurRadius = 2, ShadowDepth = 3 }
            };
            _comboSubTxt = new TextBlock
            {
                Text = "CLAWD COUNTER",
                FontFamily = EditorialSerif,
                FontWeight = FontWeights.Bold,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(Color.FromRgb(253, 186, 116)),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 2, ShadowDepth = 1 }
            };
            _comboPanel.Children.Add(_comboNumTxt);
            _comboPanel.Children.Add(_comboSubTxt);
            Canvas.SetLeft(_comboPanel, 18);
            Canvas.SetTop(_comboPanel, 24);
            _stageCanvas.Children.Add(_comboPanel);

            _koSlash = new Rectangle();
            _koSlash.Width = BaseW + 40;
            _koSlash.Height = 7;
            LinearGradientBrush slashB = new LinearGradientBrush();
            slashB.GradientStops.Add(new GradientStop(Color.FromArgb(0, 253, 224, 71), 0));
            slashB.GradientStops.Add(new GradientStop(Color.FromArgb(255, 255, 255, 255), 0.5));
            slashB.GradientStops.Add(new GradientStop(Color.FromArgb(0, 217, 119, 87), 1));
            _koSlash.Fill = slashB;
            _koSlash.RenderTransform = new RotateTransform(-6);
            _koSlash.Opacity = 0;
            _koSlash.IsHitTestVisible = false;
            Canvas.SetLeft(_koSlash, -20);
            Canvas.SetTop(_koSlash, 136);
            _stageCanvas.Children.Add(_koSlash);

            _koText = new TextBlock();
            _koText.Text = "K.O.!!";
            _koText.FontFamily = EditorialSerif;
            _koText.FontWeight = FontWeights.Bold;
            _koText.FontSize = 66;
            _koText.FontStyle = FontStyles.Italic;
            LinearGradientBrush koB = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            koB.GradientStops.Add(new GradientStop(Colors.White, 0.0));
            koB.GradientStops.Add(new GradientStop(Color.FromRgb(254, 240, 138), 0.38));
            koB.GradientStops.Add(new GradientStop(Color.FromRgb(217, 119, 87), 0.72));
            koB.GradientStops.Add(new GradientStop(Color.FromRgb(185, 28, 28), 1.0));
            _koText.Foreground = koB;
            _koText.Effect = new DropShadowEffect { Color = Color.FromRgb(28, 25, 23), BlurRadius = 10, ShadowDepth = 5 };
            _koText.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup koTg = new TransformGroup();
            _koScale = new ScaleTransform(1, 1);
            koTg.Children.Add(_koScale);
            koTg.Children.Add(new RotateTransform(-6));
            _koText.RenderTransform = koTg;
            _koText.Opacity = 0;
            _koText.IsHitTestVisible = false;
            Canvas.SetLeft(_koText, (BaseW - 180) / 2.0);
            Canvas.SetTop(_koText, 84);
            _stageCanvas.Children.Add(_koText);

            // Dramatic Impact Flash Overlay
            _flashRect = new Rectangle();
            _flashRect.Width = BaseW;
            _flashRect.Height = BaseH;
            _flashRect.Fill = Brushes.White;
            _flashRect.Opacity = 0;
            _flashRect.IsHitTestVisible = false;
            _stageCanvas.Children.Add(_flashRect);

            // =================================================================
            // BOTTOM SF6 / KOF XV Clawd DYNAMIC HP + SWARM GAUGE
            // =================================================================
            BuildBottomHud();

            Content = _rootCanvas;
        }

        private void BuildMushroomCloud()
        {
            _mushroomCloud = new Canvas();
            _mushroomCloud.Width = 280;
            _mushroomCloud.Height = 230;
            _mushroomCloud.RenderTransformOrigin = new Point(0.5, 1.0);
            _mushScale = new ScaleTransform(0.1, 0.1);
            _mushroomCloud.RenderTransform = _mushScale;
            _mushroomCloud.Opacity = 0;
            _mushroomCloud.IsHitTestVisible = false;

            Rectangle stem = new Rectangle();
            stem.Width = 76;
            stem.Height = 120;
            stem.RadiusX = 14;
            stem.RadiusY = 14;
            LinearGradientBrush sb = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            sb.GradientStops.Add(new GradientStop(Color.FromRgb(154, 52, 18), 0));
            sb.GradientStops.Add(new GradientStop(Color.FromRgb(249, 115, 22), 0.3));
            sb.GradientStops.Add(new GradientStop(Color.FromRgb(253, 224, 71), 0.5));
            sb.GradientStops.Add(new GradientStop(Color.FromRgb(249, 115, 22), 0.7));
            sb.GradientStops.Add(new GradientStop(Color.FromRgb(154, 52, 18), 1));
            stem.Fill = sb;
            stem.Stroke = new SolidColorBrush(Color.FromRgb(28, 25, 23));
            stem.StrokeThickness = 4;
            Canvas.SetLeft(stem, 102);
            Canvas.SetTop(stem, 102);
            _mushroomCloud.Children.Add(stem);

            Ellipse ring = new Ellipse();
            ring.Width = 176;
            ring.Height = 28;
            ring.Fill = new SolidColorBrush(Color.FromArgb(225, 255, 251, 235));
            ring.Stroke = new SolidColorBrush(Color.FromRgb(217, 119, 87));
            ring.StrokeThickness = 3;
            Canvas.SetLeft(ring, 52);
            Canvas.SetTop(ring, 126);
            _mushroomCloud.Children.Add(ring);

            Ellipse cap = new Ellipse();
            cap.Width = 236;
            cap.Height = 132;
            RadialGradientBrush cb = new RadialGradientBrush();
            cb.GradientOrigin = new Point(0.5, 0.4);
            cb.GradientStops.Add(new GradientStop(Color.FromRgb(255, 251, 235), 0.0));
            cb.GradientStops.Add(new GradientStop(Color.FromRgb(253, 224, 71), 0.28));
            cb.GradientStops.Add(new GradientStop(Color.FromRgb(249, 115, 22), 0.58));
            cb.GradientStops.Add(new GradientStop(Color.FromRgb(217, 119, 87), 0.82));
            cb.GradientStops.Add(new GradientStop(Color.FromRgb(124, 45, 18), 1.0));
            cap.Fill = cb;
            cap.Stroke = new SolidColorBrush(Color.FromRgb(28, 25, 23));
            cap.StrokeThickness = 5;
            cap.Effect = new DropShadowEffect { Color = Color.FromRgb(249, 115, 22), BlurRadius = 26, ShadowDepth = 0 };
            Canvas.SetLeft(cap, 22);
            Canvas.SetTop(cap, 12);
            _mushroomCloud.Children.Add(cap);

            Image nstar = MakeSprite("clawd-star.png", 98, 98, false);
            Canvas.SetLeft(nstar, 91);
            Canvas.SetTop(nstar, 28);
            _mushroomCloud.Children.Add(nstar);

            Canvas.SetLeft(_mushroomCloud, (BaseW - 280) / 2.0);
            Canvas.SetTop(_mushroomCloud, 38);
            _stageCanvas.Children.Add(_mushroomCloud);
        }

        private void BuildCutInStrip()
        {
            _cutInStrip = new Grid();
            _cutInStrip.Width = BaseW + 40;
            _cutInStrip.Height = 76;
            LinearGradientBrush bg = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            bg.GradientStops.Add(new GradientStop(Color.FromArgb(245, 12, 10, 9), 0.0));
            bg.GradientStops.Add(new GradientStop(Color.FromArgb(245, 194, 65, 12), 0.25));
            bg.GradientStops.Add(new GradientStop(Color.FromArgb(250, 217, 119, 87), 0.52));
            bg.GradientStops.Add(new GradientStop(Color.FromArgb(245, 245, 158, 11), 0.78));
            bg.GradientStops.Add(new GradientStop(Color.FromArgb(245, 12, 10, 9), 1.0));
            _cutInStrip.Background = bg;

            Border border = new Border();
            border.BorderBrush = new SolidColorBrush(Color.FromRgb(254, 240, 138));
            border.BorderThickness = new Thickness(0, 3, 0, 3);
            _cutInStrip.Children.Add(border);

            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;
            sp.HorizontalAlignment = HorizontalAlignment.Center;
            sp.VerticalAlignment = VerticalAlignment.Center;
            sp.Children.Add(MakeSprite("clawd-fighter.png", 64, 54, true));

            StackPanel txt = new StackPanel();
            txt.Margin = new Thickness(12, 0, 12, 0);
            txt.VerticalAlignment = VerticalAlignment.Center;
            txt.Children.Add(new TextBlock
            {
                Text = "MULTI-AGENT SUPER ART",
                FontFamily = EditorialSerif,
                FontWeight = FontWeights.Bold,
                FontSize = 10,
                Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138))
            });
            txt.Children.Add(new TextBlock
            {
                Text = "CLAWD SWARM!!",
                FontFamily = EditorialSerif,
                FontWeight = FontWeights.Bold,
                FontStyle = FontStyles.Italic,
                FontSize = 26,
                Foreground = Brushes.White,
                Effect = new DropShadowEffect { Color = Color.FromRgb(124, 45, 18), BlurRadius = 2, ShadowDepth = 3 }
            });
            sp.Children.Add(txt);

            Image botR = MakeSprite("clawd-fighter.png", 64, 54, true);
            botR.RenderTransformOrigin = new Point(0.5, 0.5);
            botR.RenderTransform = new ScaleTransform(-1, 1);
            sp.Children.Add(botR);
            _cutInStrip.Children.Add(sp);

            TransformGroup tg = new TransformGroup();
            tg.Children.Add(new SkewTransform(0, -4));
            _cutInTx = new TranslateTransform(-520, 0);
            tg.Children.Add(_cutInTx);
            _cutInStrip.RenderTransform = tg;
            _cutInStrip.Opacity = 0;
            _cutInStrip.IsHitTestVisible = false;
            Canvas.SetLeft(_cutInStrip, -20);
            Canvas.SetTop(_cutInStrip, 102);
            _stageCanvas.Children.Add(_cutInStrip);
        }

        private void BuildBottomHud()
        {
            // Sleek dark floating pill backing right below Target
            Border hudBox = new Border();
            hudBox.Width = 368;
            hudBox.Height = 62;
            hudBox.CornerRadius = new CornerRadius(10);
            hudBox.Background = new SolidColorBrush(Color.FromArgb(205, 16, 13, 12));
            hudBox.BorderBrush = new SolidColorBrush(Color.FromArgb(170, 217, 119, 87));
            hudBox.BorderThickness = new Thickness(1.5);
            hudBox.Padding = new Thickness(12, 5, 12, 6);
            hudBox.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 12, ShadowDepth = 3, Opacity = 0.7 };
            Canvas.SetLeft(hudBox, (BaseW - 368) / 2.0);
            Canvas.SetTop(hudBox, 266);

            StackPanel stack = new StackPanel();
            hudBox.Child = stack;

            // Row 1: Clawd icon + Title + Status
            DockPanel header = new DockPanel();
            header.Margin = new Thickness(2, 0, 2, 3);
            StackPanel brand = new StackPanel { Orientation = Orientation.Horizontal };
            Image miniIcon = MakeSprite("clawd-star.png", 13, 13, false);
            miniIcon.Margin = new Thickness(0, 0, 5, 0);
            brand.Children.Add(miniIcon);
            brand.Children.Add(new TextBlock
            {
                Text = "CLAWD · PIXEL PUNCH",
                FontFamily = EditorialSerif,
                FontWeight = FontWeights.Bold,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(255, 251, 235))
            });
            DockPanel.SetDock(brand, Dock.Left);
            header.Children.Add(brand);

            _hudStatusTxt = new TextBlock
            {
                Text = "IDLE · PEACEFUL",
                FontFamily = EditorialSerif,
                FontWeight = FontWeights.Bold,
                FontSize = 9.5,
                HorizontalAlignment = HorizontalAlignment.Right,
                Foreground = new SolidColorBrush(Color.FromRgb(253, 230, 138))
            };
            header.Children.Add(_hudStatusTxt);
            stack.Children.Add(header);

            // Row 2: Skewed SF6/KOF Glowing HP Bar + Lagging Red Damage Trail
            Border hpShell = new Border();
            hpShell.Width = _hpBarMaxW + 4;
            hpShell.Height = 18;
            hpShell.Background = new SolidColorBrush(Color.FromRgb(28, 25, 23));
            hpShell.BorderBrush = new SolidColorBrush(Color.FromRgb(217, 119, 87));
            hpShell.BorderThickness = new Thickness(2);
            hpShell.RenderTransformOrigin = new Point(0.5, 0.5);
            hpShell.RenderTransform = new SkewTransform(-18, 0);
            hpShell.ClipToBounds = true;

            Canvas hpInner = new Canvas { Width = _hpBarMaxW, Height = 14 };
            _hpTrailRect = new Rectangle
            {
                Width = _hpBarMaxW,
                Height = 14,
                Fill = new LinearGradientBrush(Color.FromRgb(153, 27, 27), Color.FromRgb(248, 113, 113), 0)
            };
            hpInner.Children.Add(_hpTrailRect);

            LinearGradientBrush hpGrad = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            hpGrad.GradientStops.Add(new GradientStop(Color.FromRgb(217, 119, 87), 0.0));
            hpGrad.GradientStops.Add(new GradientStop(Color.FromRgb(245, 158, 11), 0.55));
            hpGrad.GradientStops.Add(new GradientStop(Color.FromRgb(253, 224, 71), 1.0));
            _hpFillRect = new Rectangle { Width = _hpBarMaxW, Height = 14, Fill = hpGrad };
            hpInner.Children.Add(_hpFillRect);

            // Animated Sheen Sweep across HP bar
            LinearGradientBrush sheenB = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            sheenB.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0));
            sheenB.GradientStops.Add(new GradientStop(Color.FromArgb(145, 255, 255, 255), 0.5));
            sheenB.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1));
            _hpSheenRect = new Rectangle { Width = 76, Height = 14, Fill = sheenB };
            _sheenTx = new TranslateTransform(-80, 0);
            _hpSheenRect.RenderTransform = _sheenTx;
            hpInner.Children.Add(_hpSheenRect);

            hpShell.Child = hpInner;
            stack.Children.Add(hpShell);

            // Row 3: SWARM GAUGE
            DockPanel powRow = new DockPanel();
            powRow.Margin = new Thickness(2, 4, 2, 0);
            Border powBadge = new Border
            {
                Background = new LinearGradientBrush(Color.FromRgb(194, 65, 12), Color.FromRgb(245, 158, 11), 0),
                Padding = new Thickness(6, 1, 6, 1),
                Margin = new Thickness(0, 0, 8, 0),
                RenderTransform = new SkewTransform(-16, 0),
                Child = new TextBlock
                {
                    Text = "SWARM GAUGE",
                    FontFamily = EditorialSerif,
                    FontWeight = FontWeights.Bold,
                    FontSize = 9,
                    Foreground = Brushes.White
                }
            };
            DockPanel.SetDock(powBadge, Dock.Left);
            powRow.Children.Add(powBadge);

            Border powShell = new Border
            {
                Width = _powBarMaxW + 2,
                Height = 9,
                Background = new SolidColorBrush(Color.FromRgb(28, 25, 23)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(120, 113, 108)),
                BorderThickness = new Thickness(1),
                RenderTransform = new SkewTransform(-18, 0),
                ClipToBounds = true
            };
            Canvas powInner = new Canvas { Width = _powBarMaxW, Height = 7 };
            _powerFillRect = new Rectangle
            {
                Width = 0,
                Height = 7,
                Fill = new LinearGradientBrush(Color.FromRgb(217, 119, 87), Color.FromRgb(254, 240, 138), 0)
            };
            powInner.Children.Add(_powerFillRect);
            powShell.Child = powInner;
            powRow.Children.Add(powShell);
            stack.Children.Add(powRow);

            _stageCanvas.Children.Add(hudBox);
        }

        private void BuildContextMenu()
        {
            ContextMenu menu = new ContextMenu();

            _sizeSmallItem = new MenuItem { Header = "缩放：小 (75%)", IsCheckable = true };
            _sizeSmallItem.Click += delegate { ApplyScale(0.75); };
            _sizeMedItem = new MenuItem { Header = "缩放：中 (90% · 默认)", IsCheckable = true, IsChecked = true };
            _sizeMedItem.Click += delegate { ApplyScale(0.90); };
            _sizeLargeItem = new MenuItem { Header = "缩放：大 (115%)", IsCheckable = true };
            _sizeLargeItem.Click += delegate { ApplyScale(1.15); };

            menu.Items.Add(_sizeSmallItem);
            menu.Items.Add(_sizeMedItem);
            menu.Items.Add(_sizeLargeItem);
            menu.Items.Add(new Separator());

            _lockMenuItem = new MenuItem { Header = "锁定位置（防误拖）", IsCheckable = true };
            _lockMenuItem.Click += delegate { _isLocked = _lockMenuItem.IsChecked; };
            menu.Items.Add(_lockMenuItem);
            menu.Items.Add(new Separator());

            MenuItem testBomb = new MenuItem { Header = "演示：💣 自爆 Swarm K.O." };
            testBomb.Click += delegate { TriggerSwarmSuper(0); };
            menu.Items.Add(testBomb);

            MenuItem testKick = new MenuItem { Header = "演示：🦶 飞踢上天 Swarm K.O." };
            testKick.Click += delegate { TriggerSwarmSuper(1); };
            menu.Items.Add(testKick);

            menu.Items.Add(new Separator());
            MenuItem exitItem = new MenuItem { Header = "退出 PixelPunchPet" };
            exitItem.Click += delegate { Close(); };
            menu.Items.Add(exitItem);

            ContextMenu = menu;
        }

        private void ApplyScale(double s)
        {
            _currentScale = s;
            _uiScale.ScaleX = s;
            _uiScale.ScaleY = s;
            Width = BaseW * s;
            Height = BaseH * s;
            if (_sizeSmallItem != null)
            {
                _sizeSmallItem.IsChecked = Math.Abs(s - 0.75) < 0.01;
                _sizeMedItem.IsChecked = Math.Abs(s - 0.90) < 0.01;
                _sizeLargeItem.IsChecked = Math.Abs(s - 1.15) < 0.01;
            }
        }

        private void PositionBottomRight()
        {
            Rect wa = SystemParameters.WorkArea;
            Left = wa.Right - Width - 16;
            Top = wa.Bottom - Height - 8;
        }

        private void OnMouseDragStart(object sender, MouseButtonEventArgs e)
        {
            if (!_isLocked && e.ChangedButton == MouseButton.Left)
            {
                try { DragMove(); } catch { }
            }
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_NOACTIVATE);

            InstallHooks();
            _clock.Start();
            _lastTime = _clock.Elapsed.TotalSeconds;
            CompositionTarget.Rendering += OnRenderFrame;
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            CompositionTarget.Rendering -= OnRenderFrame;
            UninstallHooks();
        }

        private void InstallHooks()
        {
            _kbProc = KbHookCallback;
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                IntPtr hMod = GetModuleHandle(curModule.ModuleName);
                _kbHookId = SetWindowsHookEx(WH_KEYBOARD_LL, _kbProc, hMod, 0);
            }
        }

        private void UninstallHooks()
        {
            if (_kbHookId != IntPtr.Zero) { UnhookWindowsHookEx(_kbHookId); _kbHookId = IntPtr.Zero; }
        }

        private IntPtr KbHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
            {
                int vkCode = Marshal.ReadInt32(lParam);
                Dispatcher.BeginInvoke(new Action(delegate { HandleGlobalKey(vkCode); }));
            }
            return CallNextHookEx(_kbHookId, nCode, wParam, lParam);
        }

        private void HandleGlobalKey(int vkCode)
        {
            if (_state == PetState.SwarmSuper) return;

            // Backspace = cheeky smug tease!
            if (vkCode == 0x08)
            {
                _smugTimer = 0.48;
                _timeSinceInput = 0.0;
                if (_state == PetState.Idle) _state = PetState.Combat;
                return;
            }

            bool isLeft;
            if (vkCode == 0x20) // Spacebar alternates
            {
                isLeft = _altPunchLeft;
                _altPunchLeft = !_altPunchLeft;
            }
            else
            {
                isLeft = LeftKeys.Contains(vkCode);
            }
            RegisterPunch(isLeft);
        }

        private void RegisterPunch(bool fromLeft)
        {
            _state = PetState.Combat;
            _timeSinceInput = 0.0;
            _smugTimer = 0.0;
            _comboCount++;

            _hp = Math.Max(8.0, _hp - 4.8);
            _power = Math.Min(100.0, _power + 5.0); // 20 hits -> 100% AUTO SWARM!

            // Launch punch + Street Fighter hitstop + neck recoil impulse
            _hitstopTimer = 0.075;
            _impactFaceTimer = 0.19;
            _impactDir = fromLeft ? 1 : -1;
            _suitJolt = 1.0;
            _shakeMag = 7.5;

            if (fromLeft)
            {
                _punchTimerL = 0.24;
                _sparkTimerL = 0.22;
                _headVX = 220.0;
                _headVAngle = 190.0;
                _headX = 14.0;
                _headAngle = 15.0;
            }
            else
            {
                _punchTimerR = 0.24;
                _sparkTimerR = 0.22;
                _headVX = -220.0;
                _headVAngle = -190.0;
                _headX = -14.0;
                _headAngle = -15.0;
            }

            _comboNumTxt.Text = string.Format("{0} HITS!", _comboCount);
            _comboSubTxt.Text = (_comboCount >= 12) ? "SWARM CHARGING!!" : "CLAWD COUNTER";

            // Auto-trigger Clawd SWARM when gauge hits 100%!
            if (_power >= 100.0)
            {
                int randomMode = _rng.Next(0, 2); // 50% Self-Destruct Bomb, 50% Flying Kick Sky!
                TriggerSwarmSuper(randomMode);
            }
        }

        private void TriggerSwarmSuper(int finisherMode)
        {
            _state = PetState.SwarmSuper;
            _superFinisherMode = finisherMode;
            _superTimer = 0.0;
            _timeSinceInput = 0.0;
            _punchTimerL = 0;
            _punchTimerR = 0;
            _sparkTimerL = 0;
            _sparkTimerR = 0;
            _power = 100.0;
            _hudStatusTxt.Text = (finisherMode == 0) ? "SWARM · BOMB K.O." : "SWARM · KICK K.O.";
        }

        private void SetHeadSprite(string key)
        {
            if (_imgs.ContainsKey(key) && _headImg.Source != _imgs[key])
                _headImg.Source = _imgs[key];
        }

        private void SetIdleSprite(string key)
        {
            if (_imgs.ContainsKey(key) && _idleFullImg.Source != _imgs[key])
                _idleFullImg.Source = _imgs[key];
        }

        private void HideSuperOverlays()
        {
            _superAura.Opacity = 0;
            _flashRect.Opacity = 0;
            _cmdPill.Opacity = 0;
            _cutInStrip.Opacity = 0;
            _bombBot.Opacity = 0;
            _bombWarn.Opacity = 0;
            _mushroomCloud.Opacity = 0;
            _smokeTxt.Opacity = 0;
            _charredTint.Opacity = 0;
            _kickerBot.Opacity = 0;
            _kickTrail.Opacity = 0;
            _skyTwinkle.Opacity = 0;
            _skyDing.Opacity = 0;
            _megaStar.Opacity = 0;
            _fireSpark.Opacity = 0;
            _koText.Opacity = 0;
            _koSlash.Opacity = 0;
            for (int i = 0; i < 5; i++) _beams[i].Opacity = 0;
            for (int i = 0; i < 9; i++) _swarmBots[i].Opacity = 0;
            for (int i = 0; i < 5; i++) _victoryBots[i].Opacity = 0;
            for (int i = 0; i < 3; i++) _orbitStars[i].Opacity = 0;
        }

        private void OnRenderFrame(object sender, EventArgs e)
        {
            double now = _clock.Elapsed.TotalSeconds;
            double dt = now - _lastTime;
            _lastTime = now;
            if (dt <= 0 || dt > 0.1) dt = 0.016;

            // Animated HP Sheen Sweep
            _sheenTimer = (_sheenTimer + dt * 0.72) % 1.0;
            _sheenTx.X = -80.0 + _sheenTimer * (_hpBarMaxW + 160.0);

            // Smooth lagging crimson red HP damage trail
            if (_hpTrail > _hp)
                _hpTrail = Math.Max(_hp, _hpTrail - dt * 36.0);
            else
                _hpTrail = _hp;

            // Update HUD bar widths
            _hpFillRect.Width = Math.Max(0, _hpBarMaxW * (_hp / 100.0));
            _hpTrailRect.Width = Math.Max(0, _hpBarMaxW * (_hpTrail / 100.0));
            _powerFillRect.Width = Math.Max(0, _powBarMaxW * (_power / 100.0));

            if (_state == PetState.SwarmSuper)
            {
                UpdateSwarmSuper(dt);
                return;
            }

            HideSuperOverlays();
            // Reset rig root transform cleanly
            _rigTx.X = 0; _rigTx.Y = 0; _rigRot.Angle = 0; _rigScale.ScaleX = 1; _rigScale.ScaleY = 1;
            _rigRoot.Opacity = 1;

            _timeSinceInput += dt;
            if (_timeSinceInput > 3.0)
            {
                _state = PetState.Idle;
                _comboCount = 0;
                _hp = Math.Min(100.0, _hp + dt * 28.0);
                _power = Math.Max(0.0, _power - dt * 10.0);
            }

            // Screen shake decay
            if (_shakeMag > 0.1)
            {
                _shakeTx.X = (_rng.NextDouble() * 2.0 - 1.0) * _shakeMag;
                _shakeTx.Y = (_rng.NextDouble() * 2.0 - 1.0) * _shakeMag * 0.6;
                _shakeMag *= Math.Pow(0.001, dt);
            }
            else
            {
                _shakeTx.X = 0; _shakeTx.Y = 0;
            }

            if (_state == PetState.Idle)
            {
                UpdateIdleState(dt);
            }
            else
            {
                UpdateCombatState(dt);
            }
        }

        private void UpdateIdleState(double dt)
        {
            _idleCycleTimer += dt;
            _comboPanel.Opacity = 0;
            _hudStatusTxt.Text = "IDLE · FAWNING";

            // Cycle smoothly between Fawning (rubbing hands), Happy, Laughing
            int phase = ((int)(_idleCycleTimer / 2.6)) % 3;
            if (phase == 0) SetIdleSprite("expr-fawning.png");
            else if (phase == 1) SetIdleSprite("expr-happy.png");
            else SetIdleSprite("expr-laughing.png");

            _idleFullImg.Opacity = 1;
            _headImg.Opacity = 0;
            _suitImg.Opacity = 0;

            double bob = Math.Sin(_idleCycleTimer * 3.2) * 3.0;
            _rigTx.Y = bob;

            // Gloves resting calmly & symmetrically at sides
            _gloveL.Opacity = 0.68;
            _gloveR.Opacity = 0.68;
            _glTx.X = -6; _glTx.Y = 12 + bob * 0.5; _glScale.ScaleX = 0.76; _glScale.ScaleY = 0.76; _glRot.Angle = 8;
            _grTx.X = 6; _grTx.Y = 12 + bob * 0.5; _grScale.ScaleX = -0.76; _grScale.ScaleY = 0.76; _grRot.Angle = -8;
            _starSparkL.Opacity = 0;
            _starSparkR.Opacity = 0;
        }

        private void UpdateCombatState(double dt)
        {
            _idleFullImg.Opacity = 0;
            _headImg.Opacity = 1;
            _suitImg.Opacity = 1;
            _comboPanel.Opacity = (_comboCount > 0) ? 1.0 : 0.0;

            // Hitstop freeze micro-vibration!
            if (_hitstopTimer > 0)
            {
                _hitstopTimer -= dt;
                _headTx.X = _headX + (_rng.NextDouble() * 4.0 - 2.0);
                _headTx.Y = -4.0 + (_rng.NextDouble() * 3.0 - 1.5);
                _headRot.Angle = _headAngle;
            }
            else
            {
                // Damped spring physics returning head naturally on neck pivot!
                double k = 240.0;
                double damp = 18.0;
                double ax = -k * _headX - damp * _headVX;
                _headVX += ax * dt;
                _headX += _headVX * dt;

                double aa = -k * _headAngle - damp * _headVAngle;
                _headVAngle += aa * dt;
                _headAngle += _headVAngle * dt;

                _headTx.X = _headX;
                _headTx.Y = -Math.Abs(_headX) * 0.18;
                _headRot.Angle = _headAngle;
            }

            // Suit heavy downward weight settle
            _suitJolt = Math.Max(0, _suitJolt - dt * 6.5);
            _suitTx.Y = _suitJolt * 4.5;
            _suitTx.X = _impactDir * _suitJolt * 3.5;
            _suitScale.ScaleX = 1.0 + _suitJolt * 0.03;
            _suitScale.ScaleY = 1.0 - _suitJolt * 0.04;

            // Choose Head Expression
            if (_impactFaceTimer > 0)
            {
                _impactFaceTimer -= dt;
                SetHeadSprite(_impactDir >= 0 ? "head-impact-r.png" : "head-impact-l.png");
                _hudStatusTxt.Text = "CRITICAL HIT!!";
            }
            else if (_smugTimer > 0)
            {
                _smugTimer -= dt;
                SetHeadSprite("head-confused.png");
                _hudStatusTxt.Text = "BACKSPACE TEASE?";
            }
            else if (_comboCount <= 5)
            {
                SetHeadSprite("head-furious.png");
                _hudStatusTxt.Text = "FURIOUS · FIGHT BACK!";
            }
            else
            {
                SetHeadSprite("head-hysterical.png");
                _hudStatusTxt.Text = "HYSTERICAL · MERCY!!";
            }

            // Left Glove Punch Arc
            if (_punchTimerL > 0)
            {
                _punchTimerL = Math.Max(0, _punchTimerL - dt);
                double p = 1.0 - (_punchTimerL / 0.24); // 0 -> 1
                double thrust = (p < 0.35) ? 1.0 : Math.Max(0, 1.0 - (p - 0.35) / 0.65);
                _gloveL.Opacity = 1.0;
                _glTx.X = -12 + thrust * 124.0;
                _glTx.Y = 12 - thrust * 24.0;
                double sc = 0.80 + thrust * 0.38;
                _glScale.ScaleX = sc; _glScale.ScaleY = sc;
                _glRot.Angle = 6 - thrust * 16.0;
            }
            else
            {
                _gloveL.Opacity = 0.85;
                _glTx.X = -6; _glTx.Y = 12; _glScale.ScaleX = 0.78; _glScale.ScaleY = 0.78; _glRot.Angle = 6;
            }

            // Right Glove Punch Arc
            if (_punchTimerR > 0)
            {
                _punchTimerR = Math.Max(0, _punchTimerR - dt);
                double p = 1.0 - (_punchTimerR / 0.24);
                double thrust = (p < 0.35) ? 1.0 : Math.Max(0, 1.0 - (p - 0.35) / 0.65);
                _gloveR.Opacity = 1.0;
                _grTx.X = 6 - thrust * 116.0;
                _grTx.Y = 12 - thrust * 24.0;
                double sc = 0.80 + thrust * 0.38;
                _grScale.ScaleX = -sc; _grScale.ScaleY = sc;
                _grRot.Angle = -6 + thrust * 16.0;
            }
            else
            {
                _gloveR.Opacity = 0.85;
                _grTx.X = 6; _grTx.Y = 12; _grScale.ScaleX = -0.78; _grScale.ScaleY = 0.78; _grRot.Angle = -6;
            }

            // Clawd Starburst Hit-Sparks
            if (_sparkTimerL > 0)
            {
                _sparkTimerL = Math.Max(0, _sparkTimerL - dt);
                double p = 1.0 - (_sparkTimerL / 0.22);
                _starSparkL.Opacity = (p < 0.75) ? 1.0 : (1.0 - p) * 4.0;
                double sc = 0.65 + p * 0.72;
                _ssLScale.ScaleX = sc; _ssLScale.ScaleY = sc;
                _ssLRot.Angle = p * 115.0;
            }
            else _starSparkL.Opacity = 0;

            if (_sparkTimerR > 0)
            {
                _sparkTimerR = Math.Max(0, _sparkTimerR - dt);
                double p = 1.0 - (_sparkTimerR / 0.22);
                _starSparkR.Opacity = (p < 0.75) ? 1.0 : (1.0 - p) * 4.0;
                double sc = 0.65 + p * 0.72;
                _ssRScale.ScaleX = sc; _ssRScale.ScaleY = sc;
                _ssRRot.Angle = -p * 115.0;
            }
            else _starSparkR.Opacity = 0;
        }

        // =====================================================================
        // FULL 4-ACT Clawd AGENT SWARM SUPER ART + DUAL RANDOM K.O. FINISHERS!
        // Total duration: 7.4s
        // 0.00 - 1.10s : ACT 1 - Orange Beams + 9 Bots Drop-In Bouncy Surround!
        // 1.10 - 1.75s : ACT 2 - KOF Diagonal Cut-In Strip + Terrified Tremble!
        // 1.75 - 3.20s : ACT 3 - 9-Bot Swarm Chaos Beatdown (32 HITS!)
        // 3.20 - 6.60s : ACT 4 - Finisher A (💣 Self-Destruct Bomb) OR Finisher B (🦶 Flying Kick Sky)!
        // 6.60 - 7.40s : ACT 5 - Groveling Fawning Recovery!
        // =====================================================================
        private void UpdateSwarmSuper(double dt)
        {
            _superTimer += dt;
            double t = _superTimer;

            // Default reset for frame
            _idleFullImg.Opacity = 0;
            _headImg.Opacity = 1;
            _suitImg.Opacity = 1;
            _gloveL.Opacity = 0;
            _gloveR.Opacity = 0;
            _flashRect.Opacity = 0;
            _shakeTx.X = 0; _shakeTx.Y = 0;

            // Backdrop dark aura fades in cleanly for drama, fades out at end
            if (t < 0.2) _superAura.Opacity = t / 0.2;
            else if (t < 6.4) _superAura.Opacity = 0.94;
            else if (t < 7.0) _superAura.Opacity = Math.Max(0, 0.94 * (1.0 - (t - 6.4) / 0.6));
            else _superAura.Opacity = 0;

            // -----------------------------------------------------------------
            // ACT 1: ENTRANCE — Teleport Beams & 9 Bots Drop-In Surround (0..1.1s)
            // -----------------------------------------------------------------
            if (t < 1.10)
            {
                _cmdPill.Opacity = 1.0;
                _cutInStrip.Opacity = 0;
                _comboPanel.Opacity = 0;
                SetHeadSprite(t < 0.45 ? "head-surprised.png" : "head-hysterical.png");

                // Terrified trembling once surrounded
                double tr = (t > 0.45) ? Math.Sin(t * 58.0) * 4.5 : 0;
                _headTx.X = tr; _headTx.Y = (t > 0.45) ? 3.5 : 0; _headRot.Angle = tr * 0.7;

                // Beams flash staggered
                for (int i = 0; i < 5; i++)
                {
                    double bt = t - i * 0.08;
                    _beams[i].Opacity = (bt > 0 && bt < 0.35) ? Math.Sin((bt / 0.35) * Math.PI) : 0;
                }

                // 9 Bots drop in with bouncy squash landing!
                for (int i = 0; i < 9; i++)
                {
                    double delay = i * 0.07;
                    double lt = t - delay;
                    double flipX = (i == 3 || i == 4 || i == 5 || i == 8) ? -1.0 : 1.0;
                    if (lt <= 0)
                    {
                        _swarmBots[i].Opacity = 0;
                    }
                    else if (lt < 0.22)
                    {
                        double p = lt / 0.22;
                        _swarmBots[i].Opacity = 1;
                        _sbTx[i].X = 0;
                        _sbTx[i].Y = -180.0 * (1.0 - p * p);
                        _sbScale[i].ScaleX = flipX * 0.85;
                        _sbScale[i].ScaleY = 1.22;
                        _sbRot[i].Angle = 0;
                    }
                    else if (lt < 0.38)
                    {
                        double p = (lt - 0.22) / 0.16;
                        double sq = Math.Sin(p * Math.PI);
                        _swarmBots[i].Opacity = 1;
                        _sbTx[i].X = 0;
                        _sbTx[i].Y = sq * 5.0;
                        _sbScale[i].ScaleX = flipX * (1.0 + sq * 0.24);
                        _sbScale[i].ScaleY = 1.0 - sq * 0.24;
                    }
                    else
                    {
                        _swarmBots[i].Opacity = 1;
                        _sbTx[i].X = 0; _sbTx[i].Y = 0;
                        _sbScale[i].ScaleX = flipX; _sbScale[i].ScaleY = 1.0;
                        _sbRot[i].Angle = 0;
                    }
                }
                return;
            }

            // -----------------------------------------------------------------
            // ACT 2: KOF DIAGONAL CUT-IN STRIP + CROUCH READY (1.10..1.75s)
            // -----------------------------------------------------------------
            if (t < 1.75)
            {
                _cmdPill.Opacity = 0;
                for (int i = 0; i < 5; i++) _beams[i].Opacity = 0;
                SetHeadSprite("head-hysterical.png");
                double tr = Math.Sin(t * 62.0) * 5.0;
                _headTx.X = tr; _headTx.Y = 4.0; _headRot.Angle = tr * 0.8;

                double ct = (t - 1.10) / 0.65;
                _cutInStrip.Opacity = 1.0;
                if (ct < 0.22) _cutInTx.X = -520.0 * (1.0 - ct / 0.22);
                else if (ct < 0.80) _cutInTx.X = 0;
                else _cutInTx.X = 520.0 * ((ct - 0.80) / 0.20);

                // Bots crouch down ready to pounce!
                for (int i = 0; i < 9; i++)
                {
                    double flipX = (i == 3 || i == 4 || i == 5 || i == 8) ? -1.0 : 1.0;
                    _swarmBots[i].Opacity = 1;
                    _sbTx[i].Y = 5.0;
                    _sbScale[i].ScaleX = flipX * 1.14;
                    _sbScale[i].ScaleY = 0.84;
                }
                _power = Math.Max(0, 100.0 * (1.0 - ct));
                return;
            }

            // -----------------------------------------------------------------
            // ACT 3: 9-BOT SWARM CHAOS BEATDOWN (1.75..3.20s)
            // -----------------------------------------------------------------
            if (t < 3.20)
            {
                _cutInStrip.Opacity = 0;
                _power = 0;
                double st = t - 1.75; // 0..1.45s
                double prog = st / 1.45;

                // Combo rapidly climbs to 32 HITS!
                int hits = Math.Min(32, 8 + (int)(prog * 25));
                _comboPanel.Opacity = 1;
                _comboNumTxt.Text = string.Format("{0} HITS!", hits);
                _comboSubTxt.Text = "AGENT SWARM RUSH!!";

                // Drain HP from current down to 26% (saved for Finisher K.O.!)
                _hp = Math.Max(26.0, 26.0 + (1.0 - prog) * 58.0);

                // Pinball Target left/right
                int cycle = (int)(st / 0.14);
                bool rightWhip = (cycle % 2 == 0);
                SetHeadSprite(rightWhip ? "head-impact-r.png" : "head-impact-l.png");
                _headTx.X = rightWhip ? 20.0 : -20.0;
                _headTx.Y = -7.0;
                _headRot.Angle = rightWhip ? 18.0 : -18.0;
                _suitTx.X = rightWhip ? 4.5 : -4.5;
                _suitTx.Y = 3.5;

                // Screen shake
                _shakeTx.X = (_rng.NextDouble() * 2.0 - 1.0) * 9.0;
                _shakeTx.Y = (_rng.NextDouble() * 2.0 - 1.0) * 5.5;

                // All 9 bots orbit & slam into Target's center (230, 125)
                for (int i = 0; i < 9; i++)
                {
                    _swarmBots[i].Opacity = 1;
                    double phase = st * 6.5 + i * 0.9;
                    double lunge = 0.55 + 0.45 * Math.Sin(phase);
                    double targetX = 196.0 + Math.Cos(phase * 1.3 + i) * 34.0;
                    double targetY = 104.0 + Math.Sin(phase * 1.7 + i) * 36.0;
                    _sbTx[i].X = (targetX - _sbHomeX[i]) * lunge;
                    _sbTx[i].Y = (targetY - _sbHomeY[i]) * lunge;
                    _sbRot[i].Angle = (i >= 7) ? (st * 540.0) : Math.Sin(phase) * 26.0;
                    double flipX = (_sbHomeX[i] > 230) ? -1.0 : 1.0;
                    _sbScale[i].ScaleX = flipX * (0.95 + lunge * 0.25);
                    _sbScale[i].ScaleY = 0.95 + lunge * 0.25;
                }

                // Rapid alternating Clawd Starbursts
                _starSparkL.Opacity = rightWhip ? 1.0 : 0.0;
                _ssLScale.ScaleX = 1.25; _ssLScale.ScaleY = 1.25; _ssLRot.Angle = st * 260.0;
                _starSparkR.Opacity = rightWhip ? 0.0 : 1.0;
                _ssRScale.ScaleX = 1.25; _ssRScale.ScaleY = 1.25; _ssRRot.Angle = -st * 260.0;
                return;
            }

            _starSparkL.Opacity = 0;
            _starSparkR.Opacity = 0;

            // -----------------------------------------------------------------
            // ACT 4: DUAL RANDOM K.O. FINISHER (3.20..6.60s)
            // -----------------------------------------------------------------
            if (t < 6.60)
            {
                double ft = t - 3.20; // 0..3.40s
                if (_superFinisherMode == 0)
                    UpdateFinisherSelfDestruct(ft);
                else
                    UpdateFinisherFlyingKick(ft);
                return;
            }

            // -----------------------------------------------------------------
            // ACT 5: GROVELING FAWNING RECOVERY (6.60..7.40s)
            // -----------------------------------------------------------------
            HideSuperOverlays();
            _rigTx.X = 0; _rigTx.Y = 0; _rigRot.Angle = 0; _rigScale.ScaleX = 1; _rigScale.ScaleY = 1;
            _rigRoot.Opacity = 1;
            _headTx.X = 0; _headTx.Y = 0; _headRot.Angle = 0;
            _suitTx.X = 0; _suitTx.Y = 0;
            _idleFullImg.Opacity = 1;
            _headImg.Opacity = 0;
            _suitImg.Opacity = 0;
            SetIdleSprite("expr-fawning.png");
            _comboPanel.Opacity = 0;
            _hudStatusTxt.Text = "MERCY · FAWNING";
            _hp = Math.Min(100.0, _hp + dt * 150.0);

            if (t >= 7.40)
            {
                _hp = 100.0;
                _hpTrail = 100.0;
                _power = 0.0;
                _comboCount = 0;
                _state = PetState.Idle;
                _idleCycleTimer = 0;
            }
        }

        // =====================================================================
        // FINISHER A: 💣 小机器人贴脸自爆 (ft: 0.00 -> 3.40s)
        // =====================================================================
        private void UpdateFinisherSelfDestruct(double ft)
        {
            if (ft < 1.15)
            {
                // Side swarm bots panic & flee offscreen!
                double p = ft / 1.15;
                for (int i = 0; i < 9; i++)
                {
                    if (i == 6) { _swarmBots[i].Opacity = 0; continue; }
                    double dir = (_sbHomeX[i] < 230) ? -1.0 : 1.0;
                    _swarmBots[i].Opacity = Math.Max(0, 1.0 - p * 1.4);
                    _sbTx[i].X = dir * p * 320.0;
                    _sbTx[i].Y = -Math.Abs(Math.Sin(p * 12.0)) * 20.0;
                    _sbScale[i].ScaleX = dir; // Turned away fleeing!
                    _sbScale[i].ScaleY = 1.0;
                    _sbRot[i].Angle = dir * 18.0;
                }

                // Bomb Bot clings to Target's face & swells faster and faster!
                _bombBot.Opacity = 1;
                _bombWarn.Opacity = ((int)(ft * 14) % 2 == 0) ? 1.0 : 0.25;
                double pulse = 1.0 + p * 0.72 + Math.Sin(ft * (18.0 + p * 35.0)) * 0.14;
                _bombScale.ScaleX = pulse;
                _bombScale.ScaleY = pulse;
                _bombTx.Y = -p * 10.0;

                // Terrified Target trembling!
                SetHeadSprite("head-hysterical.png");
                _headTx.X = Math.Sin(ft * 60.0) * 5.0;
                _headTx.Y = 4.0;
                _headRot.Angle = Math.Sin(ft * 60.0) * 4.0;
            }
            else if (ft < 1.90)
            {
                // BOOM!! DETONATION + Clawd MUSHROOM CLOUD!
                for (int i = 0; i < 9; i++) _swarmBots[i].Opacity = 0;
                _bombBot.Opacity = 0;
                _bombWarn.Opacity = 0;
                _hp = 0;

                double bt = (ft - 1.15) / 0.75;
                // Intense 1-frame-style impact flash at start of blast!
                if (bt < 0.14)
                {
                    _flashRect.Fill = (bt < 0.07) ? Brushes.White : new SolidColorBrush(Color.FromRgb(253, 224, 71));
                    _flashRect.Opacity = 0.92;
                }
                else _flashRect.Opacity = 0;

                // Violent explosion earthquake
                double mag = (1.0 - bt) * 18.0;
                _shakeTx.X = (_rng.NextDouble() * 2.0 - 1.0) * mag;
                _shakeTx.Y = (_rng.NextDouble() * 2.0 - 1.0) * mag;

                // Mushroom cloud erupts!
                _mushroomCloud.Opacity = (bt < 0.72) ? 1.0 : Math.Max(0, (1.0 - bt) / 0.28);
                double ms = (bt < 0.25) ? (0.2 + (bt / 0.25) * 0.95) : (1.15 + (bt - 0.25) * 0.18);
                _mushScale.ScaleX = ms;
                _mushScale.ScaleY = ms;

                SetHeadSprite("head-blackeye.png");
                _charredTint.Opacity = 0.95;
                _headTx.X = -6; _headTx.Y = 10; _headRot.Angle = -12;
            }
            else
            {
                // Smoke clears -> Charred Black-Eye Target smoking + K.O.!! + Orbiting Clawd Stars!
                _mushroomCloud.Opacity = 0;
                _flashRect.Opacity = 0;
                _hp = 0;
                SetHeadSprite("head-blackeye.png");
                _charredTint.Opacity = 0.95;
                _headTx.X = -6 + Math.Sin(ft * 4.0) * 3.0;
                _headTx.Y = 10;
                _headRot.Angle = -12 + Math.Sin(ft * 4.0) * 4.0;

                double kt = (ft - 1.90) / 1.50;
                _smokeTxt.Opacity = Math.Max(0, 0.95 - kt * 0.35);
                Canvas.SetTop(_smokeTxt, 44.0 - kt * 24.0);

                // K.O.!! Emblem & Slash
                _koText.Opacity = (kt < 0.85) ? 1.0 : (1.0 - kt) / 0.15;
                double ks = (kt < 0.12) ? (2.2 - (kt / 0.12) * 1.2) : 1.02;
                _koScale.ScaleX = ks; _koScale.ScaleY = ks;
                _koSlash.Opacity = (kt < 0.28) ? (1.0 - kt / 0.28) : 0;

                // Orbiting Clawd Mini-Stars
                for (int i = 0; i < 3; i++)
                {
                    _orbitStars[i].Opacity = 1.0;
                    _orbitRot[i].Angle = ft * 320.0 + i * 120.0;
                }
            }
        }

        // =====================================================================
        // FINISHER B: 🦶 小机器人飞踢把卷毛大哥踢飞上天变星星! (ft: 0.00 -> 3.40s)
        // =====================================================================
        private void UpdateFinisherFlyingKick(double ft)
        {
            for (int i = 0; i < 9; i++) _swarmBots[i].Opacity = 0;

            if (ft < 0.55)
            {
                // Commander Kicker charges on left -> ROCKETS ACROSS!
                double p = ft / 0.55;
                _kickerBot.Opacity = 1.0;
                SetHeadSprite("head-hysterical.png");
                _headTx.X = Math.Sin(ft * 55.0) * 4.0;
                _headTx.Y = 3.0;

                if (p < 0.65)
                {
                    // Crouched sprint charge on left
                    _kickTx.X = 18.0;
                    _kickTx.Y = 26.0;
                    _kickScale.ScaleX = 1.12; _kickScale.ScaleY = 0.85;
                    _kickRot.Angle = -16.0;
                    _kickTrail.Opacity = 0;
                }
                else
                {
                    // ROCKET FLYING KICK INTO Target'S JAW!!
                    double rp = (p - 0.65) / 0.35;
                    _kickTx.X = 18.0 + rp * 155.0;
                    _kickTx.Y = 26.0 - rp * 34.0;
                    _kickScale.ScaleX = 1.32; _kickScale.ScaleY = 1.32;
                    _kickRot.Angle = -22.0;
                    _kickTrail.Opacity = 0.85;
                }
            }
            else if (ft < 1.35)
            {
                // SMASH!! + Target SPINNING INTO UPPER-RIGHT SKY (Team Rocket Style!)
                double st = (ft - 0.55) / 0.80;
                _hp = 0;
                SetHeadSprite("head-impact-r.png");

                if (st < 0.14)
                {
                    // Hitstop impact flash!
                    _flashRect.Fill = (st < 0.07) ? Brushes.White : new SolidColorBrush(Color.FromRgb(254, 240, 138));
                    _flashRect.Opacity = 0.9;
                    _shakeTx.X = (_rng.NextDouble() * 2.0 - 1.0) * 16.0;
                    _shakeTx.Y = (_rng.NextDouble() * 2.0 - 1.0) * 12.0;
                    _megaStar.Opacity = 1.0;
                    _msScale.ScaleX = 1.3; _msScale.ScaleY = 1.3; _msRot.Angle = st * 400.0;
                    _fireSpark.Opacity = 0.95; _fsScale.ScaleX = 1.35; _fsScale.ScaleY = 1.35;
                    _rigTx.X = 24; _rigTx.Y = -12; _rigRot.Angle = 22;
                }
                else
                {
                    // BLASTING OFF INTO ORBIT!!
                    double fp = (st - 0.14) / 0.86;
                    _flashRect.Opacity = 0;
                    _kickTrail.Opacity = 0;
                    _megaStar.Opacity = Math.Max(0, 1.0 - fp * 2.5);
                    _fireSpark.Opacity = Math.Max(0, 1.0 - fp * 3.0);

                    _rigTx.X = 24.0 + fp * 215.0;
                    _rigTx.Y = -12.0 - fp * 165.0;
                    _rigRot.Angle = 22.0 + fp * 620.0;
                    double sc = Math.Max(0.02, 1.0 - fp * 0.98);
                    _rigScale.ScaleX = sc; _rigScale.ScaleY = sc;
                    _rigRoot.Opacity = (fp < 0.88) ? 1.0 : Math.Max(0, (1.0 - fp) / 0.12);

                    // Kicker lands coolly on left
                    _kickTx.X = 173.0 - fp * 110.0;
                    _kickTx.Y = -8.0 + fp * 54.0;
                    _kickScale.ScaleX = 1.0; _kickScale.ScaleY = 1.0;
                    _kickRot.Angle = 0;
                }
            }
            else if (ft < 2.65)
            {
                // SKY TWINKLE "DING!" + K.O.!! + 5 HAPPY BOTS VICTORY DANCE!
                double vt = (ft - 1.35) / 1.30;
                _rigRoot.Opacity = 0;
                _kickerBot.Opacity = Math.Max(0, 1.0 - vt * 2.5);
                _megaStar.Opacity = 0;
                _fireSpark.Opacity = 0;

                // Upper-right Sky Twinkle Star
                if (vt < 0.55)
                {
                    double tp = vt / 0.55;
                    double ts = Math.Sin(tp * Math.PI) * 1.25;
                    _skyTwinkle.Opacity = 1.0;
                    _twinkleScale.ScaleX = Math.Max(0.05, ts);
                    _twinkleScale.ScaleY = Math.Max(0.05, ts);
                    _twinkleRot.Angle = tp * 180.0;
                    _skyDing.Opacity = (tp > 0.15 && tp < 0.85) ? 1.0 : 0;
                }
                else
                {
                    _skyTwinkle.Opacity = 0;
                    _skyDing.Opacity = 0;
                }

                // K.O.!! Emblem
                _koText.Opacity = (vt < 0.85) ? 1.0 : Math.Max(0, (1.0 - vt) / 0.15);
                double ks = (vt < 0.14) ? (2.2 - (vt / 0.14) * 1.2) : 1.04;
                _koScale.ScaleX = ks; _koScale.ScaleY = ks;
                _koSlash.Opacity = (vt < 0.25) ? (1.0 - vt / 0.25) : 0;

                // 5 Happy Bots bouncing in Victory Dance!
                for (int i = 0; i < 5; i++)
                {
                    _victoryBots[i].Opacity = 1.0;
                    _vbTx[i].Y = -Math.Abs(Math.Sin(ft * 14.0 + i * 0.85)) * 18.0;
                }
            }
            else
            {
                // BRUISED BLACK-EYE Target DROPS BACK FROM SKY "THUD!"
                double dtDrop = (ft - 2.65) / 0.75;
                _koText.Opacity = 0;
                _skyTwinkle.Opacity = 0;
                _skyDing.Opacity = 0;
                for (int i = 0; i < 5; i++) _victoryBots[i].Opacity = 0;

                _rigRoot.Opacity = 1.0;
                _rigRot.Angle = 0;
                SetHeadSprite("head-blackeye.png");
                _headTx.X = -5; _headTx.Y = 8; _headRot.Angle = -10;

                if (dtDrop < 0.32)
                {
                    double p = dtDrop / 0.32;
                    _rigTx.X = 0;
                    _rigTx.Y = -220.0 * (1.0 - p * p);
                    _rigScale.ScaleX = 0.9; _rigScale.ScaleY = 1.15;
                }
                else if (dtDrop < 0.55)
                {
                    double p = (dtDrop - 0.32) / 0.23;
                    double sq = Math.Sin(p * Math.PI);
                    _rigTx.X = 0; _rigTx.Y = sq * 10.0;
                    _rigScale.ScaleX = 1.0 + sq * 0.16;
                    _rigScale.ScaleY = 1.0 - sq * 0.16;
                    _shakeTx.Y = sq * 7.0;
                }
                else
                {
                    _rigTx.X = 0; _rigTx.Y = 0;
                    _rigScale.ScaleX = 1; _rigScale.ScaleY = 1;
                    for (int i = 0; i < 3; i++)
                    {
                        _orbitStars[i].Opacity = 1.0;
                        _orbitRot[i].Angle = ft * 320.0 + i * 120.0;
                    }
                }
            }
        }
    }
}
