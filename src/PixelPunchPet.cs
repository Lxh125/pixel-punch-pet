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

    public partial class PetWindow : Window
    {
        private static readonly FontFamily EditorialSerif = new FontFamily("Georgia, STZhongsong, SimSun, Microsoft YaHei UI, Segoe UI Emoji");
        private static readonly FontFamily PixelUiFont = new FontFamily("Microsoft YaHei UI, Segoe UI Emoji, Consolas");
        private static readonly FontFamily TermMono = new FontFamily("Consolas, Microsoft YaHei UI, Segoe UI Emoji");

        // Base logical canvas size (scaled via ScaleTransform for 75% / 90% / 115%)
        private const double BaseW = 460.0;
        private const double BaseH = 340.0;
        private const double HydrationIntervalSec = 45.0 * 60.0; // 45 minutes active typing

        // Win32 Global Keyboard Hook, DPI Cursor & Monitor Bounds
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const uint MONITOR_DEFAULTTONEAREST = 2;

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

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int left, top, right, bottom; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        // Left-side Virtual Key codes (Esc 0x1B handled separately as mood/boss key)
        private static readonly HashSet<int> LeftKeys = new HashSet<int>
        {
            0x51, 0x57, 0x45, 0x52, 0x54, // Q W E R T
            0x41, 0x53, 0x44, 0x46, 0x47, // A S D F G
            0x5A, 0x58, 0x43, 0x56, 0x42, // Z X C V B
            0x31, 0x32, 0x33, 0x34, 0x35, // 1 2 3 4 5
            0x09, 0x14, 0xA0, 0xC0        // Tab Caps LShift `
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
        private Border _dragFileCard;

        // Gloves + Shadow Clones (Ctrl+C/V) + Flame Aura (S-Rank+)
        private Image _gloveL;
        private TranslateTransform _glTx;
        private RotateTransform _glRot;
        private ScaleTransform _glScale;
        private DropShadowEffect _gloveShadowL;
        private Image _gloveR;
        private TranslateTransform _grTx;
        private RotateTransform _grRot;
        private ScaleTransform _grScale;
        private DropShadowEffect _gloveShadowR;
        private Image _cloneGloveL;
        private TranslateTransform _cglTx;
        private ScaleTransform _cglScale;
        private Image _cloneGloveR;
        private TranslateTransform _cgrTx;
        private ScaleTransform _cgrScale;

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

        // Victory Dance Bots + Orbiting K.O. Pixel Stars + K.O. Banner + Combo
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

        //  Dynamic Rank Badge (Top-Right)
        private Border _rankBadge;
        private ScaleTransform _rankScale;
        private TextBlock _rankLetterTxt;
        private TextBlock _rankTitleTxt;
        private Rectangle _rankBarFill;
        private DropShadowEffect _rankGlow;

        // New Gameplay Overlays: VHS Rewind, White Surrender Flag, Hydration Sign
        private Canvas _vhsOverlay;
        private Rectangle[] _vhsSnow = new Rectangle[14];
        private Rectangle[] _vhsScanlines = new Rectangle[7];
        private Canvas _whiteFlagCanvas;
        private RotateTransform _flagRot;
        private Canvas _hydrationSign;
        private RotateTransform _hydRot;
        private TextBlock _hydBodyTxt;

        // Mood Key Overlays (Esc Stop/Boss-Hide/Halo, Backspace Eraser, Enter Piledriver)
        private Ellipse _angelHalo;
        private TranslateTransform _haloTx;
        private Border _stopBtnBadge;
        private Canvas _gagTape;
        private TranslateTransform _gagTx;
        private RotateTransform _gagRot;
        private Border _bossPeekSign;
        private RotateTransform _peekSignRot;
        private Border _pixelEraser;
        private TranslateTransform _eraserTx;
        private RotateTransform _eraserRot;
        private Image _topGlove;
        private TranslateTransform _topGloveTx;
        private ScaleTransform _topGloveSc;

        // Pooled FX Canvas (Pixel Sparks, Star Shurikens, Floating Texts)
        private Canvas _fxCanvas;
        private class PixelParticle
        {
            public Rectangle Rect;
            public double X, Y, VX, VY, Life, MaxLife, Size;
            public bool Gravity;
            public bool Active;
        }
        private class StarProjectile
        {
            public Image Img;
            public TranslateTransform Tx;
            public RotateTransform Rot;
            public ScaleTransform Sc;
            public double X, Y, VX, VY, Spin, Life, MaxLife;
            public bool Active;
        }
        private class FloatingPopup
        {
            public TextBlock Txt;
            public TranslateTransform Tx;
            public ScaleTransform Sc;
            public double X, Y, VY, Life, MaxLife;
            public bool Active;
        }
        private PixelParticle[] _sparkPool = new PixelParticle[42];
        private StarProjectile[] _starPool = new StarProjectile[24];
        private FloatingPopup[] _popupPool = new FloatingPopup[10];

        // =====================================================================
        // 6 EXCLUSIVE SUPER ART VISUAL CONTAINERS & ELEMENTS
        // =====================================================================
        private Canvas _aiSuperCanvas;


        // AI Super 3: God Cursor + Shift+Del Recycle Bin
        private Canvas _cursorGroup;
        private TranslateTransform _cursorTx;
        private ScaleTransform _cursorSc;
        private Rectangle _marqueeRect;
        private Border _fakeCtxMenu;
        private Border _fakeCtxDelRow;
        private TextBlock _fakeCtxDelTxt;
        private Canvas _recycleBin;
        private TranslateTransform _binTx;
        private RotateTransform _binRot;
        private Rectangle _binLid;
        private RotateTransform _binLidRot;
        private Border _binToast;

        // AI Super 4: /compact Hydraulic Press
        private Border _compactAlarm;
        private TextBlock _compactAlarmTxt;
        private Border _compactCmdBar;
        private TextBlock _compactCmdTxt;
        private Border _pressWallL;
        private TranslateTransform _wallLTx;
        private Border _pressWallR;
        private TranslateTransform _wallRTx;
        private Border _compactResultPill;
        private TextBlock[] _tokenChips = new TextBlock[16];
        private TranslateTransform[] _tokenChipTx = new TranslateTransform[16];
        private double[] _tokenChipVX = new double[16];
        private double[] _tokenChipVY = new double[16];

        // AI Super 5: Temperature = 2.0 Hallucination Glitch
        private Border _tempPanel;
        private TextBlock _tempValTxt;
        private Ellipse _tempKnob;
        private TranslateTransform _tempKnobTx;
        private Image _tempBot;
        private TranslateTransform _tempBotTx;
        private Image _glitchHeadCyan;
        private TranslateTransform _glitchCyanTx;
        private Image _glitchHeadMag;
        private TranslateTransform _glitchMagTx;
        private Rectangle[] _glitchBars = new Rectangle[6];
        private Border[] _hallucBubbles = new Border[4];
        private ScaleTransform[] _hallucSc = new ScaleTransform[4];
        private Border _miniBsod;

        // AI Super 6: Multi-Agent Terminal Nuke
        private Border _maTermBox;
        private TextBlock _maTermTxt;
        private Canvas[] _maAgents = new Canvas[4];
        private TranslateTransform[] _maAgentTx = new TranslateTransform[4];
        private ScaleTransform[] _maAgentSc = new ScaleTransform[4];
        private Ellipse _maTargetRing;
        private RotateTransform _maRingRot;
        private TextBlock[] _maCodeChains = new TextBlock[4];
        private Border[] _maStamps = new Border[5];
        private ScaleTransform[] _maStampSc = new ScaleTransform[5];
        private Border _maBazooka;
        private TranslateTransform _maBazookaTx;
        private Border _maRocket;
        private TranslateTransform _maRocketTx;

        // Bottom Dynamic HUD
        private Rectangle _hpFillRect;
        private Rectangle _hpTrailRect;
        private Rectangle _hpSheenRect;
        private TranslateTransform _sheenTx;
        private Rectangle _powerFillRect;
        private TextBlock _hudStatusTxt;
        private double _hpBarMaxW = 336.0;
        private double _powBarMaxW = 248.0;

        // Gameplay State Machine
        private enum PetState { Idle, Combat, SuperArt }
        private enum SuperArtType
        {
            SwarmBomb = 0,
            SwarmKick = 1,
            RocketSeat = 2,
            FlyerAbduct = 3,
            CursorRecycle = 4,
            CompactPress = 5,
            TempHallucination = 6,
            MultiAgentNuke = 7,
            Skydive = 8,
            QueueSlap = 9
        }

        private PetState _state = PetState.Idle;
        private SuperArtType _currentSuper = SuperArtType.SwarmBomb;
        private int _lastSuperSlot = -1;
        private double _superTimer = 0.0;
        private bool _superBoomFired = false;
        private bool _superKoCounted = false;
        private bool _compactPopped = false;
        private double _timeSinceInput = 10.0;
        private double _idleCycleTimer = 0.0;
        private double _smugTimer = 0.0;
        private double _sheenTimer = 0.0;

        // New Gameplay Timers & Style System
        private double _rewindTimer = 0.0;
        private double _clonePunchTimer = 0.0;
        private double _smugAfterImpactTimer = 0.0;
        private double _surrenderTimer = 0.0;
        private double _surrenderCooldown = 0.0;
        private double _dizzyTimer = 0.0;
        private double _hydrationTimer = 0.0;
        private bool _hydrationQueued = false;
        private double _lastHydrationActiveSec = 0.0;
        private double _flameParticleTimer = 0.0;

        // Mood Key Timers & Buffers (Esc / Backspace / Enter / Hidden Counter)
        private Queue<double> _escTimes = new Queue<double>();
        private Queue<double> _bsTimes = new Queue<double>();
        private double _angelHaloTimer = 0.0;
        private double _escFlashTimer = 0.0;
        private double _counterFlashTimer = 0.0;
        private double _gagTapeTimer = 0.0;
        private double _bossHideTimer = 0.0;
        private double _bossHideGrace = 0.0;
        private double _eraserTimer = 0.0;
        private double _eraserCrumbTimer = 0.0;
        private double _lastBackspaceTime = -99.0;
        private bool _bsCounterReady = false;
        private int _sentenceCharCount = 0;
        private double _lastEnterTime = -99.0;
        private int _piledriverStack = 0;
        private double _piledriverTimer = 0.0;
        private double _piledriverBounceTimer = 0.0;
        private double _topGloveTimer = 0.0;
        private double _promptFlameTimer = 0.0;

        private double _stylePoints = 0.0; // 0..105
        private int _styleRank = 0;        // 0=None, 1=C, 2=B, 3=A, 4=S, 5=SS, 6=SSS
        private double _rankPopTimer = 0.0;
        private Queue<double> _recentKeys = new Queue<double>(); // last 2.5s burst
        private Queue<double> _wpmKeys = new Queue<double>();    // last 60s WPM

        // Pure In-Memory Daily Stats (Zero Disk Writes!)
        private int _todayPunches = 0;
        private int _todayMaxCombo = 0;
        private int _todayKoCount = 0;
        private double _liveWpm = 0.0;
        private double _peakWpm = 0.0;
        private double _activeSeconds = 0.0;

        // Custom Drag, Shake & Edge Bounce Physics
        private bool _isDragging = false;
        private bool _isGliding = false;
        private double _dragOffsetX = 0.0, _dragOffsetY = 0.0;
        private double _lastDragWinX = 0.0, _lastDragWinY = 0.0;
        private double _lastDragTime = 0.0;
        private double _winVX = 0.0, _winVY = 0.0;
        private double _shakeEnergy = 0.0;
        private int _lastDragDir = 0;

        private int _comboCount = 0;
        private double _hp = 100.0;
        private double _hpTrail = 100.0;
        private double _power = 0.0; // 0..100 (auto triggers Super at 100!)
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
        private int _impactDir = 0; // +1 from left, -1 from right, 0 uppercut/both
        private bool _lastImpactHeavy = false;
        private double _headX = 0.0, _headVX = 0.0;
        private double _headAngle = 0.0, _headVAngle = 0.0;
        private double _suitJolt = 0.0;
        private double _shakeMag = 0.0;

        private Stopwatch _clock = new Stopwatch();
        private double _lastTime = 0.0;
        private Random _rng = new Random();
        private bool _isClosing = false;

        // Menu Items
        private MenuItem _statsLine1Item;
        private MenuItem _statsLine2Item;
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
            MouseMove += OnMouseDragMove;
            MouseLeftButtonUp += OnMouseDragEnd;
            LostMouseCapture += OnLostDragCapture;
        }

        private void LoadAssets()
        {
            string[] files = {
                "rig-suit.png", "expr-fawning.png", "expr-happy.png", "expr-laughing.png", "expr-confused.png",
                "head-happy.png", "head-fawning.png", "head-furious.png", "head-surprised.png",
                "head-hysterical.png", "head-blackeye.png", "head-confused.png",
                "head-impact-r.png", "head-impact-l.png", "head-impact-up.png",
                "glove-orange.png", "fx-hitspark.png", "fx-star.png",
                "bot-fighter.png", "bot-happy.png", "bot-kicker.png", "app-icon.png"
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
            if (_imgs.ContainsKey(key))
            {
                img.Source = _imgs[key];
            }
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
            _stageCanvas.ClipToBounds = true;
            _shakeTx = new TranslateTransform(0, 0);
            _stageCanvas.RenderTransform = _shakeTx;
            _rootCanvas.Children.Add(_stageCanvas);

            // Subtle invisible hit-test target over Target + HUD so dragging & right-click feel effortless
            Border hitArea = new Border();
            hitArea.Width = 376;
            hitArea.Height = 290;
            hitArea.Background = new SolidColorBrush(Color.FromArgb(2, 0, 0, 0));
            hitArea.CornerRadius = new CornerRadius(24);
            Canvas.SetLeft(hitArea, 42);
            Canvas.SetTop(hitArea, 44);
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

            // RGB Chromatic Glitch Ghosts (behind real head, used in Temperature 2.0!)
            _glitchHeadCyan = MakeSprite("head-hysterical.png", 176, 207, true);
            _glitchCyanTx = new TranslateTransform(0, 0);
            _glitchHeadCyan.RenderTransform = _glitchCyanTx;
            _glitchHeadCyan.Effect = new DropShadowEffect { Color = Color.FromRgb(0, 240, 255), BlurRadius = 4, ShadowDepth = 0, Opacity = 0.95 };
            _glitchHeadCyan.Opacity = 0;
            _rigRoot.Children.Add(_glitchHeadCyan);

            _glitchHeadMag = MakeSprite("head-confused.png", 176, 207, true);
            _glitchMagTx = new TranslateTransform(0, 0);
            _glitchHeadMag.RenderTransform = _glitchMagTx;
            _glitchHeadMag.Effect = new DropShadowEffect { Color = Color.FromRgb(255, 30, 110), BlurRadius = 4, ShadowDepth = 0, Opacity = 0.95 };
            _glitchHeadMag.Opacity = 0;
            _rigRoot.Children.Add(_glitchHeadMag);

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

            // Subtle charred soot tint after Bomb / Supernova / Nuke K.O.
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

            // Pixel desktop file-icon frame shown during Shift+Del drag so bottom suit edge looks clean & intentional
            _dragFileCard = new Border();
            _dragFileCard.Width = 160;
            _dragFileCard.Height = 194;
            _dragFileCard.CornerRadius = new CornerRadius(14);
            _dragFileCard.Background = new SolidColorBrush(Color.FromArgb(42, 37, 99, 235));
            _dragFileCard.BorderBrush = new SolidColorBrush(Color.FromRgb(96, 165, 250));
            _dragFileCard.BorderThickness = new Thickness(2.5);
            _dragFileCard.Opacity = 0;
            _dragFileCard.IsHitTestVisible = false;
            Border fileNameTag = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(235, 37, 99, 235)),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(8, 2, 8, 2),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 6),
                Child = new TextBlock
                {
                    Text = "target.exe",
                    FontFamily = TermMono,
                    FontWeight = FontWeights.Bold,
                    FontSize = 11.5,
                    Foreground = Brushes.White
                }
            };
            _dragFileCard.Child = fileNameTag;
            Canvas.SetLeft(_dragFileCard, 8);
            Canvas.SetTop(_dragFileCard, 6);
            _rigRoot.Children.Add(_dragFileCard);

            // Pixel 'X' Gag Tape over mouth (inside _rigRoot so it follows head trembling!)
            _gagTape = new Canvas { Width = 44, Height = 26, Opacity = 0, IsHitTestVisible = false, RenderTransformOrigin = new Point(0.5, 0.5) };
            TransformGroup gagTg = new TransformGroup();
            _gagRot = new RotateTransform(0);
            _gagTx = new TranslateTransform(0, 0);
            gagTg.Children.Add(_gagRot);
            gagTg.Children.Add(_gagTx);
            _gagTape.RenderTransform = gagTg;

            Rectangle strip1 = new Rectangle
            {
                Width = 40,
                Height = 10,
                RadiusX = 2,
                RadiusY = 2,
                Fill = new SolidColorBrush(Color.FromRgb(234, 214, 178)),
                Stroke = new SolidColorBrush(Color.FromRgb(74, 52, 32)),
                StrokeThickness = 2,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(22)
            };
            Canvas.SetLeft(strip1, 2);
            Canvas.SetTop(strip1, 8);
            _gagTape.Children.Add(strip1);

            Rectangle strip2 = new Rectangle
            {
                Width = 40,
                Height = 10,
                RadiusX = 2,
                RadiusY = 2,
                Fill = new SolidColorBrush(Color.FromRgb(245, 228, 196)),
                Stroke = new SolidColorBrush(Color.FromRgb(74, 52, 32)),
                StrokeThickness = 2,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(-22)
            };
            Canvas.SetLeft(strip2, 2);
            Canvas.SetTop(strip2, 8);
            _gagTape.Children.Add(strip2);

            Canvas.SetLeft(_gagTape, 66);
            Canvas.SetTop(_gagTape, 114);
            _rigRoot.Children.Add(_gagTape);

            // =================================================================
            // PIXEL ORANGE 16-BIT BOXING GLOVES + SHADOW CLONES
            // =================================================================
            _cloneGloveL = MakeSprite("glove-orange.png", 124, 88, true);
            _cloneGloveL.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup cglTg = new TransformGroup();
            _cglScale = new ScaleTransform(0.85, 0.85);
            _cglTx = new TranslateTransform(0, 0);
            cglTg.Children.Add(_cglScale);
            cglTg.Children.Add(_cglTx);
            _cloneGloveL.RenderTransform = cglTg;
            _cloneGloveL.Effect = new DropShadowEffect { Color = Color.FromRgb(255, 140, 0), BlurRadius = 14, ShadowDepth = 0, Opacity = 0.85 };
            _cloneGloveL.Opacity = 0;
            Canvas.SetLeft(_cloneGloveL, 28);
            Canvas.SetTop(_cloneGloveL, 118);
            _stageCanvas.Children.Add(_cloneGloveL);

            _cloneGloveR = MakeSprite("glove-orange.png", 124, 88, true);
            _cloneGloveR.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup cgrTg = new TransformGroup();
            _cgrScale = new ScaleTransform(-0.85, 0.85);
            _cgrTx = new TranslateTransform(0, 0);
            cgrTg.Children.Add(_cgrScale);
            cgrTg.Children.Add(_cgrTx);
            _cloneGloveR.RenderTransform = cgrTg;
            _cloneGloveR.Effect = new DropShadowEffect { Color = Color.FromRgb(255, 140, 0), BlurRadius = 14, ShadowDepth = 0, Opacity = 0.85 };
            _cloneGloveR.Opacity = 0;
            Canvas.SetLeft(_cloneGloveR, BaseW - 152);
            Canvas.SetTop(_cloneGloveR, 118);
            _stageCanvas.Children.Add(_cloneGloveR);

            _gloveL = MakeSprite("glove-orange.png", 124, 88, true);
            _gloveL.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup glTg = new TransformGroup();
            _glScale = new ScaleTransform(0.75, 0.75);
            _glRot = new RotateTransform(6);
            _glTx = new TranslateTransform(0, 0);
            glTg.Children.Add(_glScale);
            glTg.Children.Add(_glRot);
            glTg.Children.Add(_glTx);
            _gloveL.RenderTransform = glTg;
            _gloveShadowL = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 4, Opacity = 0.65 };
            _gloveL.Effect = _gloveShadowL;
            Canvas.SetLeft(_gloveL, 28);
            Canvas.SetTop(_gloveL, 132);
            _stageCanvas.Children.Add(_gloveL);

            _gloveR = MakeSprite("glove-orange.png", 124, 88, true);
            _gloveR.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup grTg = new TransformGroup();
            _grScale = new ScaleTransform(-0.75, 0.75);
            _grRot = new RotateTransform(-6);
            _grTx = new TranslateTransform(0, 0);
            grTg.Children.Add(_grScale);
            grTg.Children.Add(_grRot);
            grTg.Children.Add(_grTx);
            _gloveR.RenderTransform = grTg;
            _gloveShadowR = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 4, Opacity = 0.65 };
            _gloveR.Effect = _gloveShadowR;
            Canvas.SetLeft(_gloveR, BaseW - 152);
            Canvas.SetTop(_gloveR, 132);
            _stageCanvas.Children.Add(_gloveR);

            // =================================================================
            // 9 FIGHTING PIXEL ROBOTS (SWARM)
            // =================================================================
            for (int i = 0; i < 9; i++)
            {
                double sz = (i == 0 || i == 3 || i == 6) ? 68 : 56;
                Image bot = MakeSprite("bot-fighter.png", sz, sz * 0.85, true);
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
            // IMPACT SPARKS (Pixel Starburst + Fire Spark + Mega Star)
            // =================================================================
            _fireSpark = MakeSprite("fx-hitspark.png", 170, 170, true);
            _fireSpark.RenderTransformOrigin = new Point(0.5, 0.5);
            _fsScale = new ScaleTransform(1, 1);
            _fireSpark.RenderTransform = _fsScale;
            _fireSpark.Opacity = 0;
            Canvas.SetLeft(_fireSpark, (BaseW - 170) / 2.0);
            Canvas.SetTop(_fireSpark, 56);
            _stageCanvas.Children.Add(_fireSpark);

            _starSparkL = MakeSprite("fx-star.png", 84, 84, false);
            _starSparkL.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup sslTg = new TransformGroup();
            _ssLScale = new ScaleTransform(0.3, 0.3);
            _ssLRot = new RotateTransform(0);
            sslTg.Children.Add(_ssLScale);
            sslTg.Children.Add(_ssLRot);
            _starSparkL.RenderTransform = sslTg;
            _starSparkL.Opacity = 0;
            Canvas.SetLeft(_starSparkL, 136);
            Canvas.SetTop(_starSparkL, 94);
            _stageCanvas.Children.Add(_starSparkL);

            _starSparkR = MakeSprite("fx-star.png", 84, 84, false);
            _starSparkR.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup ssrTg = new TransformGroup();
            _ssRScale = new ScaleTransform(0.3, 0.3);
            _ssRRot = new RotateTransform(0);
            ssrTg.Children.Add(_ssRScale);
            ssrTg.Children.Add(_ssRRot);
            _starSparkR.RenderTransform = ssrTg;
            _starSparkR.Opacity = 0;
            Canvas.SetLeft(_starSparkR, 240);
            Canvas.SetTop(_starSparkR, 94);
            _stageCanvas.Children.Add(_starSparkR);

            _megaStar = MakeSprite("fx-star.png", 164, 164, false);
            _megaStar.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup msTg = new TransformGroup();
            _msScale = new ScaleTransform(0.2, 0.2);
            _msRot = new RotateTransform(0);
            msTg.Children.Add(_msScale);
            msTg.Children.Add(_msRot);
            _megaStar.RenderTransform = msTg;
            _megaStar.Opacity = 0;
            Canvas.SetLeft(_megaStar, (BaseW - 164) / 2.0);
            Canvas.SetTop(_megaStar, 56);
            _stageCanvas.Children.Add(_megaStar);

            // =================================================================
            // FINISHER 1 & 2 (CLASSIC SWARM)
            // =================================================================
            _bombBot = MakeSprite("bot-fighter.png", 86, 74, true);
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
            _smokeTxt.FontFamily = TermMono;
            _smokeTxt.FontWeight = FontWeights.Black;
            _smokeTxt.FontSize = 22;
            _smokeTxt.Foreground = new SolidColorBrush(Color.FromArgb(215, 214, 211, 209));
            _smokeTxt.Opacity = 0;
            _smokeTxt.IsHitTestVisible = false;
            Canvas.SetLeft(_smokeTxt, (BaseW - 92) / 2.0);
            Canvas.SetTop(_smokeTxt, 38);
            _stageCanvas.Children.Add(_smokeTxt);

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

            _kickerBot = MakeSprite("bot-kicker.png", 118, 86, true);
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

            _skyTwinkle = MakeSprite("fx-star.png", 76, 76, false);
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
            // AI SUPER ARTS OVERLAY CANVAS
            // =================================================================
            BuildAiSuperCanvas();

            // =================================================================
            // ORBITING K.O. PIXEL STARS + 5 VICTORY DANCE BOTS
            // =================================================================
            double[] ox = { 174, 218, 262 };
            for (int i = 0; i < 3; i++)
            {
                Image st = MakeSprite("fx-star.png", 24, 24, false);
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
                Image vb = MakeSprite("bot-happy.png", vsz, vsz * 0.85, true);
                _vbTx[i] = new TranslateTransform(0, 0);
                vb.RenderTransform = _vbTx[i];
                vb.Opacity = 0;
                Canvas.SetLeft(vb, vx[i]);
                Canvas.SetTop(vb, 214 + (i == 2 ? -6 : 0));
                _victoryBots[i] = vb;
                _stageCanvas.Children.Add(vb);
            }

            // =================================================================
            // NEW GAMEPLAY OVERLAYS: WHITE FLAG, HYDRATION SIGN, VHS REWIND, POOLED FX
            // =================================================================
            BuildWhiteFlag();
            BuildHydrationSign();
            BuildMoodKeyOverlays();
            BuildVhsOverlay();
            BuildFxPools();

            // =================================================================
            // SWARM COMMAND PILL + DIAGONAL CUT-IN + COMBO + RANK + K.O.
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
                FontFamily = TermMono,
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138))
            };
            _cmdPill.Opacity = 0;
            _cmdPill.IsHitTestVisible = false;
            Canvas.SetLeft(_cmdPill, (BaseW - 262) / 2.0);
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
                FontSize = 28,
                FontStyle = FontStyles.Italic,
                Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138)),
                Effect = new DropShadowEffect { Color = Color.FromRgb(124, 45, 18), BlurRadius = 2, ShadowDepth = 3 }
            };
            _comboSubTxt = new TextBlock
            {
                Text = "AI SPARK COUNTER",
                FontFamily = EditorialSerif,
                FontWeight = FontWeights.Bold,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(Color.FromRgb(253, 186, 116)),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 2, ShadowDepth = 1 }
            };
            _comboPanel.Children.Add(_comboNumTxt);
            _comboPanel.Children.Add(_comboSubTxt);
            Canvas.SetLeft(_comboPanel, 16);
            Canvas.SetTop(_comboPanel, 20);
            _stageCanvas.Children.Add(_comboPanel);

            BuildRankBadge();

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
            // BOTTOM PIXEL DYNAMIC HP + SWARM GAUGE
            // =================================================================
            BuildBottomHud();

            _stageCanvas.Children.Add(film);
            Content = _rootCanvas;
        }

        #region UI Builders (Gameplay Overlays & AI SUPER ARTS)

        private void BuildRankBadge()
        {
            _rankBadge = new Border();
            _rankBadge.Width = 112;
            _rankBadge.Background = new SolidColorBrush(Color.FromArgb(215, 18, 14, 13));
            _rankBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(217, 119, 87));
            _rankBadge.BorderThickness = new Thickness(2);
            _rankBadge.CornerRadius = new CornerRadius(8);
            _rankBadge.Padding = new Thickness(8, 3, 8, 5);
            _rankBadge.RenderTransformOrigin = new Point(0.5, 0.5);
            _rankScale = new ScaleTransform(1, 1);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(_rankScale);
            tg.Children.Add(new SkewTransform(-8, 0));
            _rankBadge.RenderTransform = tg;
            _rankGlow = new DropShadowEffect { Color = Color.FromRgb(249, 115, 22), BlurRadius = 10, ShadowDepth = 2, Opacity = 0.85 };
            _rankBadge.Effect = _rankGlow;
            _rankBadge.Opacity = 0;
            _rankBadge.IsHitTestVisible = false;

            StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            _rankLetterTxt = new TextBlock
            {
                Text = "S",
                FontFamily = EditorialSerif,
                FontWeight = FontWeights.Black,
                FontStyle = FontStyles.Italic,
                FontSize = 30,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = new SolidColorBrush(Color.FromRgb(251, 146, 60)),
                Margin = new Thickness(0, -4, 0, -2)
            };
            _rankTitleTxt = new TextBlock
            {
                Text = "SAVAGE!",
                FontFamily = PixelUiFont,
                FontWeight = FontWeights.Bold,
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138))
            };
            Border barBg = new Border
            {
                Width = 86,
                Height = 4,
                Margin = new Thickness(0, 3, 0, 0),
                Background = new SolidColorBrush(Color.FromRgb(45, 38, 35)),
                CornerRadius = new CornerRadius(2),
                ClipToBounds = true
            };
            _rankBarFill = new Rectangle
            {
                Width = 40,
                Height = 4,
                HorizontalAlignment = HorizontalAlignment.Left,
                Fill = new SolidColorBrush(Color.FromRgb(251, 146, 60))
            };
            barBg.Child = _rankBarFill;

            sp.Children.Add(_rankLetterTxt);
            sp.Children.Add(_rankTitleTxt);
            sp.Children.Add(barBg);
            _rankBadge.Child = sp;

            Canvas.SetLeft(_rankBadge, BaseW - 128);
            Canvas.SetTop(_rankBadge, 14);
            _stageCanvas.Children.Add(_rankBadge);
        }

        private void BuildWhiteFlag()
        {
            _whiteFlagCanvas = new Canvas();
            _whiteFlagCanvas.Width = 96;
            _whiteFlagCanvas.Height = 96;
            _whiteFlagCanvas.IsHitTestVisible = false;
            _whiteFlagCanvas.Opacity = 0;
            _whiteFlagCanvas.RenderTransformOrigin = new Point(0.15, 0.9);
            _flagRot = new RotateTransform(0);
            _whiteFlagCanvas.RenderTransform = _flagRot;

            // Pixel wooden pole
            Rectangle pole = new Rectangle
            {
                Width = 5,
                Height = 82,
                Fill = new SolidColorBrush(Color.FromRgb(180, 128, 72)),
                Stroke = new SolidColorBrush(Color.FromRgb(30, 20, 14)),
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(pole, 12);
            Canvas.SetTop(pole, 10);
            _whiteFlagCanvas.Children.Add(pole);

            // White cloth flag with pixel border
            Border cloth = new Border
            {
                Width = 74,
                Height = 44,
                Background = new SolidColorBrush(Color.FromRgb(250, 250, 249)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(28, 25, 23)),
                BorderThickness = new Thickness(2.5),
                CornerRadius = new CornerRadius(2),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 6, ShadowDepth = 2, Opacity = 0.5 }
            };
            StackPanel sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = "🏳️ 投降!",
                FontFamily = PixelUiFont,
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(220, 38, 38)),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            sp.Children.Add(new TextBlock
            {
                Text = "别敲了大哥",
                FontFamily = PixelUiFont,
                FontWeight = FontWeights.Bold,
                FontSize = 9.5,
                Foreground = new SolidColorBrush(Color.FromRgb(68, 64, 60)),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            cloth.Child = sp;
            Canvas.SetLeft(cloth, 16);
            Canvas.SetTop(cloth, 12);
            _whiteFlagCanvas.Children.Add(cloth);

            Canvas.SetLeft(_whiteFlagCanvas, 294);
            Canvas.SetTop(_whiteFlagCanvas, 84);
            _stageCanvas.Children.Add(_whiteFlagCanvas);
        }

        private void BuildHydrationSign()
        {
            _hydrationSign = new Canvas();
            _hydrationSign.Width = 258;
            _hydrationSign.Height = 96;
            _hydrationSign.IsHitTestVisible = false;
            _hydrationSign.Opacity = 0;
            _hydrationSign.RenderTransformOrigin = new Point(0.5, 0.95);
            _hydRot = new RotateTransform(0);
            _hydrationSign.RenderTransform = _hydRot;

            // Wooden stick handle
            Rectangle stick = new Rectangle
            {
                Width = 10,
                Height = 32,
                Fill = new SolidColorBrush(Color.FromRgb(146, 92, 46)),
                Stroke = new SolidColorBrush(Color.FromRgb(38, 22, 12)),
                StrokeThickness = 2
            };
            Canvas.SetLeft(stick, 124);
            Canvas.SetTop(stick, 64);
            _hydrationSign.Children.Add(stick);

            // Pixel wooden sign board
            Border board = new Border
            {
                Width = 254,
                Height = 66,
                Background = new LinearGradientBrush(Color.FromRgb(234, 189, 130), Color.FromRgb(198, 141, 79), 90),
                BorderBrush = new SolidColorBrush(Color.FromRgb(74, 42, 18)),
                BorderThickness = new Thickness(3.5),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(10, 6, 10, 6),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 3, Opacity = 0.7 }
            };

            StackPanel sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = "🥤 久坐喝水求饶牌",
                FontFamily = PixelUiFont,
                FontWeight = FontWeights.Black,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(124, 45, 18)),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            _hydBodyTxt = new TextBlock
            {
                Text = "大哥歇会儿吧，已连敲 45 分钟，喝口水去~",
                FontFamily = PixelUiFont,
                FontWeight = FontWeights.Bold,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(28, 25, 23)),
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 3, 0, 0)
            };
            sp.Children.Add(_hydBodyTxt);
            board.Child = sp;
            Canvas.SetLeft(board, 2);
            Canvas.SetTop(board, 2);
            _hydrationSign.Children.Add(board);

            Canvas.SetLeft(_hydrationSign, (BaseW - 258) / 2.0);
            Canvas.SetTop(_hydrationSign, 18);
            _stageCanvas.Children.Add(_hydrationSign);
        }

        private void BuildMoodKeyOverlays()
        {
            // 1. Golden Angel Halo (Esc during Super -> emergency stop innocent mode!)
            _angelHalo = new Ellipse
            {
                Width = 76,
                Height = 18,
                Stroke = new SolidColorBrush(Color.FromRgb(253, 224, 71)),
                StrokeThickness = 4.5,
                Fill = new SolidColorBrush(Color.FromArgb(45, 254, 240, 138)),
                Effect = new DropShadowEffect { Color = Color.FromRgb(250, 204, 21), BlurRadius = 12, ShadowDepth = 0, Opacity = 0.95 },
                Opacity = 0,
                IsHitTestVisible = false
            };
            _haloTx = new TranslateTransform(0, 0);
            _angelHalo.RenderTransform = _haloTx;
            Canvas.SetLeft(_angelHalo, (BaseW - 76) / 2.0);
            Canvas.SetTop(_angelHalo, 42);
            _stageCanvas.Children.Add(_angelHalo);

            // 2. Pixel Red '■ STOP' Button (Single Esc)
            _stopBtnBadge = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(220, 38, 38)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(254, 226, 226)),
                BorderThickness = new Thickness(2.5),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(10, 3, 10, 3),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 8, ShadowDepth = 3, Opacity = 0.7 },
                Opacity = 0,
                IsHitTestVisible = false
            };
            StackPanel stopSp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            stopSp.Children.Add(new Rectangle
            {
                Width = 10,
                Height = 10,
                Fill = Brushes.White,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            stopSp.Children.Add(new TextBlock
            {
                Text = "STOP",
                FontFamily = TermMono,
                FontWeight = FontWeights.Black,
                FontSize = 13,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center
            });
            _stopBtnBadge.Child = stopSp;
            Canvas.SetLeft(_stopBtnBadge, (BaseW - 86) / 2.0);
            Canvas.SetTop(_stopBtnBadge, 24);
            _stageCanvas.Children.Add(_stopBtnBadge);

            // 3. Boss-Hide Mini Peek Sign (Esc x3)
            _bossPeekSign = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(254, 249, 231)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(120, 72, 34)),
                BorderThickness = new Thickness(2.5),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(8, 4, 8, 4),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 6, ShadowDepth = 2, Opacity = 0.6 },
                Opacity = 0,
                IsHitTestVisible = false,
                RenderTransformOrigin = new Point(0.1, 0.9),
                Child = new TextBlock
                {
                    Text = "「不敢乱输出了…」",
                    FontFamily = PixelUiFont,
                    FontWeight = FontWeights.Bold,
                    FontSize = 11.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(41, 37, 36))
                }
            };
            _peekSignRot = new RotateTransform(0);
            _bossPeekSign.RenderTransform = _peekSignRot;
            Canvas.SetLeft(_bossPeekSign, 286);
            Canvas.SetTop(_bossPeekSign, 214);
            _stageCanvas.Children.Add(_bossPeekSign);

            // 4. Chunky Pink & Blue Pixel Eraser (Backspace x5)
            _pixelEraser = new Border
            {
                Width = 66,
                Height = 40,
                CornerRadius = new CornerRadius(5),
                BorderBrush = new SolidColorBrush(Color.FromRgb(30, 27, 24)),
                BorderThickness = new Thickness(3),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 8, ShadowDepth = 3, Opacity = 0.65 },
                Opacity = 0,
                IsHitTestVisible = false,
                RenderTransformOrigin = new Point(0.5, 0.5)
            };
            Grid erGrid = new Grid();
            erGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
            erGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
            Border pinkHalf = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(244, 114, 182)),
                CornerRadius = new CornerRadius(2, 0, 0, 2)
            };
            Grid.SetColumn(pinkHalf, 0);
            erGrid.Children.Add(pinkHalf);
            Border blueHalf = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(2, 0, 0, 0),
                CornerRadius = new CornerRadius(0, 2, 2, 0),
                Child = new TextBlock
                {
                    Text = "DEL",
                    FontFamily = TermMono,
                    FontWeight = FontWeights.Black,
                    FontSize = 9.5,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            Grid.SetColumn(blueHalf, 1);
            erGrid.Children.Add(blueHalf);
            _pixelEraser.Child = erGrid;

            TransformGroup erTg = new TransformGroup();
            _eraserRot = new RotateTransform(-16);
            _eraserTx = new TranslateTransform(0, 0);
            erTg.Children.Add(_eraserRot);
            erTg.Children.Add(_eraserTx);
            _pixelEraser.RenderTransform = erTg;
            Canvas.SetLeft(_pixelEraser, (BaseW - 66) / 2.0);
            Canvas.SetTop(_pixelEraser, 112);
            _stageCanvas.Children.Add(_pixelEraser);

            // 5. Overhead Vertical Piledriver Boxing Glove (Rapid Enter x2+)
            _topGlove = MakeSprite("glove-orange.png", 112, 80, true);
            _topGlove.RenderTransformOrigin = new Point(0.5, 0.5);
            TransformGroup tgTop = new TransformGroup();
            _topGloveSc = new ScaleTransform(0.95, 0.95);
            tgTop.Children.Add(_topGloveSc);
            tgTop.Children.Add(new RotateTransform(90));
            _topGloveTx = new TranslateTransform(0, -90);
            tgTop.Children.Add(_topGloveTx);
            _topGlove.RenderTransform = tgTop;
            _topGlove.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 4, Opacity = 0.7 };
            _topGlove.Opacity = 0;
            Canvas.SetLeft(_topGlove, (BaseW - 112) / 2.0);
            Canvas.SetTop(_topGlove, 48);
            _stageCanvas.Children.Add(_topGlove);
        }

        private void BuildVhsOverlay()
        {
            _vhsOverlay = new Canvas();
            _vhsOverlay.Width = BaseW;
            _vhsOverlay.Height = BaseH;
            _vhsOverlay.IsHitTestVisible = false;
            _vhsOverlay.Opacity = 0;

            Rectangle tint = new Rectangle
            {
                Width = BaseW,
                Height = BaseH,
                Fill = new SolidColorBrush(Color.FromArgb(65, 30, 64, 175))
            };
            _vhsOverlay.Children.Add(tint);

            for (int i = 0; i < _vhsScanlines.Length; i++)
            {
                Rectangle sl = new Rectangle
                {
                    Width = BaseW,
                    Height = 3,
                    Fill = new SolidColorBrush(Color.FromArgb(120, 147, 197, 253))
                };
                Canvas.SetTop(sl, i * 48);
                _vhsScanlines[i] = sl;
                _vhsOverlay.Children.Add(sl);
            }

            for (int i = 0; i < _vhsSnow.Length; i++)
            {
                Rectangle sn = new Rectangle
                {
                    Width = 14,
                    Height = 4,
                    Fill = new SolidColorBrush(Color.FromArgb(200, 224, 242, 254))
                };
                _vhsSnow[i] = sn;
                _vhsOverlay.Children.Add(sn);
            }

            Border badge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(225, 15, 23, 42)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(96, 165, 250)),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(8, 2, 8, 2),
                Child = new TextBlock
                {
                    Text = "◄◄ REWIND · CTRL+Z",
                    FontFamily = TermMono,
                    FontWeight = FontWeights.Bold,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253))
                }
            };
            Canvas.SetLeft(badge, 18);
            Canvas.SetTop(badge, 232);
            _vhsOverlay.Children.Add(badge);

            _stageCanvas.Children.Add(_vhsOverlay);
        }

        private void BuildFxPools()
        {
            _fxCanvas = new Canvas();
            _fxCanvas.Width = BaseW;
            _fxCanvas.Height = BaseH;
            _fxCanvas.IsHitTestVisible = false;

            for (int i = 0; i < _sparkPool.Length; i++)
            {
                Rectangle r = new Rectangle { Width = 6, Height = 6, Fill = Brushes.Orange, Opacity = 0, IsHitTestVisible = false };
                _fxCanvas.Children.Add(r);
                _sparkPool[i] = new PixelParticle { Rect = r, Active = false };
            }

            for (int i = 0; i < _starPool.Length; i++)
            {
                Image st = MakeSprite("fx-star.png", 26, 26, false);
                st.RenderTransformOrigin = new Point(0.5, 0.5);
                TransformGroup tg = new TransformGroup();
                ScaleTransform sc = new ScaleTransform(1, 1);
                RotateTransform rot = new RotateTransform(0);
                TranslateTransform tx = new TranslateTransform(0, 0);
                tg.Children.Add(sc);
                tg.Children.Add(rot);
                tg.Children.Add(tx);
                st.RenderTransform = tg;
                st.Opacity = 0;
                _fxCanvas.Children.Add(st);
                _starPool[i] = new StarProjectile { Img = st, Tx = tx, Rot = rot, Sc = sc, Active = false };
            }

            for (int i = 0; i < _popupPool.Length; i++)
            {
                TextBlock tb = new TextBlock
                {
                    Text = "CRIT!",
                    Width = 340,
                    TextAlignment = TextAlignment.Center,
                    FontFamily = EditorialSerif,
                    FontWeight = FontWeights.Black,
                    FontStyle = FontStyles.Italic,
                    FontSize = 22,
                    Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138)),
                    Effect = new DropShadowEffect { Color = Color.FromRgb(28, 25, 23), BlurRadius = 3, ShadowDepth = 2.5 },
                    Opacity = 0,
                    IsHitTestVisible = false,
                    RenderTransformOrigin = new Point(0.5, 0.5)
                };
                TransformGroup tg = new TransformGroup();
                ScaleTransform sc = new ScaleTransform(1, 1);
                TranslateTransform tx = new TranslateTransform(0, 0);
                tg.Children.Add(sc);
                tg.Children.Add(tx);
                tb.RenderTransform = tg;
                _fxCanvas.Children.Add(tb);
                _popupPool[i] = new FloatingPopup { Txt = tb, Tx = tx, Sc = sc, Active = false };
            }

            _stageCanvas.Children.Add(_fxCanvas);
        }

        private void BuildAiSuperCanvas()
        {
            _aiSuperCanvas = new Canvas();
            _aiSuperCanvas.Width = BaseW;
            _aiSuperCanvas.Height = BaseH;
            _aiSuperCanvas.IsHitTestVisible = false;

            // --- AI SUPER 3: GOD CURSOR + SHIFT+DEL RECYCLE BIN ---
            _marqueeRect = new Rectangle
            {
                Width = 10,
                Height = 10,
                Fill = new SolidColorBrush(Color.FromArgb(52, 59, 130, 246)),
                Stroke = new SolidColorBrush(Color.FromRgb(96, 165, 250)),
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 4, 3 },
                Opacity = 0
            };
            Canvas.SetLeft(_marqueeRect, 134);
            Canvas.SetTop(_marqueeRect, 54);
            _aiSuperCanvas.Children.Add(_marqueeRect);

            _fakeCtxMenu = new Border
            {
                Width = 164,
                Background = new SolidColorBrush(Color.FromRgb(244, 244, 245)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(63, 63, 70)),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(3),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 8, ShadowDepth = 3, Opacity = 0.6 },
                Opacity = 0
            };
            StackPanel cmsp = new StackPanel();
            cmsp.Children.Add(new TextBlock { Text = "  打开 (Open)", FontFamily = PixelUiFont, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(63, 63, 70)), Margin = new Thickness(2, 2, 2, 2) });
            cmsp.Children.Add(new TextBlock { Text = "  重命名 (Rename)", FontFamily = PixelUiFont, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(63, 63, 70)), Margin = new Thickness(2, 2, 2, 2) });
            _fakeCtxDelRow = new Border { Background = Brushes.Transparent, CornerRadius = new CornerRadius(2), Padding = new Thickness(3, 3, 3, 3) };
            _fakeCtxDelTxt = new TextBlock { Text = "🗑 永久删除 (Shift+Del)", FontFamily = PixelUiFont, FontWeight = FontWeights.Bold, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(185, 28, 28)) };
            _fakeCtxDelRow.Child = _fakeCtxDelTxt;
            cmsp.Children.Add(_fakeCtxDelRow);
            _fakeCtxMenu.Child = cmsp;
            Canvas.SetLeft(_fakeCtxMenu, 250);
            Canvas.SetTop(_fakeCtxMenu, 108);
            _aiSuperCanvas.Children.Add(_fakeCtxMenu);

            _recycleBin = new Canvas { Width = 92, Height = 96, Opacity = 0, RenderTransformOrigin = new Point(0.5, 0.7) };
            TransformGroup btg = new TransformGroup();
            _binRot = new RotateTransform(0);
            _binTx = new TranslateTransform(0, 0);
            btg.Children.Add(_binRot);
            btg.Children.Add(_binTx);
            _recycleBin.RenderTransform = btg;

            Border binBody = new Border
            {
                Width = 68,
                Height = 68,
                Background = new LinearGradientBrush(Color.FromRgb(203, 213, 225), Color.FromRgb(100, 116, 139), 0),
                BorderBrush = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                BorderThickness = new Thickness(3),
                CornerRadius = new CornerRadius(4, 4, 10, 10),
                Child = new TextBlock
                {
                    Text = "♻",
                    FontFamily = PixelUiFont,
                    FontWeight = FontWeights.Black,
                    FontSize = 30,
                    Foreground = new SolidColorBrush(Color.FromRgb(22, 163, 74)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            Canvas.SetLeft(binBody, 12);
            Canvas.SetTop(binBody, 22);
            _recycleBin.Children.Add(binBody);

            _binLid = new Rectangle
            {
                Width = 76,
                Height = 12,
                RadiusX = 3,
                RadiusY = 3,
                Fill = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                Stroke = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                StrokeThickness = 2.8,
                RenderTransformOrigin = new Point(0.95, 0.85)
            };
            _binLidRot = new RotateTransform(0);
            _binLid.RenderTransform = _binLidRot;
            Canvas.SetLeft(_binLid, 8);
            Canvas.SetTop(_binLid, 14);
            _recycleBin.Children.Add(_binLid);
            Canvas.SetLeft(_recycleBin, 344);
            Canvas.SetTop(_recycleBin, 160);
            _aiSuperCanvas.Children.Add(_recycleBin);

            _binToast = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(240, 15, 23, 42)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(74, 222, 128)),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(12, 4, 12, 4),
                Opacity = 0,
                Child = new TextBlock
                {
                    Text = "🗑️ 已清空 1 个烦人对象",
                    FontFamily = PixelUiFont,
                    FontWeight = FontWeights.Bold,
                    FontSize = 13,
                    Foreground = new SolidColorBrush(Color.FromRgb(134, 239, 172))
                }
            };
            Canvas.SetLeft(_binToast, (BaseW - 196) / 2.0);
            Canvas.SetTop(_binToast, 22);
            _aiSuperCanvas.Children.Add(_binToast);

            // Giant Pixel Windows Cursor
            _cursorGroup = new Canvas { Width = 44, Height = 54, Opacity = 0, RenderTransformOrigin = new Point(0, 0) };
            TransformGroup ctg = new TransformGroup();
            _cursorSc = new ScaleTransform(1, 1);
            _cursorTx = new TranslateTransform(0, 0);
            ctg.Children.Add(_cursorSc);
            ctg.Children.Add(_cursorTx);
            _cursorGroup.RenderTransform = ctg;
            Polygon cursorPoly = new Polygon
            {
                Points = new PointCollection
                {
                    new Point(0, 0), new Point(0, 38), new Point(10, 29),
                    new Point(17, 45), new Point(24, 42), new Point(17, 26),
                    new Point(29, 26)
                },
                Fill = Brushes.White,
                Stroke = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                StrokeThickness = 3,
                StrokeLineJoin = PenLineJoin.Miter,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 6, ShadowDepth = 3, Opacity = 0.65 }
            };
            _cursorGroup.Children.Add(cursorPoly);
            _aiSuperCanvas.Children.Add(_cursorGroup);

            // --- AI SUPER 4: /compact HYDRAULIC PRESS ---
            _compactAlarm = new Border
            {
                Width = 342,
                Background = new SolidColorBrush(Color.FromArgb(242, 127, 29, 29)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(253, 224, 71)),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 8, 3),
                Opacity = 0
            };
            _compactAlarmTxt = new TextBlock
            {
                Text = "⚠ CONTEXT: 199,998 / 200,000 (99.9%)",
                FontFamily = TermMono,
                FontWeight = FontWeights.Black,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138)),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _compactAlarm.Child = _compactAlarmTxt;
            Canvas.SetLeft(_compactAlarm, (BaseW - 342) / 2.0);
            Canvas.SetTop(_compactAlarm, 12);
            _aiSuperCanvas.Children.Add(_compactAlarm);

            _compactCmdBar = new Border
            {
                Width = 248,
                Background = new SolidColorBrush(Color.FromArgb(238, 12, 16, 14)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(74, 222, 128)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(8, 2, 8, 2),
                Opacity = 0
            };
            _compactCmdTxt = new TextBlock
            {
                Text = "> /compact --aggressive",
                FontFamily = TermMono,
                FontWeight = FontWeights.Bold,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128))
            };
            _compactCmdBar.Child = _compactCmdTxt;
            Canvas.SetLeft(_compactCmdBar, (BaseW - 248) / 2.0);
            Canvas.SetTop(_compactCmdBar, 40);
            _aiSuperCanvas.Children.Add(_compactCmdBar);

            _pressWallL = BuildHydraulicWall(true);
            _wallLTx = new TranslateTransform(-160, 0);
            _pressWallL.RenderTransform = _wallLTx;
            Canvas.SetLeft(_pressWallL, 0);
            Canvas.SetTop(_pressWallL, 66);
            _aiSuperCanvas.Children.Add(_pressWallL);

            _pressWallR = BuildHydraulicWall(false);
            _wallRTx = new TranslateTransform(160, 0);
            _pressWallR.RenderTransform = _wallRTx;
            Canvas.SetLeft(_pressWallR, BaseW - 118);
            Canvas.SetTop(_pressWallR, 66);
            _aiSuperCanvas.Children.Add(_pressWallR);

            string[] tokLabels = { "tok", "0xF", "{}", "[]", "4k", "16k", "ctx", "mem", "kv", "attn", "pad", "eos", "bos", "vec", "dim", "seq" };
            for (int i = 0; i < _tokenChips.Length; i++)
            {
                TextBlock tc = new TextBlock
                {
                    Text = tokLabels[i % tokLabels.Length],
                    FontFamily = TermMono,
                    FontWeight = FontWeights.Black,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128)),
                    Effect = new DropShadowEffect { Color = Color.FromRgb(22, 163, 74), BlurRadius = 6, ShadowDepth = 0 },
                    Opacity = 0
                };
                _tokenChipTx[i] = new TranslateTransform(0, 0);
                tc.RenderTransform = _tokenChipTx[i];
                Canvas.SetLeft(tc, 222);
                Canvas.SetTop(tc, 140);
                _tokenChips[i] = tc;
                _aiSuperCanvas.Children.Add(tc);
            }

            _compactResultPill = new Border
            {
                Width = 282,
                Background = new SolidColorBrush(Color.FromArgb(242, 12, 24, 18)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(74, 222, 128)),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(10, 4, 10, 4),
                Opacity = 0,
                Child = new TextBlock
                {
                    Text = "✓ Compacted: 200k → 1.2k (99.4%)",
                    FontFamily = TermMono,
                    FontWeight = FontWeights.Bold,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(134, 239, 172)),
                    HorizontalAlignment = HorizontalAlignment.Center
                }
            };
            Canvas.SetLeft(_compactResultPill, (BaseW - 282) / 2.0);
            Canvas.SetTop(_compactResultPill, 18);
            _aiSuperCanvas.Children.Add(_compactResultPill);

            // --- AI SUPER 5: TEMPERATURE 2.0 HALLUCINATION GLITCH ---
            _tempPanel = new Border
            {
                Width = 310,
                Height = 46,
                Background = new SolidColorBrush(Color.FromArgb(238, 22, 15, 24)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(249, 115, 22)),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 4, 10, 4),
                Opacity = 0
            };
            Canvas tpCanvas = new Canvas { Width = 286, Height = 36 };
            _tempValTxt = new TextBlock
            {
                Text = "Temperature: 0.7",
                FontFamily = TermMono,
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138))
            };
            Canvas.SetLeft(_tempValTxt, 2);
            Canvas.SetTop(_tempValTxt, 0);
            tpCanvas.Children.Add(_tempValTxt);

            Rectangle track = new Rectangle
            {
                Width = 260,
                Height = 6,
                RadiusX = 3,
                RadiusY = 3,
                Fill = new LinearGradientBrush(Color.FromRgb(56, 189, 248), Color.FromRgb(239, 68, 68), 0)
            };
            Canvas.SetLeft(track, 10);
            Canvas.SetTop(track, 22);
            tpCanvas.Children.Add(track);

            _tempKnob = new Ellipse
            {
                Width = 16,
                Height = 16,
                Fill = Brushes.White,
                Stroke = new SolidColorBrush(Color.FromRgb(249, 115, 22)),
                StrokeThickness = 3
            };
            _tempKnobTx = new TranslateTransform(0, 0);
            _tempKnob.RenderTransform = _tempKnobTx;
            Canvas.SetLeft(_tempKnob, 92);
            Canvas.SetTop(_tempKnob, 17);
            tpCanvas.Children.Add(_tempKnob);
            _tempPanel.Child = tpCanvas;
            Canvas.SetLeft(_tempPanel, (BaseW - 310) / 2.0);
            Canvas.SetTop(_tempPanel, 12);
            _aiSuperCanvas.Children.Add(_tempPanel);

            _tempBot = MakeSprite("bot-fighter.png", 44, 38, true);
            _tempBotTx = new TranslateTransform(0, 0);
            _tempBot.RenderTransform = _tempBotTx;
            _tempBot.Opacity = 0;
            Canvas.SetLeft(_tempBot, 130);
            Canvas.SetTop(_tempBot, 22);
            _aiSuperCanvas.Children.Add(_tempBot);

            for (int i = 0; i < _glitchBars.Length; i++)
            {
                Rectangle gb = new Rectangle
                {
                    Width = BaseW,
                    Height = 6 + (i % 3) * 4,
                    Fill = new SolidColorBrush(i % 2 == 0 ? Color.FromArgb(145, 0, 240, 255) : Color.FromArgb(145, 255, 30, 110)),
                    Opacity = 0
                };
                Canvas.SetTop(gb, 50 + i * 36);
                _glitchBars[i] = gb;
                _aiSuperCanvas.Children.Add(gb);
            }

            string[] hallucLines = {
                "草莓有 7 个 r 🍓",
                "根据 2099 年文献…",
                "我 100% 确定（瞎编）",
                "1 + 1 = 11 (置信度99%)"
            };
            double[] hbx = { 16, 276, 18, 256 };
            double[] hby = { 74, 72, 186, 184 };
            for (int i = 0; i < 4; i++)
            {
                Border hb = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(242, 24, 16, 36)),
                    BorderBrush = new SolidColorBrush(i % 2 == 0 ? Color.FromRgb(232, 121, 249) : Color.FromRgb(56, 189, 248)),
                    BorderThickness = new Thickness(2),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(8, 4, 8, 4),
                    Opacity = 0,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    Child = new TextBlock
                    {
                        Text = hallucLines[i],
                        FontFamily = PixelUiFont,
                        FontWeight = FontWeights.Bold,
                        FontSize = 11.5,
                        Foreground = Brushes.White
                    }
                };
                _hallucSc[i] = new ScaleTransform(0.2, 0.2);
                hb.RenderTransform = _hallucSc[i];
                Canvas.SetLeft(hb, hbx[i]);
                Canvas.SetTop(hb, hby[i]);
                _hallucBubbles[i] = hb;
                _aiSuperCanvas.Children.Add(hb);
            }

            _miniBsod = new Border
            {
                Width = 368,
                Background = new SolidColorBrush(Color.FromArgb(245, 0, 58, 204)),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(2.5),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(12, 7, 12, 7),
                Opacity = 0,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 10, ShadowDepth = 3, Opacity = 0.7 }
            };
            StackPanel bsodSp = new StackPanel();
            bsodSp.Children.Add(new TextBlock
            {
                Text = ":(  HALLUCINATION_OVERFLOW",
                FontFamily = TermMono,
                FontWeight = FontWeights.Black,
                FontSize = 14,
                Foreground = Brushes.White
            });
            bsodSp.Children.Add(new TextBlock
            {
                Text = "STOP CODE: TEMP_2_0_MELTDOWN · RESETTING WEIGHTS...",
                FontFamily = TermMono,
                FontSize = 10,
                Foreground = new SolidColorBrush(Color.FromRgb(191, 219, 254)),
                Margin = new Thickness(0, 2, 0, 0)
            });
            _miniBsod.Child = bsodSp;
            Canvas.SetLeft(_miniBsod, (BaseW - 368) / 2.0);
            Canvas.SetTop(_miniBsod, 16);
            _aiSuperCanvas.Children.Add(_miniBsod);

            // --- AI SUPER 6: MULTI-AGENT TERMINAL NUKE ---
            _maTermBox = new Border
            {
                Width = 366,
                Background = new SolidColorBrush(Color.FromArgb(242, 10, 14, 12)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(74, 222, 128)),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 4, 10, 5),
                Opacity = 0
            };
            _maTermTxt = new TextBlock
            {
                Text = "> agent-swarm --multi-agent --spawn=4",
                FontFamily = TermMono,
                FontWeight = FontWeights.Bold,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128))
            };
            _maTermBox.Child = _maTermTxt;
            Canvas.SetLeft(_maTermBox, (BaseW - 366) / 2.0);
            Canvas.SetTop(_maTermBox, 10);
            _aiSuperCanvas.Children.Add(_maTermBox);

            _maTargetRing = new Ellipse
            {
                Width = 156,
                Height = 156,
                Stroke = new SolidColorBrush(Color.FromRgb(239, 68, 68)),
                StrokeThickness = 3.5,
                StrokeDashArray = new DoubleCollection { 6, 4 },
                RenderTransformOrigin = new Point(0.5, 0.5),
                Opacity = 0
            };
            _maRingRot = new RotateTransform(0);
            _maTargetRing.RenderTransform = _maRingRot;
            Canvas.SetLeft(_maTargetRing, (BaseW - 156) / 2.0);
            Canvas.SetTop(_maTargetRing, 82);
            _aiSuperCanvas.Children.Add(_maTargetRing);

            string[] chainTexts = { "══{rm -rf}══{while(1)}══", "══sudo!!══kill -9══", "══catch(e){}══panic()══", "══chmod 000══EOF══" };
            double[] chainAngles = { -16, 16, -8, 10 };
            double[] chainYs = { 108, 138, 166, 190 };
            for (int i = 0; i < 4; i++)
            {
                TextBlock ct = new TextBlock
                {
                    Text = chainTexts[i],
                    FontFamily = TermMono,
                    FontWeight = FontWeights.Black,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128)),
                    Background = new SolidColorBrush(Color.FromArgb(180, 6, 36, 18)),
                    Padding = new Thickness(4, 1, 4, 1),
                    RenderTransform = new RotateTransform(chainAngles[i]),
                    Opacity = 0
                };
                Canvas.SetLeft(ct, 138);
                Canvas.SetTop(ct, chainYs[i]);
                _maCodeChains[i] = ct;
                _aiSuperCanvas.Children.Add(ct);
            }

            double[] stX = { 168, 222, 152, 236, 184 };
            double[] stY = { 86, 118, 148, 82, 126 };
            double[] stAng = { -14, 12, -8, 18, -5 };
            for (int i = 0; i < 5; i++)
            {
                Border stamp = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(225, 185, 28, 28)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(254, 202, 202)),
                    BorderThickness = new Thickness(2.5),
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(6, 2, 6, 2),
                    Opacity = 0,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    Child = new TextBlock
                    {
                        Text = "REJECTED ❌",
                        FontFamily = TermMono,
                        FontWeight = FontWeights.Black,
                        FontSize = 12,
                        Foreground = Brushes.White
                    }
                };
                TransformGroup stg = new TransformGroup();
                _maStampSc[i] = new ScaleTransform(1.8, 1.8);
                stg.Children.Add(_maStampSc[i]);
                stg.Children.Add(new RotateTransform(stAng[i]));
                stamp.RenderTransform = stg;
                Canvas.SetLeft(stamp, stX[i]);
                Canvas.SetTop(stamp, stY[i]);
                _maStamps[i] = stamp;
                _aiSuperCanvas.Children.Add(stamp);
            }

            string[] roleNames = { "Planner", "Coder", "Reviewer", "Deployer" };
            Color[] roleColors = {
                Color.FromRgb(56, 189, 248), Color.FromRgb(74, 222, 128),
                Color.FromRgb(250, 204, 21), Color.FromRgb(251, 146, 60)
            };
            double[] agentX = { 34, 344, 48, 24 };
            double[] agentY = { 172, 172, 74, 152 };
            for (int i = 0; i < 4; i++)
            {
                Canvas ac = new Canvas { Width = 78, Height = 72, Opacity = 0, RenderTransformOrigin = new Point(0.5, 0.7) };
                TransformGroup atg = new TransformGroup();
                _maAgentSc[i] = new ScaleTransform(1, 1);
                _maAgentTx[i] = new TranslateTransform(0, 0);
                atg.Children.Add(_maAgentSc[i]);
                atg.Children.Add(_maAgentTx[i]);
                ac.RenderTransform = atg;

                Border tag = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(235, 16, 18, 22)),
                    BorderBrush = new SolidColorBrush(roleColors[i]),
                    BorderThickness = new Thickness(1.5),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(5, 1, 5, 1),
                    Child = new TextBlock
                    {
                        Text = roleNames[i],
                        FontFamily = TermMono,
                        FontWeight = FontWeights.Bold,
                        FontSize = 10,
                        Foreground = new SolidColorBrush(roleColors[i])
                    }
                };
                Canvas.SetLeft(tag, 8);
                Canvas.SetTop(tag, 0);
                ac.Children.Add(tag);

                Image sprite = MakeSprite(i == 3 ? "bot-kicker.png" : "bot-fighter.png", 62, 52, true);
                if (i == 1)
                {
                    sprite.RenderTransformOrigin = new Point(0.5, 0.5);
                    sprite.RenderTransform = new ScaleTransform(-1, 1);
                }
                Canvas.SetLeft(sprite, 8);
                Canvas.SetTop(sprite, 18);
                ac.Children.Add(sprite);

                Canvas.SetLeft(ac, agentX[i]);
                Canvas.SetTop(ac, agentY[i]);
                _maAgents[i] = ac;
                _aiSuperCanvas.Children.Add(ac);
            }

            _maBazooka = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(41, 37, 36)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(249, 115, 22)),
                BorderThickness = new Thickness(2.5),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 2, 6, 2),
                Opacity = 0,
                Child = new TextBlock
                {
                    Text = "git push --force ▸",
                    FontFamily = TermMono,
                    FontWeight = FontWeights.Black,
                    FontSize = 10.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138))
                }
            };
            _maBazookaTx = new TranslateTransform(0, 0);
            _maBazooka.RenderTransform = _maBazookaTx;
            Canvas.SetLeft(_maBazooka, 46);
            Canvas.SetTop(_maBazooka, 162);
            _aiSuperCanvas.Children.Add(_maBazooka);

            _maRocket = new Border
            {
                Width = 46,
                Height = 18,
                Background = new LinearGradientBrush(Color.FromRgb(253, 224, 71), Color.FromRgb(239, 68, 68), 0),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(3, 9, 9, 3),
                Opacity = 0,
                Effect = new DropShadowEffect { Color = Color.FromRgb(249, 115, 22), BlurRadius = 12, ShadowDepth = 0 }
            };
            _maRocketTx = new TranslateTransform(0, 0);
            _maRocket.RenderTransform = _maRocketTx;
            Canvas.SetLeft(_maRocket, 126);
            Canvas.SetTop(_maRocket, 152);
            _aiSuperCanvas.Children.Add(_maRocket);

            _stageCanvas.Children.Add(_aiSuperCanvas);
        }

        private Border BuildHydraulicWall(bool isLeft)
        {
            Border wall = new Border
            {
                Width = 118,
                Height = 194,
                Background = new LinearGradientBrush(Color.FromRgb(45, 48, 54), Color.FromRgb(24, 26, 30), isLeft ? 0 : 180),
                BorderBrush = new SolidColorBrush(Color.FromRgb(245, 158, 11)),
                BorderThickness = new Thickness(isLeft ? 2 : 5, 3, isLeft ? 5 : 2, 3),
                CornerRadius = new CornerRadius(4),
                Opacity = 0
            };

            Grid g = new Grid();
            // Hazard stripe edge
            StackPanel stripes = new StackPanel { Width = 14, HorizontalAlignment = isLeft ? HorizontalAlignment.Right : HorizontalAlignment.Left };
            for (int i = 0; i < 12; i++)
            {
                stripes.Children.Add(new Rectangle
                {
                    Width = 14,
                    Height = 16,
                    Fill = new SolidColorBrush(i % 2 == 0 ? Color.FromRgb(245, 158, 11) : Color.FromRgb(24, 24, 27))
                });
            }
            g.Children.Add(stripes);

            TextBlock lbl = new TextBlock
            {
                Text = isLeft ? "PRESS\n[>>>]" : "PRESS\n[<<<]",
                FontFamily = TermMono,
                FontWeight = FontWeights.Black,
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(253, 224, 71)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
            g.Children.Add(lbl);
            wall.Child = g;
            return wall;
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

            Image nstar = MakeSprite("fx-star.png", 98, 98, false);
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
            sp.Children.Add(MakeSprite("bot-fighter.png", 64, 54, true));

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
                Text = "PIXEL SWARM!!",
                FontFamily = EditorialSerif,
                FontWeight = FontWeights.Bold,
                FontStyle = FontStyles.Italic,
                FontSize = 26,
                Foreground = Brushes.White,
                Effect = new DropShadowEffect { Color = Color.FromRgb(124, 45, 18), BlurRadius = 2, ShadowDepth = 3 }
            });
            sp.Children.Add(txt);

            Image botR = MakeSprite("bot-fighter.png", 64, 54, true);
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

            DockPanel header = new DockPanel();
            header.Margin = new Thickness(2, 0, 2, 3);
            StackPanel brand = new StackPanel { Orientation = Orientation.Horizontal };
            Image miniIcon = MakeSprite("fx-star.png", 13, 13, false);
            miniIcon.Margin = new Thickness(0, 0, 5, 0);
            brand.Children.Add(miniIcon);
            brand.Children.Add(new TextBlock
            {
                Text = "PIXEL SWARM · AI PUNCH",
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
            menu.Opened += OnContextMenuOpened;

            _statsLine1Item = new MenuItem { Header = "📊 今日出拳：0 | 最高连击：0 | K.O.：0", IsEnabled = false };
            _statsLine2Item = new MenuItem { Header = "⚡ 手速：0 WPM (峰值 0) | 活跃：0 分钟", IsEnabled = false };
            menu.Items.Add(_statsLine1Item);
            menu.Items.Add(_statsLine2Item);
            menu.Items.Add(new Separator());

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
            _lockMenuItem.Click += delegate
            {
                _isLocked = _lockMenuItem.IsChecked;
                if (_isLocked)
                {
                    _isDragging = false;
                    _isGliding = false;
                    _winVX = 0;
                    _winVY = 0;
                }
            };
            menu.Items.Add(_lockMenuItem);
            menu.Items.Add(new Separator());

            MenuItem superSub = new MenuItem { Header = "🎬 试看 AI 专属大招 & 彩蛋" };

            var show = new MenuItem { Header = "Nova 剧场 · 四招试看" };
            string[] labels = { "01  Skydive · 追踪空降", "02  Booster Catch · 助推器回收", "03  Cold-Jet Coupe · 冷气飞车", "04  Queue Slap · 排队连环掌" };
            SuperArtType[] acts = { SuperArtType.Skydive, SuperArtType.RocketSeat, SuperArtType.FlyerAbduct, SuperArtType.QueueSlap };
            for (int i=0;i<acts.Length;i++) {
                var act = acts[i];
                var button = new MenuItem { Header=labels[i] };
                button.Click += delegate { TriggerSuperArt(act); };
                show.Items.Add(button);
            }
            menu.Items.Add(show);

            MenuItem s3 = new MenuItem { Header = "🖱️ 神之光标 · 框选 Shift+Del 进回收站" };
            s3.Click += delegate { TriggerSuperArt(SuperArtType.CursorRecycle); };
            superSub.Items.Add(s3);

            MenuItem s4 = new MenuItem { Header = "🗜️ /compact 上下文液压榨干机" };
            s4.Click += delegate { TriggerSuperArt(SuperArtType.CompactPress); };
            superSub.Items.Add(s4);

            MenuItem s5 = new MenuItem { Header = "🌀 幻觉撕裂 · Temperature = 2.0" };
            s5.Click += delegate { TriggerSuperArt(SuperArtType.TempHallucination); };
            superSub.Items.Add(s5);

            MenuItem s6 = new MenuItem { Header = "🦞 Multi-Agent · 终端子智能体协同核爆" };
            s6.Click += delegate { TriggerSuperArt(SuperArtType.MultiAgentNuke); };
            superSub.Items.Add(s6);

            superSub.Items.Add(new Separator());

            MenuItem testBomb = new MenuItem { Header = "💣 经典 Swarm · 自爆 K.O." };
            testBomb.Click += delegate { TriggerSuperArt(SuperArtType.SwarmBomb); };
            superSub.Items.Add(testBomb);

            MenuItem testKick = new MenuItem { Header = "🦶 经典 Swarm · 飞踢上天 K.O." };
            testKick.Click += delegate { TriggerSuperArt(SuperArtType.SwarmKick); };
            superSub.Items.Add(testKick);

            superSub.Items.Add(new Separator());

            MenuItem testHyd = new MenuItem { Header = "🥤 试看喝水求饶牌 (45分钟提醒)" };
            testHyd.Click += delegate { TriggerHydrationSign(true); };
            superSub.Items.Add(testHyd);

            superSub.Items.Add(new Separator());

            MenuItem testBossHide = new MenuItem { Header = "🙈 试看老板键躲猫猫 (Esc×3)" };
            testBossHide.Click += delegate { TriggerBossHide(); };
            superSub.Items.Add(testBossHide);

            MenuItem testEraser = new MenuItem { Header = "🧽 试看橡皮擦糊脸 (Backspace×5)" };
            testEraser.Click += delegate { TriggerEraserScrub(true); };
            superSub.Items.Add(testEraser);

            MenuItem testCounter = new MenuItem { Header = "⚡ 试看回马枪暴击" };
            testCounter.Click += delegate { TriggerCounterCrit(); };
            superSub.Items.Add(testCounter);

            menu.Items.Add(superSub);
            menu.Items.Add(new Separator());

            MenuItem exitItem = new MenuItem { Header = "退出 PixelPunchPet" };
            exitItem.Click += delegate { Close(); };
            menu.Items.Add(exitItem);

            ContextMenu = menu;
        }

        private void OnContextMenuOpened(object sender, RoutedEventArgs e)
        {
            double now = _clock.Elapsed.TotalSeconds;
            PruneKeyQueues(now);
            int mins = (int)(_activeSeconds / 60.0);
            _statsLine1Item.Header = string.Format("📊 今日出拳：{0} | 最高连击：{1} | K.O.：{2}",
                _todayPunches, _todayMaxCombo, _todayKoCount);
            _statsLine2Item.Header = string.Format("⚡ 手速：{0:F0} WPM (峰值 {1:F0}) | 活跃：{2} 分钟",
                _liveWpm, _peakWpm, mins);
        }

        #endregion

        #region Window Lifecycle, Custom Drag & Edge Bounce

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

        private Point GetCursorDip()
        {
            POINT pt;
            GetCursorPos(out pt);
            PresentationSource src = PresentationSource.FromVisual(this);
            if (src != null && src.CompositionTarget != null)
            {
                Matrix m = src.CompositionTarget.TransformFromDevice;
                return m.Transform(new Point(pt.x, pt.y));
            }
            return new Point(pt.x, pt.y);
        }

        private Rect GetCurrentWorkAreaDip()
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    IntPtr hMon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                    if (hMon != IntPtr.Zero)
                    {
                        MONITORINFO mi = new MONITORINFO();
                        mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                        if (GetMonitorInfo(hMon, ref mi))
                        {
                            PresentationSource src = PresentationSource.FromVisual(this);
                            if (src != null && src.CompositionTarget != null)
                            {
                                Matrix m = src.CompositionTarget.TransformFromDevice;
                                Point tl = m.Transform(new Point(mi.rcWork.left, mi.rcWork.top));
                                Point br = m.Transform(new Point(mi.rcWork.right, mi.rcWork.bottom));
                                return new Rect(tl, br);
                            }
                            return new Rect(mi.rcWork.left, mi.rcWork.top,
                                mi.rcWork.right - mi.rcWork.left, mi.rcWork.bottom - mi.rcWork.top);
                        }
                    }
                }
            }
            catch { }
            return SystemParameters.WorkArea;
        }

        private void OnMouseDragStart(object sender, MouseButtonEventArgs e)
        {
            if (_isLocked || e.ChangedButton != MouseButton.Left) return;
            Point cur = GetCursorDip();
            _isDragging = true;
            _isGliding = false;
            _dragOffsetX = cur.X - Left;
            _dragOffsetY = cur.Y - Top;
            _lastDragWinX = Left;
            _lastDragWinY = Top;
            _lastDragTime = _clock.Elapsed.TotalSeconds;
            _winVX = 0;
            _winVY = 0;
            _shakeEnergy = 0;
            _lastDragDir = 0;
            CaptureMouse();
        }

        private void OnMouseDragMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging || _isLocked) return;
            if (e.LeftButton != MouseButtonState.Pressed)
            {
                FinishDrag();
                return;
            }
            Point cur = GetCursorDip();
            double newL = cur.X - _dragOffsetX;
            double newT = cur.Y - _dragOffsetY;
            double now = _clock.Elapsed.TotalSeconds;
            double dt = Math.Max(0.005, now - _lastDragTime);
            double instVX = (newL - _lastDragWinX) / dt;
            double instVY = (newT - _lastDragWinY) / dt;

            _winVX = _winVX * 0.45 + instVX * 0.55;
            _winVY = _winVY * 0.45 + instVY * 0.55;

            Left = newL;
            Top = newT;
            _lastDragWinX = newL;
            _lastDragWinY = newT;
            _lastDragTime = now;

            // Inject drag velocity into neck spring physics when not in SuperArt
            if (_state != PetState.SuperArt)
            {
                double clampVx = Math.Max(-1800.0, Math.Min(1800.0, instVX));
                if (Math.Abs(clampVx) > 220.0)
                {
                    if (_state == PetState.Idle) _state = PetState.Combat;
                    _timeSinceInput = 0.0;
                    _headVX -= clampVx * 0.14;
                    _headVAngle -= clampVx * 0.12;
                    _headX = Math.Max(-28, Math.Min(28, _headX - clampVx * dt * 0.12));

                    int dir = clampVx > 0 ? 1 : -1;
                    double bonus = (_lastDragDir != 0 && dir != _lastDragDir) ? 1.85 : 1.0;
                    _lastDragDir = dir;
                    _shakeEnergy += Math.Abs(clampVx) * dt * bonus;

                    if (_shakeEnergy > 1150.0 && _dizzyTimer <= 0.4)
                    {
                        _dizzyTimer = 3.2;
                        _shakeEnergy = 0;
                        SpawnPopup("眼冒金星!!", 230, 62, Color.FromRgb(253, 224, 71), 20);
                        SpawnPixelSparks(230, 96, 10, Color.FromRgb(253, 224, 71), Color.FromRgb(251, 146, 60));
                    }
                }
            }
        }

        private void OnMouseDragEnd(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && _isDragging) FinishDrag();
        }

        private void OnLostDragCapture(object sender, MouseEventArgs e)
        {
            if (_isDragging) FinishDrag();
        }

        private void FinishDrag()
        {
            _isDragging = false;
            if (IsMouseCaptured) ReleaseMouseCapture();
            if (_isLocked) { _winVX = 0; _winVY = 0; _isGliding = false; return; }

            double now = _clock.Elapsed.TotalSeconds;
            if (now - _lastDragTime > 0.12)
            {
                _winVX = 0;
                _winVY = 0;
                _isGliding = false;
                return;
            }

            _winVX = Math.Max(-1050.0, Math.Min(1050.0, _winVX * 0.65));
            _winVY = Math.Max(-1050.0, Math.Min(1050.0, _winVY * 0.65));
            _isGliding = (Math.Abs(_winVX) > 95.0 || Math.Abs(_winVY) > 95.0);
        }

        private void UpdateWindowGlide(double dt)
        {
            if (_isLocked)
            {
                _isGliding = false;
                _winVX = 0;
                _winVY = 0;
                return;
            }
            if (!_isGliding) return;

            Left += _winVX * dt;
            Top += _winVY * dt;

            double damp = Math.Pow(0.055, dt);
            _winVX *= damp;
            _winVY *= damp;

            Rect wa = GetCurrentWorkAreaDip();
            bool bounced = false;
            double bounceX = 230, bounceY = 120;

            if (Left < wa.Left)
            {
                Left = wa.Left;
                _winVX = Math.Abs(_winVX) * 0.56;
                bounced = true;
                bounceX = 76;
                _headVX = 220; _headVAngle = 180;
            }
            else if (Left + Width > wa.Right)
            {
                Left = wa.Right - Width;
                _winVX = -Math.Abs(_winVX) * 0.56;
                bounced = true;
                bounceX = 384;
                _headVX = -220; _headVAngle = -180;
            }

            if (Top < wa.Top)
            {
                Top = wa.Top;
                _winVY = Math.Abs(_winVY) * 0.56;
                bounced = true;
                bounceY = 66;
            }
            else if (Top + Height > wa.Bottom)
            {
                Top = wa.Bottom - Height;
                _winVY = -Math.Abs(_winVY) * 0.56;
                bounced = true;
                bounceY = 230;
            }

            if (bounced)
            {
                _shakeMag = Math.Max(_shakeMag, 8.5);
                if (_state == PetState.Idle) _state = PetState.Combat;
                _timeSinceInput = 0.0;
                _dizzyTimer = Math.Max(_dizzyTimer, 1.35);
                SpawnPopup("DUANG!", bounceX, bounceY, Color.FromRgb(253, 224, 71), 24);
                SpawnPixelSparks(bounceX, bounceY, 12, Color.FromRgb(254, 240, 138), Color.FromRgb(249, 115, 22));
            }

            if (Math.Abs(_winVX) < 16.0 && Math.Abs(_winVY) < 16.0)
            {
                _winVX = 0;
                _winVY = 0;
                _isGliding = false;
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
            _isClosing = true;
            CompositionTarget.Rendering -= OnRenderFrame;
            UninstallHooks();
        }

        #endregion

        #region Passive Global Keyboard Hook (NEVER Intercepts or Swallows Keys)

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
                bool ctrlDown = (GetAsyncKeyState(0x11) & 0x8000) != 0;
                if (!_isClosing)
                {
                    Dispatcher.BeginInvoke(new Action(delegate { HandleGlobalKey(vkCode, ctrlDown); }));
                }
            }
            // Strictly passive observation: always pass every key through to the OS unchanged!
            return CallNextHookEx(_kbHookId, nCode, wParam, lParam);
        }

        private void PruneKeyQueues(double now)
        {
            while (_recentKeys.Count > 0 && now - _recentKeys.Peek() > 2.5) _recentKeys.Dequeue();
            while (_wpmKeys.Count > 0 && now - _wpmKeys.Peek() > 60.0) _wpmKeys.Dequeue();

            if (_wpmKeys.Count == 0)
            {
                _liveWpm = 0;
            }
            else
            {
                double span = Math.Max(6.0, Math.Min(60.0, now - _wpmKeys.Peek()));
                _liveWpm = (_wpmKeys.Count / 5.0) * (60.0 / span);
                if (_liveWpm > _peakWpm) _peakWpm = _liveWpm;
            }
        }

        private void HandleGlobalKey(int vkCode, bool ctrlDown)
        {
            if (_isClosing) return;
            // Ignore bare Ctrl / Alt / Win keys so chords feel crisp
            if (vkCode == 0x11 || vkCode == 0xA2 || vkCode == 0xA3 || vkCode == 0x12 || vkCode == 0xA4 || vkCode == 0xA5 || vkCode == 0x5B || vkCode == 0x5C)
                return;

            double now = _clock.Elapsed.TotalSeconds;
            _recentKeys.Enqueue(now);
            _wpmKeys.Enqueue(now);
            PruneKeyQueues(now);

            // Esc: Emergency Super Stop / ■ STOP Gag Tape / Boss-Key Peek Hide (Esc x3 in 900ms)
            if (vkCode == 0x1B)
            {
                HandleEscKey(now);
                return;
            }

            if (_state == PetState.SuperArt) return;

            // If hiding behind HUD via Boss-Key, any typing key or Enter pops him right back up!
            if (_bossHideTimer > 0 && _bossHideGrace <= 0)
            {
                _bossHideTimer = 0;
                _bossPeekSign.Opacity = 0;
                _rigRoot.Clip = null;
            }

            // Ctrl+Z: VHS Time Rewind Taunt!
            if (ctrlDown && vkCode == 0x5A)
            {
                _bsCounterReady = false;
                TriggerRewindTaunt();
                return;
            }

            // Ctrl+C / Ctrl+V: Shadow Clone Double Punch!
            if (ctrlDown && (vkCode == 0x43 || vkCode == 0x56))
            {
                _bsCounterReady = false;
                TriggerShadowCloneDoublePunch("CTRL+C/V!");
                return;
            }

            // Backspace: Light smug tease -> Rapid x5 Pixel Eraser Face-Scrub!
            if (vkCode == 0x08)
            {
                HandleBackspaceKey(now);
                return;
            }

            // Enter: Hidden Backspace->Enter Counter / Rapid Enter Piledriver / Dynamic Sentence-Length Hammer!
            if (vkCode == 0x0D)
            {
                HandleEnterKey(now);
                return;
            }

            // Regular typing key: increment current sentence length & clear immediate Backspace counter window
            _sentenceCharCount++;
            _bsCounterReady = false;
            _piledriverStack = 0;
            _piledriverTimer = 0;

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
            RegisterPunch(isLeft, 0, 0);
        }

        private void HandleEscKey(double now)
        {
            _bsCounterReady = false;
            _sentenceCharCount = 0;

            // 1. Esc during ANY Super Art -> Instant Emergency Stop + Angel Halo!
            if (_state == PetState.SuperArt)
            {
                ResetAllSuperVisuals();
                _state = PetState.Idle;
                _power = 0.0;
                _hp = 100.0;
                _hpTrail = 100.0;
                _comboCount = 0;
                _stylePoints = 0;
                _styleRank = 0;
                _timeSinceInput = 10.0;
                _escTimes.Clear();
                _escFlashTimer = 0.22;
                _angelHaloTimer = 2.60;
                _hudStatusTxt.Text = "BOSS KEY · ANGEL MODE";
                SpawnPopup("😇 老板来了? 我很乖!", 230, 26, Color.FromRgb(254, 240, 138), 18);
                return;
            }

            // 2. Track Esc presses within 900ms for Boss-Key Hide (Esc x3)
            _escTimes.Enqueue(now);
            while (_escTimes.Count > 0 && now - _escTimes.Peek() > 0.90) _escTimes.Dequeue();

            if (_escTimes.Count >= 3)
            {
                _escTimes.Clear();
                TriggerBossHide();
                return;
            }

            // 3. Single Esc -> Red '■ STOP' button + Pixel 'X' Gag Tape!
            if (_bossHideTimer > 0) return;
            _state = PetState.Combat;
            _timeSinceInput = 0.0;
            _gagTapeTimer = 1.25;
            _smugTimer = 0;
            _eraserTimer = 0;
            _shakeMag = Math.Max(_shakeMag, 6.0);
            _hudStatusTxt.Text = "ESC · INTERRUPTED!";
            SpawnPopup("■ Interrupted! 闭嘴吧你!", 230, 56, Color.FromRgb(252, 165, 165), 17.5);
        }

        private void TriggerBossHide()
        {
            if (_state == PetState.SuperArt) ResetAllSuperVisuals();
            _state = PetState.Combat;
            _timeSinceInput = 0.0;
            _gagTapeTimer = 0;
            _eraserTimer = 0;
            _piledriverTimer = 0;
            _piledriverBounceTimer = 0;
            _piledriverStack = 0;
            _surrenderTimer = 0;
            _hydrationTimer = 0;
            _dizzyTimer = 0;
            _smugTimer = 0;
            _rewindTimer = 0;
            _bossHideTimer = 2.85;
            _bossHideGrace = 0.16;
            _hudStatusTxt.Text = "BOSS KEY · HIDING...";
        }

        private void HandleBackspaceKey(double now)
        {
            _state = PetState.Combat;
            _timeSinceInput = 0.0;
            _sentenceCharCount = Math.Max(0, _sentenceCharCount - 1);
            _lastBackspaceTime = now;
            _bsCounterReady = true;

            _bsTimes.Enqueue(now);
            while (_bsTimes.Count > 0 && now - _bsTimes.Peek() > 1.10) _bsTimes.Dequeue();

            if (_bsTimes.Count >= 5)
            {
                bool firstBurst = (_eraserTimer <= 0.15);
                TriggerEraserScrub(firstBurst);
                return;
            }

            if (_eraserTimer > 0) return;

            bool showTeasePopup = (_smugTimer <= 0.12);
            _smugTimer = 0.65;
            if (showTeasePopup)
            {
                SpawnPopup("😏 打错字了吧~", 230, 62, Color.FromRgb(253, 224, 71), 17.5);
            }
        }

        private void TriggerEraserScrub(bool spawnPopup)
        {
            if (_state == PetState.SuperArt) ResetAllSuperVisuals();
            _state = PetState.Combat;
            _timeSinceInput = 0.0;
            _smugTimer = 0;
            _gagTapeTimer = 0;
            _bossHideTimer = 0;
            _rigRoot.Clip = null;
            _eraserTimer = 1.55;
            _lastBackspaceTime = _clock.Elapsed.TotalSeconds;
            _bsCounterReady = true;
            _shakeMag = Math.Max(_shakeMag, 8.5);
            _hp = Math.Max(8.0, _hp - 3.0);
            _hudStatusTxt.Text = "BACKSPACE×5 · ERASING!";
            if (spawnPopup)
            {
                SpawnPopup("😱 别删了连我都要没了!!", 230, 44, Color.FromRgb(249, 168, 212), 18);
            }
        }

        private void HandleEnterKey(double now)
        {
            // 1. Hidden Combo: Backspace immediately followed by Enter within 1.4s -> Counter Crit!
            if (_bsCounterReady && (now - _lastBackspaceTime) <= 1.40)
            {
                _lastEnterTime = now;
                TriggerCounterCrit();
                return;
            }

            // 2. Rapid Consecutive Enters (within 750ms, no new chars typed) -> Vertical Piledriver Squash!
            if (_sentenceCharCount == 0 && (now - _lastEnterTime) <= 0.75)
            {
                _lastEnterTime = now;
                TriggerPiledriverSquash();
                return;
            }

            // 3. Sentence-length dynamic Enter move!
            int len = _sentenceCharCount;
            _sentenceCharCount = 0;
            _lastEnterTime = now;
            _piledriverStack = 0;
            _piledriverTimer = 0;

            bool left = _altPunchLeft;
            _altPunchLeft = !_altPunchLeft;
            if (len >= 12)
            {
                RegisterPunch(left, 3, len); // Prompt Hammer (>=12 chars)
            }
            else if (len >= 6)
            {
                RegisterPunch(left, 2, len); // Medium Crit (6..11 chars)
            }
            else
            {
                RegisterPunch(left, 1, len); // Short snappy flick (<=5 chars)
            }
        }

        private void TriggerCounterCrit()
        {
            if (_state == PetState.SuperArt) ResetAllSuperVisuals();
            _state = PetState.Combat;
            _timeSinceInput = 0.0;
            _bsCounterReady = false;
            _lastBackspaceTime = -99.0;
            _sentenceCharCount = 0;
            _smugTimer = 0;
            _eraserTimer = 0;
            _gagTapeTimer = 0;
            _bossHideTimer = 0;
            _rigRoot.Clip = null;

            _comboCount += 2;
            _todayPunches++;
            if (_comboCount > _todayMaxCombo) _todayMaxCombo = _comboCount;

            _hp = Math.Max(8.0, _hp - 12.0);
            _power = Math.Min(100.0, _power + 12.0);

            _counterFlashTimer = 0.24;
            _hitstopTimer = 0.16;
            _impactFaceTimer = 0.36;
            _dizzyTimer = Math.Max(_dizzyTimer, 0.95);
            _impactDir = _altPunchLeft ? 1 : -1;
            _altPunchLeft = !_altPunchLeft;
            _lastImpactHeavy = true;
            _suitJolt = 1.45;
            _shakeMag = 16.5;

            _punchTimerL = 0.30;
            _punchTimerR = 0.30;
            _sparkTimerL = 0.28;
            _sparkTimerR = 0.28;
            _headVX = _impactDir * 380.0;
            _headVAngle = _impactDir * 320.0;
            _headX = _impactDir * 24.0;
            _headAngle = _impactDir * 26.0;

            AddStylePoints(14.0);
            SpawnPopup("⚡ COUNTER!! 回马枪暴击!", 230, 46, Color.FromRgb(216, 180, 254), 19.5);
            SpawnPixelSparks(230, 126, 22, Color.FromRgb(192, 132, 252), Color.FromRgb(253, 224, 71));
            _hudStatusTxt.Text = "COUNTER!! 回马枪暴击!";
            UpdateComboHud();

            if (_power >= 100.0) TriggerRandomSuperArt();
        }

        private void TriggerPiledriverSquash()
        {
            _state = PetState.Combat;
            _timeSinceInput = 0.0;
            _smugTimer = 0;
            _eraserTimer = 0;
            _gagTapeTimer = 0;
            _piledriverBounceTimer = 0;
            _piledriverStack = Math.Min(6, _piledriverStack + 1);
            _piledriverTimer = 0.72;
            _topGloveTimer = 0.24;

            _comboCount++;
            _todayPunches++;
            if (_comboCount > _todayMaxCombo) _todayMaxCombo = _comboCount;

            _hp = Math.Max(8.0, _hp - 5.5);
            _power = Math.Min(100.0, _power + 5.0);
            _hitstopTimer = 0.065;
            _impactFaceTimer = 0.22;
            _impactDir = 0;
            _lastImpactHeavy = false;
            _suitJolt = 1.25;
            _shakeMag = 10.5;
            _headVX = 0; _headVAngle = (_rng.Next(0, 2) == 0 ? 1 : -1) * 90.0;

            AddStylePoints(4.5);
            SpawnPopup(string.Format("💥 咚! 打桩 x{0}", _piledriverStack + 1), 230, 48, Color.FromRgb(253, 186, 116), 19);
            SpawnPixelSparks(230, 108, 12, Color.FromRgb(253, 224, 71), Color.FromRgb(249, 115, 22));
            _hudStatusTxt.Text = "ENTER×N · PILEDRIVER!!";
            UpdateComboHud();

            if (_power >= 100.0) TriggerRandomSuperArt();
        }

        private void TriggerRewindTaunt()
        {
            _state = PetState.Combat;
            _timeSinceInput = 0.0;
            _rewindTimer = 0.68;
            _smugTimer = 0.72;
            _hp = Math.Min(100.0, _hp + 6.5);
            _power = Math.Max(0.0, _power - 3.0);
            _headVX = 0; _headVAngle = 0;
            _headX = 0; _headAngle = -8;
            _hudStatusTxt.Text = "CTRL+Z · TIME REWIND!";
            SpawnPopup("◄◄ UNDO!", 230, 82, Color.FromRgb(147, 197, 253), 21);
        }

        private void TriggerShadowCloneDoublePunch(string label)
        {
            _state = PetState.Combat;
            _timeSinceInput = 0.0;
            _smugTimer = 0.0;
            _comboCount += 2;
            _todayPunches += 2;
            if (_comboCount > _todayMaxCombo) _todayMaxCombo = _comboCount;

            _hp = Math.Max(8.0, _hp - 7.5);
            _power = Math.Min(100.0, _power + 8.0);

            _hitstopTimer = 0.095;
            _impactFaceTimer = 0.16;
            _smugAfterImpactTimer = 0.62;
            _impactDir = 0; // Double clap
            _lastImpactHeavy = true;
            _suitJolt = 1.0;
            _shakeMag = 11.5;

            _punchTimerL = 0.26;
            _punchTimerR = 0.26;
            _sparkTimerL = 0.24;
            _sparkTimerR = 0.24;
            _clonePunchTimer = 0.34;

            _headVX = 0;
            _headVAngle = (_rng.Next(0, 2) == 0 ? 1 : -1) * 140.0;
            _headX = 0;
            _headAngle = 0;

            AddStylePoints(7.5);
            SpawnPopup(label, 230, 62, Color.FromRgb(253, 186, 116), 22);
            SpawnPixelSparks(170, 130, 8, Color.FromRgb(253, 224, 71), Color.FromRgb(249, 115, 22));
            SpawnPixelSparks(290, 130, 8, Color.FromRgb(253, 224, 71), Color.FromRgb(249, 115, 22));

            UpdateComboHud();
            CheckSurrenderEasterEgg();

            if (_power >= 100.0) TriggerRandomSuperArt();
        }

        // enterTier: 0 = normal punch, 1 = short Enter (<=5), 2 = medium Enter (6..11), 3 = long Prompt Hammer (>=12)
        private void RegisterPunch(bool fromLeft, int enterTier, int promptChars)
        {
            _state = PetState.Combat;
            _timeSinceInput = 0.0;
            _smugTimer = 0.0;
            _smugAfterImpactTimer = 0.0;
            _comboCount++;
            _todayPunches++;
            if (_comboCount > _todayMaxCombo) _todayMaxCombo = _comboCount;

            bool isCrit = (enterTier >= 2);
            bool isPromptHammer = (enterTier == 3);
            double dmg = isPromptHammer ? 10.0 : (enterTier == 2 ? 8.2 : (enterTier == 1 ? 5.2 : 4.8));
            double pwr = isPromptHammer ? 10.0 : (enterTier == 2 ? 8.0 : 5.0);
            _hp = Math.Max(8.0, _hp - dmg);
            _power = Math.Min(100.0, _power + pwr);

            // Hitstop + neck recoil impulse
            _hitstopTimer = isPromptHammer ? 0.16 : (enterTier == 2 ? 0.115 : (enterTier == 1 ? 0.055 : 0.075));
            _impactFaceTimer = isPromptHammer ? 0.28 : (enterTier == 2 ? 0.23 : 0.18);
            _impactDir = (enterTier == 1) ? 0 : (fromLeft ? 1 : -1);
            _lastImpactHeavy = isCrit;
            _suitJolt = isPromptHammer ? 1.45 : (isCrit ? 1.2 : 0.95);
            _shakeMag = isPromptHammer ? 16.5 : (enterTier == 2 ? 12.0 : (enterTier == 1 ? 5.5 : (_styleRank >= 4 ? 9.5 : 7.5)));

            double vel = isPromptHammer ? 360.0 : (enterTier == 2 ? 300.0 : (enterTier == 1 ? 150.0 : 220.0));
            double angVel = isPromptHammer ? 300.0 : (enterTier == 2 ? 250.0 : (enterTier == 1 ? 130.0 : 190.0));
            if (fromLeft)
            {
                _punchTimerL = isPromptHammer ? 0.32 : (isCrit ? 0.28 : 0.23);
                _sparkTimerL = isPromptHammer ? 0.30 : (isCrit ? 0.25 : 0.20);
                _headVX = vel;
                _headVAngle = angVel;
                _headX = isPromptHammer ? 22.0 : (isCrit ? 18.0 : 13.0);
                _headAngle = isPromptHammer ? 24.0 : (isCrit ? 19.0 : 14.0);
            }
            else
            {
                _punchTimerR = isPromptHammer ? 0.32 : (isCrit ? 0.28 : 0.23);
                _sparkTimerR = isPromptHammer ? 0.30 : (isCrit ? 0.25 : 0.20);
                _headVX = -vel;
                _headVAngle = -angVel;
                _headX = isPromptHammer ? -22.0 : (isCrit ? -18.0 : -13.0);
                _headAngle = isPromptHammer ? -24.0 : (isCrit ? -19.0 : -14.0);
            }

            double kps = _recentKeys.Count / 2.5;
            double styleBonus = isPromptHammer ? 11.5 : (enterTier == 2 ? 7.5 : (enterTier == 1 ? 4.0 : 3.2));
            AddStylePoints(styleBonus + kps * 0.65);

            if (isPromptHammer)
            {
                _promptFlameTimer = 0.55;
                SpawnPopup(string.Format("🔥 EXECUTE ↵ ({0}字蓄力!)", promptChars), 230, 50, Color.FromRgb(253, 224, 71), 19.5);
                SpawnPixelSparks(230, 126, 24, Color.FromRgb(253, 224, 71), Color.FromRgb(239, 68, 68));
            }
            else if (enterTier == 2)
            {
                SpawnPopup("CRIT!!", fromLeft ? 255 : 205, 58, Color.FromRgb(253, 224, 71), 26);
                SpawnPixelSparks(230, 126, 14, Color.FromRgb(253, 224, 71), Color.FromRgb(249, 115, 22));
            }
            else if (enterTier == 1)
            {
                SpawnPopup("👆 SEND! ↵", 230, 64, Color.FromRgb(125, 211, 252), 18.5);
                SpawnPixelSparks(230, 114, 9, Color.FromRgb(56, 189, 248), Color.FromRgb(253, 224, 71));
            }
            else if (_styleRank >= 4)
            {
                SpawnPixelSparks(fromLeft ? 195 : 265, 130, 8, Color.FromRgb(251, 146, 60), Color.FromRgb(239, 68, 68));
            }

            UpdateComboHud();
            CheckSurrenderEasterEgg();

            if (_power >= 100.0) TriggerRandomSuperArt();
        }

        private void UpdateComboHud()
        {
            _comboNumTxt.Text = string.Format("{0} HITS!", _comboCount);
            if (_lastImpactHeavy) _comboSubTxt.Text = "CRITICAL SMASH!!";
            else if (_comboCount >= 12) _comboSubTxt.Text = "SWARM CHARGING!!";
            else _comboSubTxt.Text = "AI SPARK COUNTER";
        }

        private void AddStylePoints(double delta)
        {
            _stylePoints = Math.Min(106.0, _stylePoints + delta);
            int newRank = ComputeStyleRank(_stylePoints);
            if (newRank > _styleRank)
            {
                _rankPopTimer = 0.28;
            }
            _styleRank = newRank;
        }

        private int ComputeStyleRank(double pts)
        {
            if (pts >= 90.0) return 6; // SSS
            if (pts >= 72.0) return 5; // SS
            if (pts >= 54.0) return 4; // S
            if (pts >= 36.0) return 3; // A
            if (pts >= 20.0) return 2; // B
            if (pts >= 8.0) return 1;  // C
            return 0;
        }

        private void CheckSurrenderEasterEgg()
        {
            if (_surrenderCooldown > 0 || _surrenderTimer > 0 || _hydrationTimer > 0) return;
            double kps = _recentKeys.Count / 2.5;
            if (_recentKeys.Count >= 18 || (_styleRank == 6 && kps >= 7.2))
            {
                _surrenderTimer = 2.4;
                _surrenderCooldown = 14.0;
                SpawnPopup("🏳️ 求饶中!!", 230, 56, Brushes.White.Color, 19);
            }
        }

        private void TriggerHydrationSign(bool isPreview)
        {
            int mins = isPreview ? Math.Max(45, (int)(_activeSeconds / 60.0)) : (int)(_activeSeconds / 60.0);
            if (mins < 45) mins = 45;
            _hydBodyTxt.Text = string.Format("大哥歇会儿吧，已连敲 {0} 分钟，喝口水去~", mins);
            _hydrationTimer = 6.2;
            _hydrationQueued = false;
            if (_state == PetState.SuperArt)
            {
                // Preview from menu immediately shows hydration in calm state
                ResetAllSuperVisuals();
                _state = PetState.Idle;
                _hp = 100.0;
                _hpTrail = 100.0;
            }
        }

        #endregion

        #region Pooled FX Helpers

        private void SpawnPixelSparks(double cx, double cy, int count, Color c1, Color c2)
        {
            int spawned = 0;
            for (int i = 0; i < _sparkPool.Length && spawned < count; i++)
            {
                PixelParticle p = _sparkPool[i];
                if (p.Active) continue;
                double ang = _rng.NextDouble() * Math.PI * 2.0;
                double spd = 95.0 + _rng.NextDouble() * 230.0;
                p.Active = true;
                p.X = cx + (_rng.NextDouble() * 14 - 7);
                p.Y = cy + (_rng.NextDouble() * 14 - 7);
                p.VX = Math.Cos(ang) * spd;
                p.VY = Math.Sin(ang) * spd - 65.0;
                p.MaxLife = 0.28 + _rng.NextDouble() * 0.28;
                p.Life = p.MaxLife;
                p.Size = 4.0 + _rng.NextDouble() * 5.0;
                p.Gravity = true;
                p.Rect.Width = p.Size;
                p.Rect.Height = p.Size;
                p.Rect.Fill = new SolidColorBrush((spawned % 2 == 0) ? c1 : c2);
                p.Rect.Opacity = 1.0;
                Canvas.SetLeft(p.Rect, p.X);
                Canvas.SetTop(p.Rect, p.Y);
                spawned++;
            }
        }

        private void SpawnStarBurst(double cx, double cy, int count)
        {
            int spawned = 0;
            for (int i = 0; i < _starPool.Length && spawned < count; i++)
            {
                StarProjectile s = _starPool[i];
                double ang = (Math.PI * 2.0 * spawned / count) + (_rng.NextDouble() * 0.25 - 0.125);
                double spd = 165.0 + _rng.NextDouble() * 195.0;
                s.Active = true;
                s.X = cx;
                s.Y = cy;
                s.VX = Math.Cos(ang) * spd;
                s.VY = Math.Sin(ang) * spd;
                s.Spin = (_rng.Next(0, 2) == 0 ? 1 : -1) * (360.0 + _rng.NextDouble() * 360.0);
                s.MaxLife = 0.95 + _rng.NextDouble() * 0.45;
                s.Life = s.MaxLife;
                s.Img.Opacity = 1.0;
                double sc = 0.55 + _rng.NextDouble() * 0.55;
                s.Sc.ScaleX = sc;
                s.Sc.ScaleY = sc;
                s.Tx.X = s.X - 13;
                s.Tx.Y = s.Y - 13;
                spawned++;
            }
        }

        private void SpawnPopup(string text, double x, double y, Color color, double fontSize)
        {
            for (int i = 0; i < _popupPool.Length; i++)
            {
                FloatingPopup fp = _popupPool[i];
                if (fp.Active) continue;
                fp.Active = true;
                fp.X = Math.Max(10, Math.Min(BaseW - 350, x - 170));
                fp.Y = Math.Max(14, Math.Min(BaseH - 98, y));
                fp.VY = -48.0;
                fp.MaxLife = 0.85;
                fp.Life = fp.MaxLife;
                fp.Txt.Text = text;
                fp.Txt.FontSize = fontSize;
                fp.Txt.Foreground = new SolidColorBrush(color);
                fp.Txt.Opacity = 1.0;
                fp.Tx.X = fp.X;
                fp.Tx.Y = fp.Y;
                fp.Sc.ScaleX = 1.28;
                fp.Sc.ScaleY = 1.28;
                return;
            }
        }

        private void UpdateFxPools(double dt)
        {
            for (int i = 0; i < _sparkPool.Length; i++)
            {
                PixelParticle p = _sparkPool[i];
                if (!p.Active) continue;
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    p.Active = false;
                    p.Rect.Opacity = 0;
                    continue;
                }
                if (p.Gravity) p.VY += 420.0 * dt;
                p.X += p.VX * dt;
                p.Y += p.VY * dt;
                Canvas.SetLeft(p.Rect, p.X);
                Canvas.SetTop(p.Rect, p.Y);
                p.Rect.Opacity = Math.Max(0, p.Life / p.MaxLife);
            }

            for (int i = 0; i < _starPool.Length; i++)
            {
                StarProjectile s = _starPool[i];
                if (!s.Active) continue;
                s.Life -= dt;
                if (s.Life <= 0)
                {
                    s.Active = false;
                    s.Img.Opacity = 0;
                    continue;
                }
                s.X += s.VX * dt;
                s.Y += s.VY * dt;
                if (s.X < 18 || s.X > BaseW - 18) s.VX = -s.VX * 0.85;
                if (s.Y < 18 || s.Y > BaseH - 72) s.VY = -s.VY * 0.85;
                s.Tx.X = s.X - 13;
                s.Tx.Y = s.Y - 13;
                s.Rot.Angle += s.Spin * dt;
                double ratio = s.Life / s.MaxLife;
                s.Img.Opacity = (ratio < 0.3) ? (ratio / 0.3) : 1.0;
            }

            for (int i = 0; i < _popupPool.Length; i++)
            {
                FloatingPopup fp = _popupPool[i];
                if (!fp.Active) continue;
                fp.Life -= dt;
                if (fp.Life <= 0)
                {
                    fp.Active = false;
                    fp.Txt.Opacity = 0;
                    continue;
                }
                double p = 1.0 - (fp.Life / fp.MaxLife);
                fp.Y += fp.VY * dt * (1.0 - p * 0.65);
                fp.Tx.X = fp.X;
                fp.Tx.Y = fp.Y;
                double sc = (p < 0.18) ? (1.35 - (p / 0.18) * 0.35) : 1.0;
                fp.Sc.ScaleX = sc;
                fp.Sc.ScaleY = sc;
                fp.Txt.Opacity = (p < 0.65) ? 1.0 : Math.Max(0, (1.0 - p) / 0.35);
            }
        }

        private void ClearStarPool()
        {
            for (int i = 0; i < _starPool.Length; i++)
            {
                _starPool[i].Active = false;
                _starPool[i].Img.Opacity = 0;
            }
        }

        private void ClearSparkAndPopupPools()
        {
            for (int i = 0; i < _sparkPool.Length; i++)
            {
                _sparkPool[i].Active = false;
                _sparkPool[i].Rect.Opacity = 0;
            }
            for (int i = 0; i < _popupPool.Length; i++)
            {
                _popupPool[i].Active = false;
                _popupPool[i].Txt.Opacity = 0;
            }
        }

        #endregion

        #region Super Art Dispatch & Reset

        private void TriggerRandomSuperArt()
        {
            int count = Enum.GetValues(typeof(SuperArtType)).Length;
            int slot = _rng.Next(count);
            if (slot == _lastSuperSlot)
                slot = (slot + _rng.Next(1, count)) % count;
            _lastSuperSlot = slot;
            TriggerSuperArt((SuperArtType)slot);
        }

        private void TriggerSuperArt(SuperArtType superType)
        {
            ResetAllSuperVisuals();
            _state = PetState.SuperArt;
            _currentSuper = superType;
            _superTimer = 0.0;
            _superBoomFired = false;
            _superKoCounted = false;
            _timeSinceInput = 0.0;
            _punchTimerL = 0;
            _punchTimerR = 0;
            _sparkTimerL = 0;
            _sparkTimerR = 0;
            _clonePunchTimer = 0;
            _rewindTimer = 0;
            _surrenderTimer = 0;
            _dizzyTimer = 0;
            _hydrationTimer = 0;
            _power = 100.0;

            if (superType == SuperArtType.CompactPress)
            {
                for (int i = 0; i < _tokenChips.Length; i++)
                {
                    double ang = -Math.PI * 0.88 + (Math.PI * 0.76 * i / _tokenChips.Length);
                    double spd = 120.0 + _rng.NextDouble() * 140.0;
                    _tokenChipVX[i] = Math.Cos(ang) * spd;
                    _tokenChipVY[i] = Math.Sin(ang) * spd - 45.0;
                }
            }

            switch (superType)
            {
                case SuperArtType.SwarmBomb: _hudStatusTxt.Text = "SWARM · BOMB K.O."; break;
                case SuperArtType.SwarmKick: _hudStatusTxt.Text = "SWARM · KICK K.O."; break;
                case SuperArtType.RocketSeat: _hudStatusTxt.Text = "SUPER · BOOSTER CATCH"; break;
                case SuperArtType.FlyerAbduct: _hudStatusTxt.Text = "SUPER · COLD-JET COUPE"; break;
                case SuperArtType.Skydive: _hudStatusTxt.Text = "SUPER · SKYDIVE"; break;
                case SuperArtType.QueueSlap: _hudStatusTxt.Text = "SUPER · QUEUE SLAP"; break;
                case SuperArtType.CursorRecycle: _hudStatusTxt.Text = "SUPER · SHIFT+DEL"; break;
                case SuperArtType.CompactPress: _hudStatusTxt.Text = "SUPER · /COMPACT PRESS"; break;
                case SuperArtType.TempHallucination: _hudStatusTxt.Text = "SUPER · TEMP = 2.0"; break;
                case SuperArtType.MultiAgentNuke: _hudStatusTxt.Text = "SUPER · MULTI-AGENT NUKE"; break;
            }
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

        private void ResetAllSuperVisuals()
        {
            film.Source = null;
            // Thoroughly hide all combat sparks, combo banners, rank badge & overlays so nothing bleeds into a Super Art!
            _starSparkL.Opacity = 0;
            _starSparkR.Opacity = 0;
            _comboPanel.Opacity = 0;
            _rankBadge.Opacity = 0;
            _gloveL.Opacity = 0;
            _gloveR.Opacity = 0;
            _cloneGloveL.Opacity = 0;
            _cloneGloveR.Opacity = 0;
            _vhsOverlay.Opacity = 0;
            _whiteFlagCanvas.Opacity = 0;
            _hydrationSign.Opacity = 0;
            _angelHalo.Opacity = 0;
            _stopBtnBadge.Opacity = 0;
            _gagTape.Opacity = 0;
            _bossPeekSign.Opacity = 0;
            _pixelEraser.Opacity = 0;
            _topGlove.Opacity = 0;
            _angelHaloTimer = 0;
            _escFlashTimer = 0;
            _counterFlashTimer = 0;
            _gagTapeTimer = 0;
            _bossHideTimer = 0;
            _eraserTimer = 0;
            _piledriverTimer = 0;
            _piledriverBounceTimer = 0;
            _piledriverStack = 0;
            _topGloveTimer = 0;
            _promptFlameTimer = 0;
            _dragFileCard.Opacity = 0;
            _rigRoot.Clip = null;
            _compactPopped = false;
            _hitstopTimer = 0;
            _impactFaceTimer = 0;
            _smugTimer = 0;
            _smugAfterImpactTimer = 0;
            _shakeMag = 0;
            _shakeTx.X = 0; _shakeTx.Y = 0;

            _superAura.Opacity = 0;
            _flashRect.Opacity = 0;
            _cmdPill.Opacity = 0;
            _cutInStrip.Opacity = 0;
            _cutInTx.X = -520;
            _bombBot.Opacity = 0;
            _bombScale.ScaleX = 1; _bombScale.ScaleY = 1; _bombTx.X = 0; _bombTx.Y = 0;
            _bombWarn.Opacity = 0;
            _mushroomCloud.Opacity = 0;
            _mushScale.ScaleX = 0.1; _mushScale.ScaleY = 0.1;
            _smokeTxt.Opacity = 0;
            _charredTint.Opacity = 0;
            _kickerBot.Opacity = 0;
            _kickTx.X = 0; _kickTx.Y = 0; _kickRot.Angle = 0; _kickScale.ScaleX = 1; _kickScale.ScaleY = 1;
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


            // AI Super 3
            _cursorGroup.Opacity = 0;
            _cursorSc.ScaleX = 1; _cursorSc.ScaleY = 1; _cursorTx.X = 0; _cursorTx.Y = 0;
            _marqueeRect.Opacity = 0;
            _marqueeRect.Width = 10; _marqueeRect.Height = 10;
            _fakeCtxMenu.Opacity = 0;
            _fakeCtxDelRow.Background = Brushes.Transparent;
            _fakeCtxDelTxt.Foreground = new SolidColorBrush(Color.FromRgb(185, 28, 28));
            _recycleBin.Opacity = 0;
            _binToast.Opacity = 0;
            _binLidRot.Angle = 0;
            _binRot.Angle = 0;
            _binTx.X = 0; _binTx.Y = 0;

            // AI Super 4
            _compactAlarm.Opacity = 0;
            _compactCmdBar.Opacity = 0;
            _pressWallL.Opacity = 0; _wallLTx.X = -160;
            _pressWallR.Opacity = 0; _wallRTx.X = 160;
            _compactResultPill.Opacity = 0;
            for (int i = 0; i < _tokenChips.Length; i++)
            {
                _tokenChips[i].Opacity = 0;
                _tokenChipTx[i].X = 0; _tokenChipTx[i].Y = 0;
            }

            // AI Super 5
            _tempPanel.Opacity = 0;
            _tempKnobTx.X = 0;
            _tempBot.Opacity = 0;
            _tempBotTx.X = 0; _tempBotTx.Y = 0;
            _glitchHeadCyan.Opacity = 0;
            _glitchHeadMag.Opacity = 0;
            for (int i = 0; i < _glitchBars.Length; i++) _glitchBars[i].Opacity = 0;
            for (int i = 0; i < _hallucBubbles.Length; i++)
            {
                _hallucBubbles[i].Opacity = 0;
                _hallucSc[i].ScaleX = 0.2; _hallucSc[i].ScaleY = 0.2;
            }
            _miniBsod.Opacity = 0;

            // AI Super 6
            _maTermBox.Opacity = 0;
            _maTargetRing.Opacity = 0; _maRingRot.Angle = 0;
            for (int i = 0; i < _maCodeChains.Length; i++) _maCodeChains[i].Opacity = 0;
            for (int i = 0; i < _maStamps.Length; i++) _maStamps[i].Opacity = 0;
            for (int i = 0; i < _maAgents.Length; i++)
            {
                _maAgents[i].Opacity = 0;
                _maAgentTx[i].X = 0; _maAgentTx[i].Y = 0;
            }
            _maBazooka.Opacity = 0;
            _maRocket.Opacity = 0; _maRocketTx.X = 0; _maRocketTx.Y = 0;

            // Rig & head clean reset (CRITICAL: always restore _headImg visibility & clip!)
            _rigTx.X = 0; _rigTx.Y = 0; _rigRot.Angle = 0; _rigScale.ScaleX = 1; _rigScale.ScaleY = 1;
            _rigRoot.Opacity = 1;
            _headImg.Opacity = 1;
            _headImg.Clip = null;
            _headScale.ScaleX = 1; _headScale.ScaleY = 1;
            _headTx.X = 0; _headTx.Y = 0; _headRot.Angle = 0;
            _suitTx.X = 0; _suitTx.Y = 0; _suitScale.ScaleX = 1; _suitScale.ScaleY = 1;
            ClearStarPool();
            ClearSparkAndPopupPools();
        }

        private void CompleteSuperRecovery(double dt, double recElapsed, double recDuration)
        {
            if (!_superKoCounted)
            {
                _todayKoCount++;
                _superKoCounted = true;
            }
            ResetAllSuperVisuals();
            _idleFullImg.Opacity = 1;
            _headImg.Opacity = 0;
            _suitImg.Opacity = 0;
            SetIdleSprite("expr-fawning.png");
            _comboPanel.Opacity = 0;
            _hudStatusTxt.Text = "MERCY · FAWNING";
            _hp = Math.Min(100.0, _hp + dt * 150.0);

            if (recElapsed >= recDuration)
            {
                _hp = 100.0;
                _hpTrail = 100.0;
                _power = 0.0;
                _comboCount = 0;
                _state = PetState.Idle;
                _idleCycleTimer = 0;
                if (_hydrationQueued) TriggerHydrationSign(false);
            }
        }

        #endregion

        #region Main 60fps Frame Loop

        private void OnRenderFrame(object sender, EventArgs e)
        {
            double now = _clock.Elapsed.TotalSeconds;
            double dt = now - _lastTime;
            _lastTime = now;
            if (dt <= 0 || dt > 0.1) dt = 0.016;

            // Active typing timer & 45-minute hydration check
            if (_timeSinceInput < 30.0)
            {
                _activeSeconds += dt;
                if (_activeSeconds - _lastHydrationActiveSec >= HydrationIntervalSec)
                {
                    _lastHydrationActiveSec = _activeSeconds;
                    if (_state == PetState.SuperArt) _hydrationQueued = true;
                    else TriggerHydrationSign(false);
                }
            }

            // Update window glide & edge bounce
            UpdateWindowGlide(dt);

            // Decay shake accumulator gently
            _shakeEnergy = Math.Max(0, _shakeEnergy - dt * 520.0);
            if (_surrenderCooldown > 0) _surrenderCooldown = Math.Max(0, _surrenderCooldown - dt);

            // Update pooled particles & floating texts
            UpdateFxPools(dt);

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

            // Update Rank badge
            UpdateStyleRankBadge(dt, now);

            if (_state == PetState.SuperArt)
            {
                _vhsOverlay.Opacity = 0;
                _whiteFlagCanvas.Opacity = 0;
                _hydrationSign.Opacity = 0;
                UpdateSuperArtDispatch(dt);
                return;
            }

            // Ensure Super visuals stay hidden in normal play
            _superAura.Opacity = 0;
            _cmdPill.Opacity = 0;
            _cutInStrip.Opacity = 0;
            _koText.Opacity = 0;
            _koSlash.Opacity = 0;
            _charredTint.Opacity = 0;
            _glitchHeadCyan.Opacity = 0;
            _glitchHeadMag.Opacity = 0;
            _rigTx.X = 0; _rigTx.Y = 0; _rigRot.Angle = 0; _rigScale.ScaleX = 1; _rigScale.ScaleY = 1;
            _rigRoot.Opacity = 1;
            if (_bossHideTimer <= 0) _rigRoot.Clip = null;
            _headScale.ScaleX = 1; _headScale.ScaleY = 1;

            // Handle short flash overlays (Esc emergency stop white flash / Counter purple-gold flash)
            if (_escFlashTimer > 0)
            {
                _escFlashTimer = Math.Max(0, _escFlashTimer - dt);
                _flashRect.Fill = Brushes.White;
                _flashRect.Opacity = (_escFlashTimer / 0.22) * 0.78;
            }
            else if (_counterFlashTimer > 0)
            {
                _counterFlashTimer = Math.Max(0, _counterFlashTimer - dt);
                double cf = _counterFlashTimer / 0.24;
                _flashRect.Fill = (cf > 0.5) ? new SolidColorBrush(Color.FromRgb(168, 85, 247)) : new SolidColorBrush(Color.FromRgb(253, 224, 71));
                _flashRect.Opacity = cf * 0.68;
            }
            else
            {
                _flashRect.Opacity = 0;
            }

            _timeSinceInput += dt;
            if (_timeSinceInput > 4.0)
            {
                _sentenceCharCount = 0;
                _bsCounterReady = false;
            }
            if (_timeSinceInput > 3.0 && _dizzyTimer <= 0 && _rewindTimer <= 0 && _bossHideTimer <= 0 && _eraserTimer <= 0 && _gagTapeTimer <= 0 && _piledriverTimer <= 0 && _piledriverBounceTimer <= 0)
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

            // Update VHS Rewind Overlay
            UpdateVhsEffect(dt);

            // Update White Flag Surrender
            if (_surrenderTimer > 0)
            {
                _surrenderTimer = Math.Max(0, _surrenderTimer - dt);
                _whiteFlagCanvas.Opacity = (_surrenderTimer < 0.35) ? (_surrenderTimer / 0.35) : 1.0;
                _flagRot.Angle = Math.Sin(now * 16.0) * 14.0;
            }
            else
            {
                _whiteFlagCanvas.Opacity = 0;
            }

            // Update 45-Min Hydration Sign
            if (_hydrationTimer > 0)
            {
                _hydrationTimer = Math.Max(0, _hydrationTimer - dt);
                _hydrationSign.Opacity = (_hydrationTimer < 0.5) ? (_hydrationTimer / 0.5) : 1.0;
                _hydRot.Angle = Math.Sin(now * 5.0) * 3.2;
            }
            else
            {
                _hydrationSign.Opacity = 0;
            }

            // Update Orbiting Dizzy Stars
            if (_dizzyTimer > 0)
            {
                _dizzyTimer = Math.Max(0, _dizzyTimer - dt);
                for (int i = 0; i < 3; i++)
                {
                    _orbitStars[i].Opacity = (_dizzyTimer < 0.4) ? (_dizzyTimer / 0.4) : 1.0;
                    _orbitRot[i].Angle = now * 340.0 + i * 120.0;
                }
            }
            else
            {
                for (int i = 0; i < 3; i++) _orbitStars[i].Opacity = 0;
            }

            // Update Mood Key Overlays (Angel Halo, Esc STOP+Gag, Boss-Hide, Eraser, Top Piledriver Glove)
            UpdateMoodKeyEffects(dt, now);

            if (_state == PetState.Idle)
                UpdateIdleState(dt, now);
            else
                UpdateCombatState(dt, now);

            // Apply vertical squash / boss-hide transforms AFTER idle/combat rig updates
            ApplyPostRigMoodTransforms(dt, now);
        }

        private void UpdateMoodKeyEffects(double dt, double now)
        {
            if (_promptFlameTimer > 0) _promptFlameTimer = Math.Max(0, _promptFlameTimer - dt);
            if (_bossHideGrace > 0) _bossHideGrace = Math.Max(0, _bossHideGrace - dt);

            // 1. Golden Angel Halo
            if (_angelHaloTimer > 0)
            {
                _angelHaloTimer = Math.Max(0, _angelHaloTimer - dt);
                _angelHalo.Opacity = (_angelHaloTimer < 0.45) ? (_angelHaloTimer / 0.45) : 0.95;
                _haloTx.Y = Math.Sin(now * 5.0) * 3.5;
            }
            else
            {
                _angelHalo.Opacity = 0;
            }

            // 2. Single Esc: ■ STOP Badge + Gag Tape
            if (_gagTapeTimer > 0)
            {
                _gagTapeTimer = Math.Max(0, _gagTapeTimer - dt);
                double op = (_gagTapeTimer < 0.25) ? (_gagTapeTimer / 0.25) : 1.0;
                _stopBtnBadge.Opacity = op;
                _gagTape.Opacity = op;
            }
            else
            {
                _stopBtnBadge.Opacity = 0;
                _gagTape.Opacity = 0;
            }

            // 3. Backspace x5: Pink & Blue Pixel Eraser Scrubbing Face
            if (_eraserTimer > 0)
            {
                _eraserTimer = Math.Max(0, _eraserTimer - dt);
                _pixelEraser.Opacity = (_eraserTimer < 0.25) ? (_eraserTimer / 0.25) : 1.0;
                double scrubX = Math.Sin(now * 30.0) * 44.0;
                double scrubY = Math.Cos(now * 15.0) * 10.0;
                _eraserTx.X = scrubX;
                _eraserTx.Y = scrubY;
                _eraserRot.Angle = -16.0 + Math.Sin(now * 30.0) * 14.0;

                _eraserCrumbTimer += dt;
                if (_eraserCrumbTimer >= 0.05)
                {
                    _eraserCrumbTimer = 0;
                    SpawnPixelSparks(230 + scrubX * 0.65, 132 + scrubY, 3, Color.FromRgb(249, 168, 212), Colors.White);
                }
            }
            else
            {
                _pixelEraser.Opacity = 0;
            }

            // 4. Overhead Vertical Piledriver Boxing Glove
            if (_topGloveTimer > 0)
            {
                _topGloveTimer = Math.Max(0, _topGloveTimer - dt);
                double p = 1.0 - (_topGloveTimer / 0.24);
                double slam = (p < 0.38) ? (p / 0.38) : Math.Max(0, 1.0 - (p - 0.38) / 0.62);
                _topGlove.Opacity = 1.0;
                _topGloveTx.Y = -74.0 + slam * 102.0;
                double sc = 0.90 + slam * 0.32;
                _topGloveSc.ScaleX = sc;
                _topGloveSc.ScaleY = sc;
            }
            else
            {
                _topGlove.Opacity = 0;
            }
        }

        private void ApplyPostRigMoodTransforms(double dt, double now)
        {
            // Boss-Key Hide behind HUD bar (only top of hair & wide peeking eyes visible!)
            if (_bossHideTimer > 0)
            {
                _bossHideTimer = Math.Max(0, _bossHideTimer - dt);
                double elapsed = 2.85 - _bossHideTimer;
                double hideAmt;
                if (elapsed < 0.22) hideAmt = elapsed / 0.22;
                else if (_bossHideTimer < 0.28) hideAmt = _bossHideTimer / 0.28;
                else hideAmt = 1.0;

                double dropY = hideAmt * 98.0;
                _rigTx.Y = dropY;
                _rigRoot.Clip = new RectangleGeometry(new Rect(0, 0, 176, Math.Max(46, 208.0 - dropY)));
                _gloveL.Opacity = 0;
                _gloveR.Opacity = 0;
                _cloneGloveL.Opacity = 0;
                _cloneGloveR.Opacity = 0;
                _comboPanel.Opacity = 0;
                _headTx.X = Math.Sin(now * 3.5) * 4.0;
                _headTx.Y = 0;
                _headRot.Angle = Math.Sin(now * 3.5) * 3.0;
                SetHeadSprite("head-surprised.png");
                _hudStatusTxt.Text = "BOSS KEY · HIDING...";

                _bossPeekSign.Opacity = (hideAmt > 0.65) ? Math.Min(1.0, (hideAmt - 0.65) / 0.35) : 0;
                _peekSignRot.Angle = Math.Sin(now * 6.5) * 4.5;

                if (_bossHideTimer <= 0)
                {
                    _rigRoot.Clip = null;
                    _bossPeekSign.Opacity = 0;
                    _state = PetState.Idle;
                    _timeSinceInput = 10.0;
                }
                return;
            }
            _bossPeekSign.Opacity = 0;

            // Vertical Piledriver Squash & Elastic 'Boing~!' Rebound
            if (_piledriverTimer > 0)
            {
                _piledriverTimer = Math.Max(0, _piledriverTimer - dt);
                double sy = Math.Max(0.28, 1.0 - _piledriverStack * 0.13);
                double sx = 1.0 + _piledriverStack * 0.08;
                _rigScale.ScaleY = sy;
                _rigScale.ScaleX = sx;
                _rigTx.Y = (1.0 - sy) * 95.0;

                if (_piledriverTimer <= 0)
                {
                    _piledriverBounceTimer = 0.55;
                    SpawnPopup("Boing~!", 230, 74, Color.FromRgb(134, 239, 172), 22);
                }
            }
            else if (_piledriverBounceTimer > 0)
            {
                _piledriverBounceTimer = Math.Max(0, _piledriverBounceTimer - dt);
                double bp = 1.0 - (_piledriverBounceTimer / 0.55);
                double syStart = Math.Max(0.28, 1.0 - _piledriverStack * 0.13);
                double osc = Math.Exp(-bp * 5.2) * Math.Cos(bp * 16.0);
                double sy = 1.0 - (1.0 - syStart) * osc;
                double sx = 1.0 + (1.0 - syStart) * 0.55 * osc;
                _rigScale.ScaleY = sy;
                _rigScale.ScaleX = sx;
                _rigTx.Y = Math.Max(0, (1.0 - sy) * 95.0);

                if (_piledriverBounceTimer <= 0)
                {
                    _piledriverStack = 0;
                }
            }
        }

        private void UpdateStyleRankBadge(double dt, double now)
        {
            if (_timeSinceInput > 1.6 && _state != PetState.SuperArt)
            {
                _stylePoints = Math.Max(0, _stylePoints - dt * 11.5);
                _styleRank = ComputeStyleRank(_stylePoints);
            }

            if (_styleRank == 0 || _state == PetState.SuperArt)
            {
                _rankBadge.Opacity = 0;
                return;
            }

            _rankBadge.Opacity = 0.96;
            string letter = "C", title = "COOL";
            Color accent = Color.FromRgb(56, 189, 248);

            switch (_styleRank)
            {
                case 1: letter = "C"; title = "CRUISING"; accent = Color.FromRgb(56, 189, 248); break;
                case 2: letter = "B"; title = "BRUTAL"; accent = Color.FromRgb(74, 222, 128); break;
                case 3: letter = "A"; title = "ATOMIC"; accent = Color.FromRgb(250, 204, 21); break;
                case 4: letter = "S"; title = "SAVAGE 🔥"; accent = Color.FromRgb(251, 146, 60); break;
                case 5: letter = "SS"; title = "SUPREME 🔥"; accent = Color.FromRgb(248, 113, 113); break;
                case 6: letter = "SSS"; title = "键盘破坏神"; accent = Color.FromRgb(255, 56, 92); break;
            }

            _rankLetterTxt.Text = letter;
            _rankLetterTxt.Foreground = new SolidColorBrush(accent);
            _rankTitleTxt.Text = title;
            _rankBadge.BorderBrush = new SolidColorBrush(accent);
            _rankBarFill.Fill = new SolidColorBrush(accent);
            _rankBarFill.Width = Math.Max(6, 86.0 * Math.Min(1.0, _stylePoints / 100.0));
            _rankGlow.Color = accent;

            double sc = 1.0;
            if (_rankPopTimer > 0)
            {
                _rankPopTimer = Math.Max(0, _rankPopTimer - dt);
                sc = 1.0 + (_rankPopTimer / 0.28) * 0.35;
            }
            else if (_styleRank >= 5)
            {
                sc = 1.0 + Math.Sin(now * 14.0) * 0.05;
            }
            _rankScale.ScaleX = sc;
            _rankScale.ScaleY = sc;
        }

        private void UpdateVhsEffect(double dt)
        {
            if (_rewindTimer <= 0)
            {
                _vhsOverlay.Opacity = 0;
                return;
            }
            _rewindTimer = Math.Max(0, _rewindTimer - dt);
            _vhsOverlay.Opacity = Math.Min(1.0, _rewindTimer * 2.5);
            for (int i = 0; i < _vhsScanlines.Length; i++)
            {
                Canvas.SetTop(_vhsScanlines[i], _rng.NextDouble() * (BaseH - 72));
            }
            for (int i = 0; i < _vhsSnow.Length; i++)
            {
                Canvas.SetLeft(_vhsSnow[i], _rng.NextDouble() * (BaseW - 20));
                Canvas.SetTop(_vhsSnow[i], _rng.NextDouble() * (BaseH - 75));
                _vhsSnow[i].Width = 6 + _rng.NextDouble() * 24;
            }
        }

        private void UpdateIdleState(double dt, double now)
        {
            _idleCycleTimer += dt;
            _comboPanel.Opacity = 0;
            _cloneGloveL.Opacity = 0;
            _cloneGloveR.Opacity = 0;

            if (_hydrationTimer > 0)
            {
                _idleFullImg.Opacity = 0;
                _headImg.Opacity = 1;
                _suitImg.Opacity = 1;
                SetHeadSprite("head-blackeye.png");
                _headTx.X = Math.Sin(now * 3.0) * 2.5;
                _headTx.Y = 4;
                _headRot.Angle = Math.Sin(now * 3.0) * 4.0;
                _hudStatusTxt.Text = "HYDRATION · DRINK WATER!";
            }
            else
            {
                _hudStatusTxt.Text = (_angelHaloTimer > 0) ? "BOSS KEY · ANGEL MODE" : "IDLE · FAWNING";
                int phase = (_angelHaloTimer > 0) ? 1 : (((int)(_idleCycleTimer / 2.6)) % 3);
                if (phase == 0) SetIdleSprite("expr-fawning.png");
                else if (phase == 1) SetIdleSprite("expr-happy.png");
                else SetIdleSprite("expr-laughing.png");

                _idleFullImg.Opacity = 1;
                _headImg.Opacity = 0;
                _suitImg.Opacity = 0;
            }

            double bob = Math.Sin(_idleCycleTimer * 3.2) * 3.0;
            _rigTx.Y = bob;

            // Gloves resting calmly
            _gloveShadowL.Color = Colors.Black; _gloveShadowL.BlurRadius = 10; _gloveShadowL.ShadowDepth = 4;
            _gloveShadowR.Color = Colors.Black; _gloveShadowR.BlurRadius = 10; _gloveShadowR.ShadowDepth = 4;
            _gloveL.Opacity = 0.68;
            _gloveR.Opacity = 0.68;
            _glTx.X = -6; _glTx.Y = 12 + bob * 0.5; _glScale.ScaleX = 0.76; _glScale.ScaleY = 0.76; _glRot.Angle = 8;
            _grTx.X = 6; _grTx.Y = 12 + bob * 0.5; _grScale.ScaleX = -0.76; _grScale.ScaleY = 0.76; _grRot.Angle = -8;
            _starSparkL.Opacity = 0;
            _starSparkR.Opacity = 0;
        }

        private void UpdateCombatState(double dt, double now)
        {
            _idleFullImg.Opacity = 0;
            _headImg.Opacity = (_eraserTimer > 0) ? (0.42 + 0.54 * Math.Abs(Math.Sin(now * 36.0))) : 1.0;
            _suitImg.Opacity = 1;
            _comboPanel.Opacity = (_comboCount > 0 && _bossHideTimer <= 0) ? 1.0 : 0.0;

            // Hitstop freeze micro-vibration!
            if (_hitstopTimer > 0)
            {
                _hitstopTimer -= dt;
                double vib = _lastImpactHeavy ? 5.5 : 3.5;
                _headTx.X = _headX + (_rng.NextDouble() * vib * 2 - vib);
                _headTx.Y = -4.0 + (_rng.NextDouble() * 3.5 - 1.75);
                _headRot.Angle = _headAngle;
            }
            else if (_gagTapeTimer > 0 || _eraserTimer > 0)
            {
                // Terrified muffled trembling during Esc gag tape or Backspace eraser scrub!
                double tr = Math.Sin(now * 58.0) * (_eraserTimer > 0 ? 6.5 : 4.2);
                _headTx.X = tr;
                _headTx.Y = 2.0 + Math.Cos(now * 44.0) * 1.5;
                _headRot.Angle = tr * 0.8;
            }
            else if (_dizzyTimer > 0 && _impactFaceTimer <= 0)
            {
                // Dizzy figure-8 head wobble!
                _headX *= Math.Pow(0.05, dt);
                _headAngle *= Math.Pow(0.05, dt);
                _headTx.X = Math.Sin(now * 8.5) * 11.0;
                _headTx.Y = Math.Sin(now * 17.0) * 3.5;
                _headRot.Angle = Math.Sin(now * 8.5) * 14.0;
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

            // Keep pixel 'X' gag tape stuck right to his mouth as he trembles!
            if (_gagTapeTimer > 0)
            {
                _gagTx.X = _headTx.X;
                _gagTx.Y = _headTx.Y;
                _gagRot.Angle = _headRot.Angle;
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
                if (_impactDir == 0 || _lastImpactHeavy) SetHeadSprite("head-impact-up.png");
                else SetHeadSprite(_impactDir > 0 ? "head-impact-r.png" : "head-impact-l.png");
                _hudStatusTxt.Text = (_counterFlashTimer > 0) ? "COUNTER!! 回马枪暴击!" : (_lastImpactHeavy ? "MEGA CRIT HIT!!" : "CRITICAL HIT!!");
            }
            else if (_eraserTimer > 0)
            {
                SetHeadSprite("head-hysterical.png");
                _hudStatusTxt.Text = "BACKSPACE×5 · ERASING!";
            }
            else if (_gagTapeTimer > 0)
            {
                SetHeadSprite("head-hysterical.png");
                _hudStatusTxt.Text = "ESC · INTERRUPTED!";
            }
            else if (_rewindTimer > 0)
            {
                SetHeadSprite("head-confused.png");
                _hudStatusTxt.Text = "CTRL+Z · TIME REWIND!";
            }
            else if (_smugAfterImpactTimer > 0)
            {
                _smugAfterImpactTimer = Math.Max(0, _smugAfterImpactTimer - dt);
                SetHeadSprite("head-confused.png");
                _hudStatusTxt.Text = "CTRL+C/V · COPY PASTE?!";
            }
            else if (_hydrationTimer > 0)
            {
                SetHeadSprite("head-blackeye.png");
                _hudStatusTxt.Text = "HYDRATION · DRINK WATER!";
            }
            else if (_dizzyTimer > 0)
            {
                SetHeadSprite("head-blackeye.png");
                _hudStatusTxt.Text = "DIZZY · 眼冒金星!!";
            }
            else if (_surrenderTimer > 0)
            {
                SetHeadSprite("head-hysterical.png");
                _hudStatusTxt.Text = "SURRENDER · 求饶!!";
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

            // S-Rank+ or Prompt Hammer Flame Overdrive Aura on Gloves!
            bool flameMode = (_styleRank >= 4 || _promptFlameTimer > 0);
            if (flameMode)
            {
                Color flameCol = (_styleRank == 6) ? Color.FromRgb(255, 42, 95) : Color.FromRgb(255, 115, 22);
                _gloveShadowL.Color = flameCol; _gloveShadowL.BlurRadius = 22; _gloveShadowL.ShadowDepth = 0; _gloveShadowL.Opacity = 0.95;
                _gloveShadowR.Color = flameCol; _gloveShadowR.BlurRadius = 22; _gloveShadowR.ShadowDepth = 0; _gloveShadowR.Opacity = 0.95;
                _flameParticleTimer += dt;
                if (_flameParticleTimer >= 0.065)
                {
                    _flameParticleTimer = 0;
                    SpawnPixelSparks(88 + _glTx.X * 0.5, 165 + _glTx.Y * 0.5, 1, Color.FromRgb(253, 224, 71), flameCol);
                    SpawnPixelSparks(BaseW - 88 + _grTx.X * 0.5, 165 + _grTx.Y * 0.5, 1, Color.FromRgb(253, 224, 71), flameCol);
                }
            }
            else
            {
                _gloveShadowL.Color = Colors.Black; _gloveShadowL.BlurRadius = 10; _gloveShadowL.ShadowDepth = 4; _gloveShadowL.Opacity = 0.65;
                _gloveShadowR.Color = Colors.Black; _gloveShadowR.BlurRadius = 10; _gloveShadowR.ShadowDepth = 4; _gloveShadowR.Opacity = 0.65;
            }

            // Rewind Glove Pullback Animation (Ctrl+Z)
            if (_rewindTimer > 0)
            {
                double rp = _rewindTimer / 0.68; // 1 -> 0
                _gloveL.Opacity = 0.92;
                _gloveR.Opacity = 0.92;
                _glTx.X = -6 + rp * 92.0; _glTx.Y = 12 - rp * 16.0; _glScale.ScaleX = 0.8 + rp * 0.25; _glScale.ScaleY = 0.8 + rp * 0.25; _glRot.Angle = 6 - rp * 12;
                _grTx.X = 6 - rp * 92.0; _grTx.Y = 12 - rp * 16.0; _grScale.ScaleX = -(0.8 + rp * 0.25); _grScale.ScaleY = 0.8 + rp * 0.25; _grRot.Angle = -6 + rp * 12;
                _cloneGloveL.Opacity = 0; _cloneGloveR.Opacity = 0;
                return;
            }

            // Left Glove Punch Arc
            if (_punchTimerL > 0)
            {
                _punchTimerL = Math.Max(0, _punchTimerL - dt);
                double p = 1.0 - (_punchTimerL / 0.24);
                if (p < 0) p = 0;
                double thrust = (p < 0.35) ? 1.0 : Math.Max(0, 1.0 - (p - 0.35) / 0.65);
                _gloveL.Opacity = 1.0;
                _glTx.X = -12 + thrust * 124.0;
                _glTx.Y = 12 - thrust * 24.0;
                double sc = 0.80 + thrust * (_lastImpactHeavy ? 0.48 : 0.38);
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
                if (p < 0) p = 0;
                double thrust = (p < 0.35) ? 1.0 : Math.Max(0, 1.0 - (p - 0.35) / 0.65);
                _gloveR.Opacity = 1.0;
                _grTx.X = 6 - thrust * 116.0;
                _grTx.Y = 12 - thrust * 24.0;
                double sc = 0.80 + thrust * (_lastImpactHeavy ? 0.48 : 0.38);
                _grScale.ScaleX = -sc; _grScale.ScaleY = sc;
                _grRot.Angle = -6 + thrust * 16.0;
            }
            else
            {
                _gloveR.Opacity = 0.85;
                _grTx.X = 6; _grTx.Y = 12; _grScale.ScaleX = -0.78; _grScale.ScaleY = 0.78; _grRot.Angle = -6;
            }

            // Shadow Clone Afterimages (Ctrl+C / Ctrl+V or S-Rank Flame Echo)
            if (_clonePunchTimer > 0)
            {
                _clonePunchTimer = Math.Max(0, _clonePunchTimer - dt);
                double cp = _clonePunchTimer / 0.34;
                _cloneGloveL.Opacity = cp * 0.65;
                _cglTx.X = _glTx.X - 26.0 * cp; _cglTx.Y = _glTx.Y - 12.0;
                _cloneGloveR.Opacity = cp * 0.65;
                _cgrTx.X = _grTx.X + 26.0 * cp; _cgrTx.Y = _grTx.Y - 12.0;
            }
            else if (flameMode && (_punchTimerL > 0 || _punchTimerR > 0))
            {
                _cloneGloveL.Opacity = (_punchTimerL > 0) ? 0.38 : 0;
                _cglTx.X = _glTx.X - 18; _cglTx.Y = _glTx.Y + 4;
                _cloneGloveR.Opacity = (_punchTimerR > 0) ? 0.38 : 0;
                _cgrTx.X = _grTx.X + 18; _cgrTx.Y = _grTx.Y + 4;
            }
            else
            {
                _cloneGloveL.Opacity = 0;
                _cloneGloveR.Opacity = 0;
            }

            // Pixel Starburst Hit-Sparks
            if (_sparkTimerL > 0)
            {
                _sparkTimerL = Math.Max(0, _sparkTimerL - dt);
                double p = 1.0 - (_sparkTimerL / 0.22);
                if (p < 0) p = 0;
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
                if (p < 0) p = 0;
                _starSparkR.Opacity = (p < 0.75) ? 1.0 : (1.0 - p) * 4.0;
                double sc = 0.65 + p * 0.72;
                _ssRScale.ScaleX = sc; _ssRScale.ScaleY = sc;
                _ssRRot.Angle = -p * 115.0;
            }
            else _starSparkR.Opacity = 0;
        }

        #endregion

        #region Super Art Dispatcher & All 10 Super Arts

        private void UpdateSuperArtDispatch(double dt)
        {
            _superTimer += dt;
            _idleFullImg.Opacity = 0;
            _headImg.Opacity = 1;
            _suitImg.Opacity = 1;
            _gloveL.Opacity = 0;
            _gloveR.Opacity = 0;
            _cloneGloveL.Opacity = 0;
            _cloneGloveR.Opacity = 0;
            _starSparkL.Opacity = 0;
            _starSparkR.Opacity = 0;
            _flashRect.Opacity = 0;
            _shakeTx.X = 0; _shakeTx.Y = 0;

            switch (_currentSuper)
            {
                case SuperArtType.SwarmBomb:
                case SuperArtType.SwarmKick:
                    UpdateClassicSwarmSuper(dt);
                    break;
                case SuperArtType.RocketSeat:
                case SuperArtType.FlyerAbduct:
                case SuperArtType.Skydive:
                case SuperArtType.QueueSlap:
                    Cinema(dt);
                    break;
                case SuperArtType.CursorRecycle:
                    UpdateSuperCursorRecycle(dt);
                    break;
                case SuperArtType.CompactPress:
                    UpdateSuperCompactPress(dt);
                    break;
                case SuperArtType.TempHallucination:
                    UpdateSuperTempHallucination(dt);
                    break;
                case SuperArtType.MultiAgentNuke:
                    UpdateSuperMultiAgentNuke(dt);
                    break;
            }
        }

        // =====================================================================
        // AI SUPER 3: 🖱️ 神之光标 · 框选 Shift+Del 进回收站 (6.6s)
        // =====================================================================
        private void UpdateSuperCursorRecycle(double dt)
        {
            double t = _superTimer;
            _superAura.Opacity = (t < 0.25) ? (t / 0.25) * 0.92 : (t < 5.75 ? 0.92 : Math.Max(0, 0.92 * (1.0 - (t - 5.75) / 0.6)));
            _power = Math.Max(0, 100.0 * (1.0 - t / 1.2));

            if (t < 1.30)
            {
                // Act 1: Giant cursor drags blue dashed marquee box around Target
                double p = t / 1.30;
                _cursorGroup.Opacity = 1.0;
                _marqueeRect.Opacity = (p > 0.20) ? 1.0 : 0;

                if (p < 0.20)
                {
                    double q = p / 0.20;
                    _cursorTx.X = 30 + q * 104;
                    _cursorTx.Y = 18 + q * 36;
                }
                else
                {
                    double q = (p - 0.20) / 0.80;
                    double w = Math.Max(10, q * 194);
                    double h = Math.Max(10, q * 198);
                    _marqueeRect.Width = w;
                    _marqueeRect.Height = h;
                    _cursorTx.X = 134 + w;
                    _cursorTx.Y = 54 + h;
                }
                SetHeadSprite(p < 0.5 ? "head-surprised.png" : "head-hysterical.png");
                _headTx.X = Math.Sin(t * 48.0) * 3.5;
            }
            else if (t < 2.55)
            {
                // Act 2: Pixel right-click menu pops up -> highlight "永久删除 (Shift+Del)" -> click!
                double p = (t - 1.30) / 1.25;
                _cursorGroup.Opacity = 1.0;
                _marqueeRect.Opacity = 1.0;
                _marqueeRect.Width = 194;
                _marqueeRect.Height = 198;
                _fakeCtxMenu.Opacity = 1.0;

                double targetX = 296, targetY = 158;
                if (p < 0.45)
                {
                    double q = p / 0.45;
                    _cursorTx.X = 328 + (targetX - 328) * q;
                    _cursorTx.Y = 252 + (targetY - 252) * q;
                    _fakeCtxDelRow.Background = Brushes.Transparent;
                    _fakeCtxDelTxt.Foreground = new SolidColorBrush(Color.FromRgb(185, 28, 28));
                }
                else
                {
                    _cursorTx.X = targetX;
                    _cursorTx.Y = targetY;
                    _fakeCtxDelRow.Background = new SolidColorBrush(Color.FromRgb(37, 99, 235));
                    _fakeCtxDelTxt.Foreground = Brushes.White;
                    double clickScale = (p > 0.78 && p < 0.92) ? 0.82 : 1.0;
                    _cursorSc.ScaleX = clickScale;
                    _cursorSc.ScaleY = clickScale;
                }
                SetHeadSprite("head-hysterical.png");
                _headTx.X = Math.Sin(t * 60.0) * 5.0;
            }
            else if (t < 4.55)
            {
                // Act 3: Cursor shrinks & drags Target into Recycle Bin -> lid slams & violent shake!
                double p = (t - 2.55) / 2.00;
                _marqueeRect.Opacity = 0;
                _fakeCtxMenu.Opacity = 0;
                _cursorSc.ScaleX = 1.0; _cursorSc.ScaleY = 1.0;
                _recycleBin.Opacity = 1.0;

                if (p < 0.36)
                {
                    // Dragging spinning shrinking Target as a neat desktop file icon into open bin!
                    double q = p / 0.36;
                    _cursorGroup.Opacity = 1.0;
                    _binLidRot.Angle = 44.0;
                    if (_rigRoot.Clip == null)
                        _rigRoot.Clip = new RectangleGeometry(new Rect(8, 6, 160, 194), 14, 14);
                    _dragFileCard.Opacity = 1.0;
                    double dx = q * 158.0;
                    double dy = q * 54.0 - Math.Sin(q * Math.PI) * 55.0;
                    _rigTx.X = dx;
                    _rigTx.Y = dy;
                    _rigRot.Angle = q * 420.0;
                    double sc = 1.0 - q * 0.72;
                    _rigScale.ScaleX = sc; _rigScale.ScaleY = sc;
                    _cursorTx.X = 230 + dx;
                    _cursorTx.Y = 148 + dy;
                    SetHeadSprite("head-hysterical.png");
                    _hp = Math.Max(20.0, 100.0 - q * 80.0);
                }
                else
                {
                    // Inside bin! Lid shuts, bin shakes violently, "已清空 1 个烦人对象"!
                    double q = (p - 0.36) / 0.64;
                    _rigRoot.Opacity = 0;
                    _dragFileCard.Opacity = 0;
                    _rigRoot.Clip = null;
                    _cursorGroup.Opacity = Math.Max(0, 1.0 - q * 3.0);
                    _binLidRot.Angle = 0;
                    _hp = 0;

                    if (!_superBoomFired)
                    {
                        _superBoomFired = true;
                        SpawnPixelSparks(388, 192, 16, Color.FromRgb(74, 222, 128), Color.FromRgb(253, 224, 71));
                    }

                    double shk = (q < 0.75) ? Math.Sin(t * 58.0) * 14.0 : 0;
                    _binRot.Angle = shk;
                    _binTx.Y = (q < 0.75) ? -Math.Abs(Math.Sin(t * 29.0)) * 9.0 : 0;
                    _shakeTx.X = (q < 0.45) ? (_rng.NextDouble() * 2 - 1) * 7.0 : 0;

                    _binToast.Opacity = 1.0;
                    _koText.Opacity = (q < 0.85) ? 1.0 : Math.Max(0, (1.0 - q) / 0.15);
                    double ks = (q < 0.16) ? (2.1 - (q / 0.16) * 1.1) : 1.0;
                    _koScale.ScaleX = ks; _koScale.ScaleY = ks;
                }
            }
            else if (t < 5.80)
            {
                // Act 4: Recycle bin pops open and spits bruised Target back to center!
                double p = (t - 4.55) / 1.25;
                _koText.Opacity = 0;
                _binToast.Opacity = Math.Max(0, 1.0 - p * 2.2);
                _binRot.Angle = 0; _binTx.Y = 0;
                _rigRoot.Opacity = 1.0;
                SetHeadSprite("head-blackeye.png");

                if (p < 0.42)
                {
                    double q = p / 0.42;
                    _binLidRot.Angle = 48.0;
                    _dragFileCard.Opacity = 0;
                    _rigRoot.Clip = null;
                    _rigTx.X = 158.0 * (1.0 - q);
                    _rigTx.Y = 54.0 * (1.0 - q) - Math.Sin(q * Math.PI) * 95.0;
                    _rigRot.Angle = (1.0 - q) * 360.0;
                    double sc = 0.28 + q * 0.72;
                    _rigScale.ScaleX = sc; _rigScale.ScaleY = sc;
                }
                else
                {
                    double q = (p - 0.42) / 0.58;
                    _binLidRot.Angle = 0;
                    _recycleBin.Opacity = Math.Max(0, 1.0 - q * 1.8);
                    _rigTx.X = 0; _rigTx.Y = 0; _rigRot.Angle = 0;
                    double sq = (q < 0.28) ? Math.Sin((q / 0.28) * Math.PI) : 0;
                    _rigScale.ScaleX = 1.0 + sq * 0.18;
                    _rigScale.ScaleY = 1.0 - sq * 0.18;
                    for (int i = 0; i < 3; i++)
                    {
                        _orbitStars[i].Opacity = 1.0;
                        _orbitRot[i].Angle = t * 340.0 + i * 120.0;
                    }
                }
            }
            else
            {
                CompleteSuperRecovery(dt, t - 5.80, 0.80);
            }
        }

        // =====================================================================
        // AI SUPER 4: 🗜️ /compact 上下文液压榨干机 (6.4s)
        // =====================================================================
        private void UpdateSuperCompactPress(double dt)
        {
            double t = _superTimer;
            _superAura.Opacity = (t < 0.25) ? (t / 0.25) * 0.94 : (t < 5.55 ? 0.94 : Math.Max(0, 0.94 * (1.0 - (t - 5.55) / 0.6)));
            _power = Math.Max(0, 100.0 * (1.0 - t / 1.2));

            if (t < 1.35)
            {
                // Act 1: Context 99.9% flashing alarm + /compact command + walls slide in
                double p = t / 1.35;
                _compactAlarm.Opacity = ((int)(t * 10) % 2 == 0) ? 1.0 : 0.45;
                _compactCmdBar.Opacity = (p > 0.25) ? 1.0 : 0;
                string fullCmd = "> /compact --aggressive";
                int chars = Math.Min(fullCmd.Length, Math.Max(2, (int)((p - 0.25) / 0.65 * fullCmd.Length)));
                _compactCmdTxt.Text = fullCmd.Substring(0, chars);

                _pressWallL.Opacity = 1.0;
                _pressWallR.Opacity = 1.0;
                double slide = Math.Min(1.0, p * 1.4);
                _wallLTx.X = -140.0 + slide * 140.0;
                _wallRTx.X = 140.0 - slide * 140.0;

                SetHeadSprite("head-hysterical.png");
                _headTx.X = Math.Sin(t * 50.0) * 4.5;
            }
            else if (t < 3.65)
            {
                // Act 2: Hydraulic crush to ScaleX = 0.12 + Green Token fountain!
                double p = (t - 1.35) / 2.30;
                double crush = Math.Min(1.0, p / 0.38);
                _compactAlarm.Opacity = (crush < 1.0) ? 1.0 : 0;
                _compactCmdBar.Opacity = (crush < 1.0) ? 1.0 : 0;
                _pressWallL.Opacity = 1.0;
                _pressWallR.Opacity = 1.0;

                _wallLTx.X = crush * 96.0;
                _wallRTx.X = -crush * 96.0;

                _rigScale.ScaleX = 1.0 - crush * 0.88; // down to 0.12!
                _rigScale.ScaleY = 1.0 + crush * 0.22;
                _hp = Math.Max(0, 100.0 * (1.0 - crush));

                if (crush < 1.0)
                {
                    SetHeadSprite("head-impact-up.png");
                    _shakeTx.X = (_rng.NextDouble() * 2 - 1) * 10.0;
                    _shakeTx.Y = (_rng.NextDouble() * 2 - 1) * 5.0;
                }
                else
                {
                    if (!_superBoomFired)
                    {
                        _superBoomFired = true;
                        _flashRect.Fill = new SolidColorBrush(Color.FromRgb(134, 239, 172));
                        _flashRect.Opacity = 0.72;
                        SpawnPixelSparks(230, 130, 20, Color.FromRgb(74, 222, 128), Color.FromRgb(253, 224, 71));
                    }
                    SetHeadSprite("head-blackeye.png");
                    double ft = (p - 0.38) / 0.62;
                    for (int i = 0; i < _tokenChips.Length; i++)
                    {
                        _tokenChips[i].Opacity = Math.Max(0, 1.0 - ft * 1.15);
                        _tokenChipTx[i].X = _tokenChipVX[i] * ft * 1.2;
                        _tokenChipTx[i].Y = _tokenChipVY[i] * ft * 1.2 + 220.0 * ft * ft;
                    }
                    _compactResultPill.Opacity = 1.0;
                    _koText.Opacity = (ft < 0.85) ? 1.0 : Math.Max(0, (1.0 - ft) / 0.15);
                    double ks = (ft < 0.16) ? (2.1 - (ft / 0.16) * 1.1) : 1.0;
                    _koScale.ScaleX = ks; _koScale.ScaleY = ks;
                }
            }
            else if (t < 5.60)
            {
                // Act 3: Walls retract -> skinny strip wobbles twice -> "啵!" pops back!
                double p = (t - 3.65) / 1.95;
                _koText.Opacity = 0;
                for (int i = 0; i < _tokenChips.Length; i++) _tokenChips[i].Opacity = 0;
                _compactResultPill.Opacity = Math.Max(0, 1.0 - p * 1.4);

                double retract = Math.Min(1.0, p / 0.25);
                _wallLTx.X = 96.0 - retract * 240.0;
                _wallRTx.X = -96.0 + retract * 240.0;
                _pressWallL.Opacity = Math.Max(0, 1.0 - retract);
                _pressWallR.Opacity = Math.Max(0, 1.0 - retract);

                SetHeadSprite("head-blackeye.png");
                if (p < 0.48)
                {
                    // Skinny paper strip wobbling left & right!
                    _rigScale.ScaleX = 0.12;
                    _rigScale.ScaleY = 1.22;
                    _rigRot.Angle = Math.Sin(p * Math.PI * 4.0) * 14.0;
                }
                else
                {
                    // "啵!" Elastic pop back to normal width!
                    double bp = (p - 0.48) / 0.52;
                    if (!_compactPopped)
                    {
                        _compactPopped = true;
                        SpawnPopup("啵! POP!", 230, 74, Color.FromRgb(134, 239, 172), 22);
                    }
                    _rigRot.Angle = 0;
                    double osc = Math.Exp(-bp * 5.2) * Math.Cos(bp * 16.0);
                    _rigScale.ScaleX = 1.0 - 0.88 * osc;
                    _rigScale.ScaleY = 1.0 + 0.22 * osc;
                    for (int i = 0; i < 3; i++)
                    {
                        _orbitStars[i].Opacity = 1.0;
                        _orbitRot[i].Angle = t * 320.0 + i * 120.0;
                    }
                }
            }
            else
            {
                CompleteSuperRecovery(dt, t - 5.60, 0.80);
            }
        }

        // =====================================================================
        // AI SUPER 5: 🌀 幻觉撕裂 · Temperature = 2.0 (6.4s)
        // =====================================================================
        private void UpdateSuperTempHallucination(double dt)
        {
            double t = _superTimer;
            _superAura.Opacity = (t < 0.25) ? (t / 0.25) * 0.94 : (t < 5.55 ? 0.94 : Math.Max(0, 0.94 * (1.0 - (t - 5.55) / 0.6)));
            _power = Math.Max(0, 100.0 * (1.0 - t / 1.2));

            if (t < 1.35)
            {
                // Act 1: Mini orange robot shoves Temperature slider all the way to 2.0 🔥!
                double p = t / 1.35;
                _tempPanel.Opacity = 1.0;
                _tempBot.Opacity = 1.0;
                double shove = Math.Min(1.0, p / 0.82);
                double tempVal = 0.7 + shove * 1.3;
                _tempKnobTx.X = shove * 162.0;
                _tempBotTx.X = shove * 162.0;
                _tempBotTx.Y = -Math.Abs(Math.Sin(t * 22.0)) * 5.0;
                if (shove >= 0.98)
                {
                    _tempValTxt.Text = "Temperature: 2.0 🔥 MAX OVERDRIVE!!";
                    _tempValTxt.Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113));
                }
                else
                {
                    _tempValTxt.Text = string.Format("Temperature: {0:F1}", tempVal);
                    _tempValTxt.Foreground = new SolidColorBrush(Color.FromRgb(254, 240, 138));
                }
                SetHeadSprite("head-surprised.png");
                _headTx.X = Math.Sin(t * 36.0) * 3.0;
            }
            else if (t < 4.05)
            {
                // Act 2: RGB Chromatic Split Glitch + Scanlines + 4 Absurd Hallucination Bubbles!
                double p = (t - 1.35) / 2.70;
                _tempPanel.Opacity = 1.0;
                _tempBot.Opacity = Math.Max(0, 1.0 - p * 3.0);
                _hp = Math.Max(0, 100.0 * (1.0 - p));

                // Rapid RGB chromatic ghost split!
                _glitchHeadCyan.Opacity = 0.72;
                _glitchHeadMag.Opacity = 0.72;
                double jx = 8.0 + _rng.NextDouble() * 14.0;
                double jy = (_rng.NextDouble() * 12.0 - 6.0);
                _glitchCyanTx.X = -jx; _glitchCyanTx.Y = jy;
                _glitchMagTx.X = jx; _glitchMagTx.Y = -jy;

                int faceIdx = ((int)(t * 14)) % 3;
                SetHeadSprite(faceIdx == 0 ? "head-confused.png" : (faceIdx == 1 ? "head-surprised.png" : "head-hysterical.png"));
                _headTx.X = (_rng.NextDouble() * 14.0 - 7.0);
                _headRot.Angle = (_rng.NextDouble() * 18.0 - 9.0);
                _shakeTx.X = (_rng.NextDouble() * 2 - 1) * 7.5;

                // Glitch tear bars
                for (int i = 0; i < _glitchBars.Length; i++)
                {
                    _glitchBars[i].Opacity = (_rng.NextDouble() < 0.48) ? 0.65 : 0;
                    Canvas.SetTop(_glitchBars[i], 55 + _rng.NextDouble() * 200);
                }

                // Staggered hallucination bubbles!
                for (int i = 0; i < 4; i++)
                {
                    double bt = p - i * 0.18;
                    if (bt > 0)
                    {
                        _hallucBubbles[i].Opacity = 1.0;
                        double sc = Math.Min(1.0, 0.35 + bt * 5.0);
                        _hallucSc[i].ScaleX = sc;
                        _hallucSc[i].ScaleY = sc;
                    }
                }
            }
            else if (t < 5.60)
            {
                // Act 3: Mini Retro BSOD HALLUCINATION_OVERFLOW + K.O.!
                double p = (t - 4.05) / 1.55;
                _tempPanel.Opacity = 0;
                _tempBot.Opacity = 0;
                _glitchHeadCyan.Opacity = 0;
                _glitchHeadMag.Opacity = 0;
                for (int i = 0; i < _glitchBars.Length; i++) _glitchBars[i].Opacity = 0;
                for (int i = 0; i < 4; i++) _hallucBubbles[i].Opacity = 0;

                if (!_superBoomFired)
                {
                    _superBoomFired = true;
                    _flashRect.Fill = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                    _flashRect.Opacity = 0.85;
                    SpawnPixelSparks(230, 120, 16, Color.FromRgb(56, 189, 248), Color.FromRgb(232, 121, 249));
                }

                _miniBsod.Opacity = (p < 0.88) ? 1.0 : Math.Max(0, (1.0 - p) / 0.12);
                SetHeadSprite("head-blackeye.png");
                _charredTint.Opacity = 0.85;
                _headTx.X = -5; _headTx.Y = 9; _headRot.Angle = -10;

                _koText.Opacity = (p < 0.85) ? 1.0 : Math.Max(0, (1.0 - p) / 0.15);
                double ks = (p < 0.14) ? (2.1 - (p / 0.14) * 1.1) : 1.0;
                _koScale.ScaleX = ks; _koScale.ScaleY = ks;
                for (int i = 0; i < 3; i++)
                {
                    _orbitStars[i].Opacity = 1.0;
                    _orbitRot[i].Angle = t * 340.0 + i * 120.0;
                }
            }
            else
            {
                CompleteSuperRecovery(dt, t - 5.60, 0.80);
            }
        }

        // =====================================================================
        // AI SUPER 6: 🦞 Multi-Agent · 终端子智能体协同核爆 (6.8s)
        // =====================================================================
        private void UpdateSuperMultiAgentNuke(double dt)
        {
            double t = _superTimer;
            _superAura.Opacity = (t < 0.25) ? (t / 0.25) * 0.94 : (t < 5.95 ? 0.94 : Math.Max(0, 0.94 * (1.0 - (t - 5.95) / 0.6)));
            _power = Math.Max(0, 100.0 * (1.0 - t / 1.2));

            if (t < 5.95) _maTermBox.Opacity = 1.0;

            if (t < 1.35)
            {
                // Phase 1: Planner draws red dashed targeting circle
                double p = t / 1.35;
                _maTermTxt.Text = "> agent-swarm --multi-agent --target=boss\n[Planner] Locking target coordinates...";
                _maAgents[0].Opacity = 1.0;
                _maAgentTx[0].Y = (1.0 - Math.Min(1.0, p * 3.0)) * -120.0;
                _maTargetRing.Opacity = Math.Min(1.0, p * 1.8);
                _maRingRot.Angle = t * 140.0;
                SetHeadSprite("head-surprised.png");
                _headTx.X = Math.Sin(t * 40.0) * 3.0;
            }
            else if (t < 2.55)
            {
                // Phase 2: Coder wraps green {rm -rf} / while(1) code chains!
                double p = (t - 1.35) / 1.20;
                _maTermTxt.Text = "[Planner] Target locked!\n[Coder] Binding with {rm -rf} / while(1) chains...";
                _maAgents[0].Opacity = 1.0;
                _maAgents[1].Opacity = 1.0;
                _maAgentTx[1].Y = (1.0 - Math.Min(1.0, p * 3.0)) * -120.0;
                _maTargetRing.Opacity = 1.0;
                _maRingRot.Angle = t * 180.0;

                for (int i = 0; i < 4; i++)
                {
                    _maCodeChains[i].Opacity = (p > i * 0.20) ? 1.0 : 0;
                }
                SetHeadSprite("head-hysterical.png");
                _headTx.X = Math.Sin(t * 58.0) * 5.0;
                _hp = Math.Max(65.0, 100.0 - p * 35.0);
            }
            else if (t < 3.95)
            {
                // Phase 3: Reviewer slams 5 red REJECTED ❌ stamps on Target's face!
                double p = (t - 2.55) / 1.40;
                _maTermTxt.Text = "[Coder] Target bound!\n[Reviewer] LGTM? NO!! Stamping REJECTED x5!";
                _maAgents[0].Opacity = 1.0;
                _maAgents[1].Opacity = 1.0;
                _maAgents[2].Opacity = 1.0;
                _maAgentTx[2].Y = -Math.Abs(Math.Sin(t * 16.0)) * 12.0;
                _maTargetRing.Opacity = 1.0;
                _maRingRot.Angle = t * 200.0;
                for (int i = 0; i < 4; i++) _maCodeChains[i].Opacity = 1.0;

                int activeStamps = 0;
                for (int i = 0; i < 5; i++)
                {
                    double st = p - i * 0.17;
                    if (st > 0)
                    {
                        activeStamps++;
                        _maStamps[i].Opacity = 1.0;
                        double sc = (st < 0.12) ? (1.85 - (st / 0.12) * 0.85) : 1.0;
                        _maStampSc[i].ScaleX = sc;
                        _maStampSc[i].ScaleY = sc;
                    }
                }
                bool rw = (activeStamps % 2 == 0);
                SetHeadSprite(rw ? "head-impact-r.png" : "head-impact-l.png");
                _headTx.X = rw ? 12.0 : -12.0;
                _shakeTx.X = (_rng.NextDouble() * 2 - 1) * 6.0;
                _hp = Math.Max(28.0, 65.0 - p * 37.0);
            }
            else if (t < 5.95)
            {
                // Phase 4: Deployer fires `git push --force` rocket -> Nuclear Starburst K.O.!!
                double p = (t - 3.95) / 2.00;
                _maTermTxt.Text = "[Reviewer] 5x REJECTED!\n[Deployer] git push --force --nuclear!!";
                _maAgents[0].Opacity = 0;
                _maAgents[1].Opacity = 0;
                _maAgents[2].Opacity = 0;
                _maAgents[3].Opacity = 1.0;
                _maBazooka.Opacity = 1.0;
                _maTargetRing.Opacity = (p < 0.30) ? 1.0 : 0;
                _maRingRot.Angle = t * 280.0;

                if (p < 0.28)
                {
                    // Aim & fire rocket!
                    double rp = p / 0.28;
                    _maRocket.Opacity = (rp > 0.35) ? 1.0 : 0;
                    double fly = Math.Max(0, (rp - 0.35) / 0.65);
                    _maRocketTx.X = fly * 100.0;
                    _maRocketTx.Y = -fly * 16.0;
                    SetHeadSprite("head-hysterical.png");
                    _headTx.X = Math.Sin(t * 65.0) * 5.0;
                }
                else
                {
                    // BOOM!! STARBURST NUKE!
                    double bt = (p - 0.28) / 0.72;
                    _maRocket.Opacity = 0;
                    for (int i = 0; i < 4; i++) _maCodeChains[i].Opacity = 0;
                    for (int i = 0; i < 5; i++) _maStamps[i].Opacity = Math.Max(0, 1.0 - bt * 2.5);
                    _hp = 0;

                    if (!_superBoomFired)
                    {
                        _superBoomFired = true;
                        SpawnStarBurst(230, 132, 24);
                        SpawnPixelSparks(230, 132, 28, Color.FromRgb(253, 224, 71), Color.FromRgb(249, 115, 22));
                    }

                    if (bt < 0.14)
                    {
                        _flashRect.Fill = (bt < 0.07) ? Brushes.White : new SolidColorBrush(Color.FromRgb(253, 224, 71));
                        _flashRect.Opacity = 0.94;
                    }
                    double mag = Math.Max(0, (1.0 - bt * 1.4) * 18.0);
                    _shakeTx.X = (_rng.NextDouble() * 2 - 1) * mag;
                    _shakeTx.Y = (_rng.NextDouble() * 2 - 1) * mag;

                    _megaStar.Opacity = Math.Max(0, 1.0 - bt * 1.8);
                    double ms = 0.5 + bt * 2.2;
                    _msScale.ScaleX = ms; _msScale.ScaleY = ms;
                    _msRot.Angle = bt * 420.0;

                    SetHeadSprite("head-blackeye.png");
                    _charredTint.Opacity = 0.95;
                    _headTx.X = -6; _headTx.Y = 10; _headRot.Angle = -12;

                    _koText.Opacity = (bt < 0.85) ? 1.0 : Math.Max(0, (1.0 - bt) / 0.15);
                    double ks = (bt < 0.14) ? (2.2 - (bt / 0.14) * 1.2) : 1.0;
                    _koScale.ScaleX = ks; _koScale.ScaleY = ks;
                    _koSlash.Opacity = (bt < 0.24) ? (1.0 - bt / 0.24) : 0;

                    for (int i = 0; i < 3; i++)
                    {
                        _orbitStars[i].Opacity = 1.0;
                        _orbitRot[i].Angle = t * 340.0 + i * 120.0;
                    }
                }
            }
            else
            {
                CompleteSuperRecovery(dt, t - 5.95, 0.85);
            }
        }

        // =====================================================================
        // CLASSIC 4-ACT PIXEL AGENT SWARM SUPER ART + DUAL K.O. FINISHERS (7.4s)
        // =====================================================================
        private void UpdateClassicSwarmSuper(double dt)
        {
            double t = _superTimer;

            if (t < 0.2) _superAura.Opacity = t / 0.2;
            else if (t < 6.4) _superAura.Opacity = 0.94;
            else if (t < 7.0) _superAura.Opacity = Math.Max(0, 0.94 * (1.0 - (t - 6.4) / 0.6));
            else _superAura.Opacity = 0;

            // ACT 1: ENTRANCE — Teleport Beams & 9 Bots Drop-In Surround (0..1.1s)
            if (t < 1.10)
            {
                _cmdPill.Opacity = 1.0;
                _cutInStrip.Opacity = 0;
                _comboPanel.Opacity = 0;
                SetHeadSprite(t < 0.45 ? "head-surprised.png" : "head-hysterical.png");

                double tr = (t > 0.45) ? Math.Sin(t * 58.0) * 4.5 : 0;
                _headTx.X = tr; _headTx.Y = (t > 0.45) ? 3.5 : 0; _headRot.Angle = tr * 0.7;

                for (int i = 0; i < 5; i++)
                {
                    double bt = t - i * 0.08;
                    _beams[i].Opacity = (bt > 0 && bt < 0.35) ? Math.Sin((bt / 0.35) * Math.PI) : 0;
                }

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

            // ACT 2: DIAGONAL CUT-IN STRIP + CROUCH READY (1.10..1.75s)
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

            // ACT 3: 9-BOT SWARM CHAOS BEATDOWN (1.75..3.20s)
            if (t < 3.20)
            {
                _cutInStrip.Opacity = 0;
                _power = 0;
                double st = t - 1.75;
                double prog = st / 1.45;

                int hits = Math.Min(32, 8 + (int)(prog * 25));
                _comboPanel.Opacity = 1;
                _comboNumTxt.Text = string.Format("{0} HITS!", hits);
                _comboSubTxt.Text = "AGENT SWARM RUSH!!";

                _hp = Math.Max(26.0, 26.0 + (1.0 - prog) * 58.0);

                int cycle = (int)(st / 0.14);
                bool rightWhip = (cycle % 2 == 0);
                SetHeadSprite(rightWhip ? "head-impact-r.png" : "head-impact-l.png");
                _headTx.X = rightWhip ? 20.0 : -20.0;
                _headTx.Y = -7.0;
                _headRot.Angle = rightWhip ? 18.0 : -18.0;
                _suitTx.X = rightWhip ? 4.5 : -4.5;
                _suitTx.Y = 3.5;

                _shakeTx.X = (_rng.NextDouble() * 2.0 - 1.0) * 9.0;
                _shakeTx.Y = (_rng.NextDouble() * 2.0 - 1.0) * 5.5;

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

                _starSparkL.Opacity = rightWhip ? 1.0 : 0.0;
                _ssLScale.ScaleX = 1.25; _ssLScale.ScaleY = 1.25; _ssLRot.Angle = st * 260.0;
                _starSparkR.Opacity = rightWhip ? 0.0 : 1.0;
                _ssRScale.ScaleX = 1.25; _ssRScale.ScaleY = 1.25; _ssRRot.Angle = -st * 260.0;
                return;
            }

            _starSparkL.Opacity = 0;
            _starSparkR.Opacity = 0;

            // ACT 4: DUAL K.O. FINISHER (3.20..6.60s)
            if (t < 6.60)
            {
                double ft = t - 3.20;
                if (_currentSuper == SuperArtType.SwarmBomb)
                    UpdateFinisherSelfDestruct(ft);
                else
                    UpdateFinisherFlyingKick(ft);
                return;
            }

            // ACT 5: RECOVERY (6.60..7.40s)
            CompleteSuperRecovery(dt, t - 6.60, 0.80);
        }

        private void UpdateFinisherSelfDestruct(double ft)
        {
            if (ft < 1.15)
            {
                double p = ft / 1.15;
                for (int i = 0; i < 9; i++)
                {
                    if (i == 6) { _swarmBots[i].Opacity = 0; continue; }
                    double dir = (_sbHomeX[i] < 230) ? -1.0 : 1.0;
                    _swarmBots[i].Opacity = Math.Max(0, 1.0 - p * 1.4);
                    _sbTx[i].X = dir * p * 320.0;
                    _sbTx[i].Y = -Math.Abs(Math.Sin(p * 12.0)) * 20.0;
                    _sbScale[i].ScaleX = dir;
                    _sbScale[i].ScaleY = 1.0;
                    _sbRot[i].Angle = dir * 18.0;
                }

                _bombBot.Opacity = 1;
                _bombWarn.Opacity = ((int)(ft * 14) % 2 == 0) ? 1.0 : 0.25;
                double pulse = 1.0 + p * 0.72 + Math.Sin(ft * (18.0 + p * 35.0)) * 0.14;
                _bombScale.ScaleX = pulse;
                _bombScale.ScaleY = pulse;
                _bombTx.Y = -p * 10.0;

                SetHeadSprite("head-hysterical.png");
                _headTx.X = Math.Sin(ft * 60.0) * 5.0;
                _headTx.Y = 4.0;
                _headRot.Angle = Math.Sin(ft * 60.0) * 4.0;
            }
            else if (ft < 1.90)
            {
                for (int i = 0; i < 9; i++) _swarmBots[i].Opacity = 0;
                _bombBot.Opacity = 0;
                _bombWarn.Opacity = 0;
                _hp = 0;

                double bt = (ft - 1.15) / 0.75;
                if (bt < 0.14)
                {
                    _flashRect.Fill = (bt < 0.07) ? Brushes.White : new SolidColorBrush(Color.FromRgb(253, 224, 71));
                    _flashRect.Opacity = 0.92;
                }
                else _flashRect.Opacity = 0;

                double mag = (1.0 - bt) * 18.0;
                _shakeTx.X = (_rng.NextDouble() * 2.0 - 1.0) * mag;
                _shakeTx.Y = (_rng.NextDouble() * 2.0 - 1.0) * mag;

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

                _koText.Opacity = (kt < 0.85) ? 1.0 : (1.0 - kt) / 0.15;
                double ks = (kt < 0.12) ? (2.2 - (kt / 0.12) * 1.2) : 1.02;
                _koScale.ScaleX = ks; _koScale.ScaleY = ks;
                _koSlash.Opacity = (kt < 0.28) ? (1.0 - kt / 0.28) : 0;

                for (int i = 0; i < 3; i++)
                {
                    _orbitStars[i].Opacity = 1.0;
                    _orbitRot[i].Angle = ft * 320.0 + i * 120.0;
                }
            }
        }

        private void UpdateFinisherFlyingKick(double ft)
        {
            for (int i = 0; i < 9; i++) _swarmBots[i].Opacity = 0;

            if (ft < 0.55)
            {
                double p = ft / 0.55;
                _kickerBot.Opacity = 1.0;
                SetHeadSprite("head-hysterical.png");
                _headTx.X = Math.Sin(ft * 55.0) * 4.0;
                _headTx.Y = 3.0;

                if (p < 0.65)
                {
                    _kickTx.X = 18.0;
                    _kickTx.Y = 26.0;
                    _kickScale.ScaleX = 1.12; _kickScale.ScaleY = 0.85;
                    _kickRot.Angle = -16.0;
                    _kickTrail.Opacity = 0;
                }
                else
                {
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
                double st = (ft - 0.55) / 0.80;
                _hp = 0;
                SetHeadSprite("head-impact-r.png");

                if (st < 0.14)
                {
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

                    _kickTx.X = 173.0 - fp * 110.0;
                    _kickTx.Y = -8.0 + fp * 54.0;
                    _kickScale.ScaleX = 1.0; _kickScale.ScaleY = 1.0;
                    _kickRot.Angle = 0;
                }
            }
            else if (ft < 2.65)
            {
                double vt = (ft - 1.35) / 1.30;
                _rigRoot.Opacity = 0;
                _kickerBot.Opacity = Math.Max(0, 1.0 - vt * 2.5);
                _megaStar.Opacity = 0;
                _fireSpark.Opacity = 0;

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

                _koText.Opacity = (vt < 0.85) ? 1.0 : Math.Max(0, (1.0 - vt) / 0.15);
                double ks = (vt < 0.14) ? (2.2 - (vt / 0.14) * 1.2) : 1.04;
                _koScale.ScaleX = ks; _koScale.ScaleY = ks;
                _koSlash.Opacity = (vt < 0.25) ? (1.0 - vt / 0.25) : 0;

                for (int i = 0; i < 5; i++)
                {
                    _victoryBots[i].Opacity = 1.0;
                    _vbTx[i].Y = -Math.Abs(Math.Sin(ft * 14.0 + i * 0.85)) * 18.0;
                }
            }
            else
            {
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

        #endregion
    }
}
