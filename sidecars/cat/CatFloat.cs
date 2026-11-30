using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using ShapePath = System.Windows.Shapes.Path;

namespace AntigravityCatWidget
{
    public class CatSettings
    {
        public string lang = ""; // "zh" | "en" (auto-detected from OS if empty!)
        public bool desktopVisible = true;
        public string skin = "gemini-maid"; // gemini-maid | custom
        public string customImagePath = "";
        public int sizeLevel = 10; // 1..20 -> scale 0.6..2.5 (10 => ~1.05 => ~262px)
        public bool soundEnabled = true;
        public string soundSet = "duck"; // duck (Ya1/Ya2) | fx1 (D1/D2)
        public int pressVolume = 85;
        public bool turnEndAlert = true;
        public bool turnEndSound = true;
        public string turnEndAudio = "minecraft-exp-orb.wav"; // minecraft-exp-orb.wav | task-end-a.wav | cost-default.wav
        public int turnEndVolume = 85;
        public bool bubbleOn = true;
        public bool alwaysShowBubble = false;
        public int bubbleAutoCloseSec = 5;
        public bool snapEnabled = true;
        public int snapRangeLevel = 6; // 1..15 adjustable magnetic snap distance!
        public string boundMode = "window"; // window (Antigravity window) | screen (Full desktop)
        public bool topSnapEnabled = false;
        public bool hideMenuBtn = false;
        public string anchorH = "right"; // left | right | free
        public string anchorV = "bottom"; // top | bottom | free
        public double posX = -99999;
        public double posY = -99999;
        public string nickname = "老大";
    }

    public class PoolSnapshot
    {
        public string label = "Gemini";
        public bool has5h = true;
        public bool hasWeekly = true;
        public double remainingPct = 100.0;
        public double weeklyPct = 100.0;
        public DateTime reset5hUtc = DateTime.MinValue;
        public DateTime resetWeeklyUtc = DateTime.MinValue;
        public double cycle5hCost = 0.0;

        public double PrimaryRemainingPct
        {
            get
            {
                if (has5h) return remainingPct;
                if (hasWeekly) return weeklyPct;
                return 100.0;
            }
        }

        public DateTime PrimaryResetUtc
        {
            get
            {
                if (has5h && reset5hUtc != DateTime.MinValue) return reset5hUtc;
                if (hasWeekly && resetWeeklyUtc != DateTime.MinValue) return resetWeeklyUtc;
                return reset5hUtc != DateTime.MinValue ? reset5hUtc : resetWeeklyUtc;
            }
        }
    }

    public class PairedAudioEngine
    {
        private string assetsDir;
        private Dictionary<string, MediaPlayer> players = new Dictionary<string, MediaPlayer>();
        private DispatcherTimer releaseTimer;
        private int pressStartTick = 0;
        private string activeSet = "duck";
        private double activeVol = 0.85;

        public PairedAudioEngine(string assetsPath)
        {
            this.assetsDir = assetsPath;
            releaseTimer = new DispatcherTimer();
            releaseTimer.Tick += OnReleaseTimerTick;
            WarmAll();
        }

        private MediaPlayer GetOrLoad(string fileName)
        {
            if (players.ContainsKey(fileName)) return players[fileName];
            string full = System.IO.Path.Combine(assetsDir, fileName);
            if (!File.Exists(full)) return null;
            try
            {
                MediaPlayer mp = new MediaPlayer();
                mp.Open(new Uri(full, UriKind.Absolute));
                mp.Volume = 0;
                players[fileName] = mp;
                return mp;
            }
            catch
            {
                return null;
            }
        }

        public void WarmAll()
        {
            string[] files = new string[] {
                "Ya1.mp3", "Ya2.mp3", "D1.mp3", "D2.mp3",
                "minecraft-exp-orb.wav", "task-end-a.wav", "cost-default.wav",
                "approve-default.wav", "ask-default.wav"
            };
            for (int i = 0; i < files.Length; i++) GetOrLoad(files[i]);
        }

        public void PlayPressDown(string soundSet, int volPct)
        {
            if (volPct <= 0) return;
            releaseTimer.Stop();
            activeSet = soundSet == "fx1" ? "fx1" : "duck";
            activeVol = Math.Max(0.0, Math.Min(1.0, volPct / 100.0));

            string pressFile = activeSet == "fx1" ? "D1.mp3" : "Ya1.mp3";
            MediaPlayer mp = GetOrLoad(pressFile);
            if (mp == null) return;
            try
            {
                mp.Stop();
                mp.Position = TimeSpan.Zero;
                mp.Volume = activeVol;
                mp.Play();
                pressStartTick = Environment.TickCount;
            }
            catch { }
        }

        public void PlayPressUp(int volPct)
        {
            if (volPct <= 0) return;
            activeVol = Math.Max(0.0, Math.Min(1.0, volPct / 100.0));
            string pressFile = activeSet == "fx1" ? "D1.mp3" : "Ya1.mp3";
            int heldMs = Math.Max(0, Environment.TickCount - pressStartTick);
            int pressDurMs = 190;
            MediaPlayer pressMp = GetOrLoad(pressFile);
            if (pressMp != null && pressMp.NaturalDuration.HasTimeSpan)
            {
                pressDurMs = (int)pressMp.NaturalDuration.TimeSpan.TotalMilliseconds;
            }
            // Overlap release 85ms before press ends for seamless tactile feel
            int delayMs = pressDurMs - heldMs - 85;
            if (delayMs > 18 && delayMs < 600)
            {
                releaseTimer.Stop();
                releaseTimer.Interval = TimeSpan.FromMilliseconds(delayMs);
                releaseTimer.Start();
            }
            else
            {
                FireReleaseNow();
            }
        }

        private void OnReleaseTimerTick(object sender, EventArgs e)
        {
            releaseTimer.Stop();
            FireReleaseNow();
        }

        private void FireReleaseNow()
        {
            string relFile = activeSet == "fx1" ? "D2.mp3" : "Ya2.mp3";
            MediaPlayer mp = GetOrLoad(relFile);
            if (mp == null) return;
            try
            {
                mp.Stop();
                mp.Position = TimeSpan.Zero;
                mp.Volume = activeVol;
                mp.Play();
            }
            catch { }
        }

        public void PlayOneShot(string fileName, int volPct)
        {
            if (volPct <= 0 || string.IsNullOrEmpty(fileName)) return;
            MediaPlayer mp = GetOrLoad(fileName);
            if (mp == null) return;
            try
            {
                mp.Stop();
                mp.Position = TimeSpan.Zero;
                mp.Volume = Math.Max(0.0, Math.Min(1.0, volPct / 100.0));
                mp.Play();
            }
            catch { }
        }
    }

    public class CatWindow : Window
    {
        private string pluginDir;
        private string assetsDir;
        private string dataDir;
        private string snapshotPath;
        private string settingsPath;
        private string commandPath;
        private string stateOutPath;

        private CatSettings settings = new CatSettings();
        private PairedAudioEngine audio;
        private JavaScriptSerializer json = new JavaScriptSerializer();
        private DateTime lastSettingsMtime = DateTime.MinValue;
        private DateTime lastCommandMtime = DateTime.MinValue;

        // Root layout: square N x N -> body (Q-squish origin 50% 100%) -> mascot img (right:0,bottom:0,59.45%) + pop
        private Grid rootGrid;
        private ScaleTransform rootFlipTransform;
        private Canvas bodyCanvas;
        private ScaleTransform bodySquishTransform;
        private Image catImg;

        // SVG Thought Bubble (1026 x 700 coordinate space)
        private Viewbox bubbleViewbox;
        private ShapePath bShape;
        private Ellipse bCircle1;
        private Ellipse bCircle2;
        private ScaleTransform bShapeScale;
        private ScaleTransform b1Scale;
        private ScaleTransform b2Scale;

        // Bubble inner content (counter-flipped when on left edge!)
        private Grid bubbleContentHost;
        private ScaleTransform bubbleTextFlip;

        // Page 1: Quota View (matching Screenshots 2 & 3!)
        private StackPanel quotaPanel;
        private ShapePath geminiSparkle;
        private TextBlock poolTitleText;
        private Ellipse runningDot;
        private TextBlock heroPctNum;
        private TextBlock remLblText;
        private Border barFill;
        private TextBlock subQuotaLine;
        private TextBlock resetBadgeText;
        private TextBlock countdownText;
        private StackPanel poolSwitchRow;

        // Page 2 / Turn-Cost / Random Cat Lines View
        private StackPanel randomPanel;
        private TextBlock rndLine1;
        private TextBlock rndLine2;
        private TextBlock rndLine3;

        [StructLayout(LayoutKind.Sequential)]
        private struct Win32Point
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Win32Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out Win32Point lpPoint);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out Win32Rect lpRect);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool GetLayeredWindowAttributes(IntPtr hwnd, out uint crKey, out byte bAlpha, out uint dwFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out Win32Rect pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern int GetDeviceCaps(IntPtr hdc, int nIndex);

        // Top-right 3-bar hamburger button & Popup menu (matching Screenshot 4!)
        private Border menuBtn;
        private Window menuPopupWin;
        private DateTime lastHoverUtc = DateTime.MinValue;
        private DateTime lastMenuDeactivatedUtc = DateTime.MinValue;
        private double dpiScaleX = 1.0;
        private double dpiScaleY = 1.0;

        // Animation states
        private double curSquishX = 1.0, curSquishY = 1.0;
        private double tgtSquishX = 1.0, tgtSquishY = 1.0;
        private double velSquishX = 0.0, velSquishY = 0.0;
        private double curFlipX = 1.0, tgtFlipX = 1.0;

        // Bubble staggered pop state
        private bool bubbleOpen = false;
        private double bubbleAnimSec = 0.0;
        private DateTime bubbleCloseAtUtc = DateTime.MinValue;
        private string bubbleMode = "quota"; // quota | random | cost
        private bool costBubbleActive = false;

        // Rolling number animation (700ms cubic ease-out)
        private double animStartPct = 100.0;
        private double animTargetPct = 100.0;
        private double animDisplayPct = 100.0;
        private double animElapsedMs = 700.0;

        // Live Quota Data
        private List<PoolSnapshot> pools = new List<PoolSnapshot>();
        private int activePoolIdx = 0;
        private bool agentRunning = false;
        private bool agentWaiting = false;
        private double sessionCostUsd = 0.0;
        private double latestStepCostUsd = 0.0;
        private double contextPct = 0.0;
        private double tokPerSec = 0.0;
        private DateTime lastTurnDoneUtc = DateTime.MinValue;
        private string loadedSkinKey = "";

        // Pointer / Drag state
        private bool pointerDown = false;
        private bool dragging = false;
        private Point downScreenPt;
        private double startWinLeft, startWinTop;
        private Random rng = new Random();

        // Controls inside Settings Menu for live sync & live i18n
        private Button langSelectBtn;
        private Button roleSelectBtn;
        private Button btnImportRole;
        private Slider sizeSlider;
        private TextBox sizeBox;
        private CheckBox soundChk;
        private Button soundSetBtn;
        private Button btnPreviewPress;
        private Slider volSlider;
        private TextBlock volPctText;
        private CheckBox turnAlertChk;
        private Button turnAudioBtn;
        private Button btnPreviewEnd;
        private CheckBox bubbleGlobalChk;
        private CheckBox alwaysBubbleChk;
        private Button boundModeBtn;
        private Slider snapRangeSlider;
        private TextBox snapRangeBox;
        private CheckBox snapChk;
        private CheckBox hideBtnChk;
        private Button btnLedger;
        private Button btnHideWidget;
        private Dictionary<string, TextBlock> menuRowLabels = new Dictionary<string, TextBlock>();
        private System.Windows.Forms.ToolStripItem trayMiBubble;
        private System.Windows.Forms.ToolStripItem trayMiSettings;
        private System.Windows.Forms.ToolStripItem trayMiReset;
        private System.Windows.Forms.ToolStripItem trayMiToggle;
        private Rect lastHostBounds = Rect.Empty;
        private bool hiddenByHostOcclusion = false;
        private bool prevAgyFocused = false;
        private DateTime lastTopmostReassertUtc = DateTime.MinValue;
        private IntPtr cachedAgyHwnd = IntPtr.Zero;
        private uint cachedAgyPid = 0;
        private DateTime lastHwndScanUtc = DateTime.MinValue;
        private System.Windows.Forms.NotifyIcon trayIcon = null;
        private IntPtr currentTrayHIcon = IntPtr.Zero;

        public CatWindow(string pluginRoot, string runtimeDataDir)
        {
            this.pluginDir = pluginRoot;
            this.assetsDir = System.IO.Path.Combine(pluginRoot, "assets");
            this.dataDir = runtimeDataDir;
            Directory.CreateDirectory(this.dataDir);

            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            this.snapshotPath = System.IO.Path.Combine(home, ".gemini", "antigravity", "sidecar_data", "usage-monitor", "panel", "data", "cli-status-snapshot.json");
            this.settingsPath = System.IO.Path.Combine(this.dataDir, "settings.json");
            this.commandPath = System.IO.Path.Combine(this.dataDir, "command.json");
            this.stateOutPath = System.IO.Path.Combine(this.dataDir, "desktop-state.json");
            if (File.Exists(this.commandPath))
            {
                this.lastCommandMtime = File.GetLastWriteTimeUtc(this.commandPath);
            }

            this.audio = new PairedAudioEngine(this.assetsDir);
            this.settings.lang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? "zh" : "en";
            if (this.settings.lang == "en") this.settings.nickname = "Boss";

            this.Title = "Antigravity Cat Widget";
            this.FontFamily = new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = null; // 100% click-through on transparent pixels!
            this.Topmost = true;
            this.ShowInTaskbar = false;
            this.ShowActivated = false;
            this.ResizeMode = ResizeMode.NoResize;

            // Hide from Alt+Tab, Win+Tab & Task Manager Apps list + never steal focus!
            this.SourceInitialized += delegate
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    const int GWL_EXSTYLE = -20;
                    const int WS_EX_TOOLWINDOW = 0x00000080;
                    const int WS_EX_NOACTIVATE = 0x08000000;
                    int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
                    SetWindowLong(hwnd, GWL_EXSTYLE, ex | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
                }
            };
            this.Closed += delegate { DisposeTrayIcon(); };

            DetectSystemDpi();
            BuildWidgetDOM();
            BuildSettingsPopupWindow();
            InitSystemTrayIcon();
            LoadSettingsFromDisk(true);
            ApplyBaseSizeAndSettle(true);
            RefreshTelemetry(true);

            // 60fps UI & Staggered Bubble Animation Timer
            DispatcherTimer animTimer = new DispatcherTimer();
            animTimer.Interval = TimeSpan.FromMilliseconds(16);
            animTimer.Tick += OnAnimFrame;
            animTimer.Start();

            // 1s Telemetry & Countdown Tick Timer
            DispatcherTimer syncTimer = new DispatcherTimer();
            syncTimer.Interval = TimeSpan.FromMilliseconds(1000);
            syncTimer.Tick += OnOneSecondTick;
            syncTimer.Start();

            // Pop quota bubble briefly on startup
            OpenBubble("quota", Math.Max(5, settings.bubbleAutoCloseSec));
        }

        private Color Hex(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        private bool IsEn()
        {
            return string.Equals(settings.lang, "en", StringComparison.OrdinalIgnoreCase);
        }

        private string Tr(string zh, string en)
        {
            return IsEn() ? en : zh;
        }

        private double GetScaleFromLevel(int lv)
        {
            int clamped = Math.Max(1, Math.Min(20, lv));
            // 1 -> 0.60 (150px), 10 -> 1.15 (288px), 20 -> 2.10 (525px)
            return 0.60 + (clamped - 1) * (1.50 / 19.0);
        }

        private double GetBasePixels()
        {
            return Math.Round(250.0 * GetScaleFromLevel(settings.sizeLevel));
        }

        private void DetectSystemDpi()
        {
            try
            {
                IntPtr hdc = GetDC(IntPtr.Zero);
                if (hdc != IntPtr.Zero)
                {
                    int dx = GetDeviceCaps(hdc, 88); // LOGPIXELSX
                    int dy = GetDeviceCaps(hdc, 90); // LOGPIXELSY
                    ReleaseDC(IntPtr.Zero, hdc);
                    if (dx > 0) dpiScaleX = dx / 96.0;
                    if (dy > 0) dpiScaleY = dy / 96.0;
                }
            }
            catch { }
        }

        private void BuildWidgetDOM()
        {
            rootGrid = new Grid();
            rootGrid.Background = null; // Click-through outside shapes!
            rootGrid.RenderTransformOrigin = new Point(0.5, 0.5);
            rootFlipTransform = new ScaleTransform(1.0, 1.0);
            rootGrid.RenderTransform = rootFlipTransform;
            this.Content = rootGrid;

            // Mascot body container (Q-squish anchored at bottom center 50% 100%)
            bodyCanvas = new Canvas();
            bodyCanvas.Background = null;
            bodyCanvas.RenderTransformOrigin = new Point(0.5, 1.0);
            bodySquishTransform = new ScaleTransform(1.0, 1.0);
            bodyCanvas.RenderTransform = bodySquishTransform;
            rootGrid.Children.Add(bodyCanvas);

            // 1. Cat Mascot Cut-out Image (right:0; bottom:0; width:59.45%; height:59.45%)
            catImg = new Image();
            catImg.Stretch = Stretch.Uniform;
            catImg.HorizontalAlignment = HorizontalAlignment.Right;
            catImg.VerticalAlignment = VerticalAlignment.Bottom;
            catImg.Cursor = Cursors.Hand;
            RenderOptions.SetBitmapScalingMode(catImg, BitmapScalingMode.HighQuality);
            catImg.MouseLeftButtonDown += OnMascotPointerDown;
            catImg.MouseMove += OnMascotPointerMove;
            catImg.MouseLeftButtonUp += OnMascotPointerUp;
            catImg.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                ToggleSettingsMenu();
                e.Handled = true;
            };
            bodyCanvas.Children.Add(catImg);

            // 2. SVG Thought Bubble (padded 1026 x 820 canvas with +96 top headroom so stroke & bounce NEVER clip)
            bubbleViewbox = new Viewbox();
            bubbleViewbox.Stretch = Stretch.Uniform;
            bubbleViewbox.IsHitTestVisible = false;

            Canvas svgOuterCanvas = new Canvas();
            svgOuterCanvas.Width = 1026;
            svgOuterCanvas.Height = 820;
            svgOuterCanvas.Background = null;

            Canvas svgCanvas = new Canvas();
            svgCanvas.Width = 1026;
            svgCanvas.Height = 700;
            svgCanvas.Background = null;
            Canvas.SetLeft(svgCanvas, 0);
            Canvas.SetTop(svgCanvas, 96); // +96u generous top headroom so oval stroke & spring bounce never clip!
            svgOuterCanvas.Children.Add(svgCanvas);

            // Classic comic thought-bubble frame geometry
            bShape = new ShapePath();
            bShape.Data = Geometry.Parse("M 827,248 A 373,232 0 1 0 81,246 A 373,232 0 0 0 301,465 A 57,32 10 0 0 413,484 A 373,232 0 0 0 827,248 Z");
            bShape.Fill = Brushes.White;
            bShape.Stroke = new SolidColorBrush(Hex("#203170"));
            bShape.StrokeThickness = 18;
            bShape.StrokeLineJoin = PenLineJoin.Round;
            bShape.StrokeStartLineCap = PenLineCap.Round;
            bShape.StrokeEndLineCap = PenLineCap.Round;
            bShape.Cursor = Cursors.Hand;
            bShape.RenderTransformOrigin = new Point(0.45, 0.36);
            bShapeScale = new ScaleTransform(0.7, 0.7);
            bShape.RenderTransform = bShapeScale;
            bShape.Opacity = 0.0;
            bShape.MouseLeftButtonUp += OnBubbleClicked;
            svgCanvas.Children.Add(bShape);

            // Small thought circle 1: cx=352, cy=561, rx=37.5, ry=26
            bCircle1 = new Ellipse();
            bCircle1.Width = 75;
            bCircle1.Height = 52;
            bCircle1.Fill = Brushes.White;
            bCircle1.Stroke = new SolidColorBrush(Hex("#203170"));
            bCircle1.StrokeThickness = 18;
            bCircle1.RenderTransformOrigin = new Point(0.5, 0.5);
            b1Scale = new ScaleTransform(0.7, 0.7);
            bCircle1.RenderTransform = b1Scale;
            bCircle1.Opacity = 0.0;
            Canvas.SetLeft(bCircle1, 314.5);
            Canvas.SetTop(bCircle1, 535.0);
            svgCanvas.Children.Add(bCircle1);

            // Small thought circle 2: cx=442, cy=646, rx=24.5, ry=18
            bCircle2 = new Ellipse();
            bCircle2.Width = 49;
            bCircle2.Height = 36;
            bCircle2.Fill = Brushes.White;
            bCircle2.Stroke = new SolidColorBrush(Hex("#203170"));
            bCircle2.StrokeThickness = 18;
            bCircle2.RenderTransformOrigin = new Point(0.5, 0.5);
            b2Scale = new ScaleTransform(0.7, 0.7);
            bCircle2.RenderTransform = b2Scale;
            bCircle2.Opacity = 0.0;
            Canvas.SetLeft(bCircle2, 417.5);
            Canvas.SetTop(bCircle2, 628.0);
            svgCanvas.Children.Add(bCircle2);

            // Inner Bubble Content Box centered at (454, 247), size 650 x 430
            bubbleContentHost = new Grid();
            bubbleContentHost.Width = 650;
            bubbleContentHost.Height = 430;
            bubbleContentHost.Opacity = 0.0;
            bubbleContentHost.RenderTransformOrigin = new Point(0.5, 0.5);
            bubbleTextFlip = new ScaleTransform(1.0, 1.0);
            bubbleContentHost.RenderTransform = bubbleTextFlip;
            bubbleContentHost.IsHitTestVisible = true;
            bubbleContentHost.Cursor = Cursors.Hand;
            bubbleContentHost.MouseLeftButtonUp += OnBubbleClicked;
            Canvas.SetLeft(bubbleContentHost, 129);
            Canvas.SetTop(bubbleContentHost, 32);

            BuildQuotaBubbleContent();
            BuildRandomBubbleContent();

            bubbleContentHost.Children.Add(quotaPanel);
            bubbleContentHost.Children.Add(randomPanel);
            svgCanvas.Children.Add(bubbleContentHost);

            bubbleViewbox.Child = svgOuterCanvas;
            bodyCanvas.Children.Add(bubbleViewbox);

            // 3. Top-right 3-bar Hamburger Button
            menuBtn = new Border();
            menuBtn.Width = 28;
            menuBtn.Height = 28;
            menuBtn.CornerRadius = new CornerRadius(6);
            menuBtn.Background = new SolidColorBrush(Color.FromArgb(225, 32, 49, 112)); // #203170
            menuBtn.Cursor = Cursors.Hand;
            menuBtn.HorizontalAlignment = HorizontalAlignment.Right;
            menuBtn.VerticalAlignment = VerticalAlignment.Top;
            menuBtn.Opacity = 0.0;

            StackPanel bars = new StackPanel();
            bars.VerticalAlignment = VerticalAlignment.Center;
            bars.HorizontalAlignment = HorizontalAlignment.Center;
            for (int i = 0; i < 3; i++)
            {
                Border bar = new Border();
                bar.Width = 15;
                bar.Height = 2.2;
                bar.CornerRadius = new CornerRadius(1);
                bar.Background = Brushes.White;
                bar.Margin = new Thickness(0, i == 0 ? 0 : 3.4, 0, 0);
                bars.Children.Add(bar);
            }
            menuBtn.Child = bars;
            menuBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                ToggleSettingsMenu();
                e.Handled = true;
            };
            rootGrid.Children.Add(menuBtn);
        }

        private void BuildQuotaBubbleContent()
        {
            quotaPanel = new StackPanel();
            quotaPanel.VerticalAlignment = VerticalAlignment.Center;
            quotaPanel.HorizontalAlignment = HorizontalAlignment.Center;

            // Row 1: Gemini Sparkle + "Gemini 额度" + Status Dot (Screenshot 2 & 3!)
            StackPanel titleRow = new StackPanel();
            titleRow.Orientation = Orientation.Horizontal;
            titleRow.HorizontalAlignment = HorizontalAlignment.Center;
            titleRow.Margin = new Thickness(0, 0, 0, 0);

            Canvas starCanvas = new Canvas { Width = 46, Height = 46, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
            geminiSparkle = new ShapePath();
            geminiSparkle.Data = Geometry.Parse("M 23,0 C 26,15 31,20 46,23 C 31,26 26,31 23,46 C 20,31 15,26 0,23 C 15,20 20,15 23,0 Z");
            geminiSparkle.Fill = new LinearGradientBrush(Hex("#38BDF8"), Hex("#818CF8"), 45.0);
            starCanvas.Children.Add(geminiSparkle);
            titleRow.Children.Add(starCanvas);

            poolTitleText = new TextBlock();
            poolTitleText.Text = "Gemini 额度";
            poolTitleText.FontSize = 45;
            poolTitleText.Padding = new Thickness(0, 3, 0, 1);
            poolTitleText.FontWeight = FontWeights.Bold;
            poolTitleText.Foreground = new SolidColorBrush(Hex("#2B3060"));
            poolTitleText.VerticalAlignment = VerticalAlignment.Center;
            titleRow.Children.Add(poolTitleText);

            runningDot = new Ellipse();
            runningDot.Width = 16;
            runningDot.Height = 16;
            runningDot.Fill = new SolidColorBrush(Hex("#818CF8"));
            runningDot.Margin = new Thickness(12, 4, 0, 0);
            runningDot.VerticalAlignment = VerticalAlignment.Center;
            titleRow.Children.Add(runningDot);

            quotaPanel.Children.Add(titleRow);

            // Row 2: Giant "95% 剩余" (Screenshot 2 & 3!)
            StackPanel heroRow = new StackPanel();
            heroRow.Orientation = Orientation.Horizontal;
            heroRow.HorizontalAlignment = HorizontalAlignment.Center;
            heroRow.Margin = new Thickness(0, -10, 0, 2);

            heroPctNum = new TextBlock();
            heroPctNum.Text = "100";
            heroPctNum.FontSize = 132;
            heroPctNum.Padding = new Thickness(0, 2, 0, 0);
            heroPctNum.FontWeight = FontWeights.ExtraBold;
            heroPctNum.Foreground = new SolidColorBrush(Hex("#2B3060"));
            heroRow.Children.Add(heroPctNum);

            TextBlock pctSign = new TextBlock();
            pctSign.Text = "%";
            pctSign.FontSize = 72;
            pctSign.FontWeight = FontWeights.Bold;
            pctSign.Foreground = new SolidColorBrush(Hex("#4E558E"));
            pctSign.VerticalAlignment = VerticalAlignment.Bottom;
            pctSign.Margin = new Thickness(4, 0, 10, 18);
            heroRow.Children.Add(pctSign);

            remLblText = new TextBlock();
            remLblText.Text = Tr("剩余", "left");
            remLblText.FontSize = 44;
            remLblText.Padding = new Thickness(0, 4, 0, 0);
            remLblText.FontWeight = FontWeights.Bold;
            remLblText.Foreground = new SolidColorBrush(Hex("#4E558E"));
            remLblText.VerticalAlignment = VerticalAlignment.Bottom;
            remLblText.Margin = new Thickness(0, 0, 0, 22);
            heroRow.Children.Add(remLblText);

            quotaPanel.Children.Add(heroRow);

            // Row 3: Periwinkle Progress Bar (Screenshot 2 & 3!)
            Border barTrack = new Border();
            barTrack.Width = 540;
            barTrack.Height = 21;
            barTrack.CornerRadius = new CornerRadius(10.5);
            barTrack.Background = new SolidColorBrush(Hex("#E8EAF8"));
            barTrack.Margin = new Thickness(0, 0, 0, 8);

            barFill = new Border();
            barFill.Height = 21;
            barFill.Width = 540;
            barFill.CornerRadius = new CornerRadius(10.5);
            barFill.HorizontalAlignment = HorizontalAlignment.Left;
            barFill.Background = new LinearGradientBrush(Hex("#8B93FA"), Hex("#727AF5"), 0.0);
            barTrack.Child = barFill;
            quotaPanel.Children.Add(barTrack);

            // Row 4: "5小时额度   周额度 93%" (Screenshot 2!)
            subQuotaLine = new TextBlock();
            subQuotaLine.Text = "5小时额度   周额度 100%";
            subQuotaLine.FontSize = 35;
            subQuotaLine.Padding = new Thickness(0, 2, 0, 2);
            subQuotaLine.FontWeight = FontWeights.SemiBold;
            subQuotaLine.Foreground = new SolidColorBrush(Hex("#4B5282"));
            subQuotaLine.HorizontalAlignment = HorizontalAlignment.Center;
            subQuotaLine.Margin = new Thickness(0, 0, 0, 8);
            quotaPanel.Children.Add(subQuotaLine);

            // Row 5: "[重置] 02:46:30" + Pool Switcher "< >" (Screenshot 2!)
            StackPanel resetRow = new StackPanel();
            resetRow.Orientation = Orientation.Horizontal;
            resetRow.HorizontalAlignment = HorizontalAlignment.Center;

            Border resetBadge = new Border();
            resetBadge.Background = new SolidColorBrush(Hex("#4A4F82"));
            resetBadge.CornerRadius = new CornerRadius(12);
            resetBadge.Padding = new Thickness(15, 4, 15, 5);
            resetBadge.Margin = new Thickness(0, 0, 12, 0);
            resetBadge.VerticalAlignment = VerticalAlignment.Center;
            resetBadgeText = new TextBlock();
            resetBadgeText.Text = Tr("重置", "Reset");
            resetBadgeText.FontSize = 28;
            resetBadgeText.FontWeight = FontWeights.Bold;
            resetBadgeText.Foreground = Brushes.White;
            resetBadge.Child = resetBadgeText;
            resetRow.Children.Add(resetBadge);

            countdownText = new TextBlock();
            countdownText.Text = "--:--:--";
            countdownText.FontSize = 40;
            countdownText.FontWeight = FontWeights.Bold;
            countdownText.Foreground = new SolidColorBrush(Hex("#33386B"));
            countdownText.VerticalAlignment = VerticalAlignment.Center;
            resetRow.Children.Add(countdownText);

            poolSwitchRow = new StackPanel();
            poolSwitchRow.Orientation = Orientation.Horizontal;
            poolSwitchRow.Margin = new Thickness(14, 0, 0, 0);
            poolSwitchRow.VerticalAlignment = VerticalAlignment.Center;

            Border prevBtn = BuildMiniArrowBtn("‹", -1);
            Border nextBtn = BuildMiniArrowBtn("›", 1);
            poolSwitchRow.Children.Add(prevBtn);
            poolSwitchRow.Children.Add(nextBtn);
            resetRow.Children.Add(poolSwitchRow);

            quotaPanel.Children.Add(resetRow);
        }

        private Border BuildMiniArrowBtn(string glyph, int dir)
        {
            Border b = new Border();
            b.Width = 56;
            b.Height = 44;
            b.CornerRadius = new CornerRadius(11);
            Brush normalBg = new SolidColorBrush(Hex("#EAEEFC"));
            Brush hoverBg = new SolidColorBrush(Hex("#D8E0FA"));
            b.Background = normalBg;
            b.BorderBrush = new SolidColorBrush(Hex("#C7D0F4"));
            b.BorderThickness = new Thickness(1.5);
            b.Margin = new Thickness(5, 0, 5, 0);
            b.Cursor = Cursors.Hand;
            b.MouseEnter += delegate { b.Background = hoverBg; };
            b.MouseLeave += delegate { b.Background = normalBg; };
            TextBlock t = new TextBlock();
            t.Text = glyph;
            t.FontSize = 34;
            t.FontWeight = FontWeights.Bold;
            t.Foreground = new SolidColorBrush(Hex("#464D86"));
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Margin = new Thickness(0, -4, 0, 0);
            b.Child = t;
            b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (pools.Count > 1)
                {
                    activePoolIdx = (activePoolIdx + dir + pools.Count) % pools.Count;
                    ApplyActivePoolToUI(true);
                }
                e.Handled = true; // Don't flip to random lines when switching pool!
            };
            return b;
        }

        private void BuildRandomBubbleContent()
        {
            randomPanel = new StackPanel();
            randomPanel.VerticalAlignment = VerticalAlignment.Center;
            randomPanel.HorizontalAlignment = HorizontalAlignment.Center;
            randomPanel.Visibility = Visibility.Collapsed;

            rndLine1 = new TextBlock();
            rndLine1.FontSize = 54;
            rndLine1.FontWeight = FontWeights.SemiBold;
            rndLine1.Foreground = new SolidColorBrush(Hex("#536BA9"));
            rndLine1.TextAlignment = TextAlignment.Center;
            rndLine1.TextWrapping = TextWrapping.Wrap;
            rndLine1.MaxWidth = 560;
            randomPanel.Children.Add(rndLine1);

            rndLine2 = new TextBlock();
            rndLine2.FontSize = 108;
            rndLine2.FontWeight = FontWeights.ExtraBold;
            rndLine2.Foreground = new SolidColorBrush(Hex("#536BA9"));
            rndLine2.TextAlignment = TextAlignment.Center;
            rndLine2.Margin = new Thickness(0, 4, 0, 4);
            randomPanel.Children.Add(rndLine2);

            rndLine3 = new TextBlock();
            rndLine3.FontSize = 44;
            rndLine3.FontWeight = FontWeights.Medium;
            rndLine3.Foreground = new SolidColorBrush(Hex("#9FB0D9"));
            rndLine3.TextAlignment = TextAlignment.Center;
            randomPanel.Children.Add(rndLine3);
        }

        // -------------------------------------------------------------------
        // Cat Widget Settings Popup Window
        // -------------------------------------------------------------------

        private void BuildSettingsPopupWindow()
        {
            menuPopupWin = new Window();
            menuPopupWin.FontFamily = new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
            menuPopupWin.Width = 272;
            menuPopupWin.SizeToContent = SizeToContent.Height;
            menuPopupWin.WindowStyle = WindowStyle.None;
            menuPopupWin.AllowsTransparency = true;
            menuPopupWin.Background = Brushes.Transparent;
            menuPopupWin.Topmost = true;
            menuPopupWin.ShowInTaskbar = false;
            menuPopupWin.SourceInitialized += delegate
            {
                IntPtr mHwnd = new WindowInteropHelper(menuPopupWin).Handle;
                if (mHwnd != IntPtr.Zero)
                {
                    const int GWL_EXSTYLE = -20;
                    const int WS_EX_TOOLWINDOW = 0x00000080;
                    int ex = GetWindowLong(mHwnd, GWL_EXSTYLE);
                    SetWindowLong(mHwnd, GWL_EXSTYLE, ex | WS_EX_TOOLWINDOW);
                }
            };
            menuPopupWin.Deactivated += delegate { lastMenuDeactivatedUtc = DateTime.UtcNow; menuPopupWin.Hide(); };

            Border card = new Border();
            card.Margin = new Thickness(8);
            card.CornerRadius = new CornerRadius(10);
            card.Background = new SolidColorBrush(Color.FromArgb(246, 255, 255, 255));
            card.BorderBrush = new SolidColorBrush(Color.FromArgb(95, 32, 49, 112));
            card.BorderThickness = new Thickness(1);
            card.Padding = new Thickness(12, 10, 12, 4);
            DropShadowEffect sh = new DropShadowEffect { Color = Colors.Black, BlurRadius = 16, ShadowDepth = 4, Opacity = 0.18 };
            card.Effect = sh;

            StackPanel sp = new StackPanel();
            Brush navy = new SolidColorBrush(Hex("#203170"));
            Brush softNavyBg = new SolidColorBrush(Color.FromArgb(22, 32, 49, 112));
            Brush borderNavy = new SolidColorBrush(Color.FromArgb(105, 32, 49, 112));

            // 0. 语言 / Language [ 中文 / English ]
            DockPanel rowLang = MakeMenuRow("lang", "语言", navy);
            langSelectBtn = MakeOutlineBtn("中文 / English ▾", softNavyBg, borderNavy, navy);
            langSelectBtn.Click += delegate
            {
                settings.lang = IsEn() ? "zh" : "en";
                if (settings.lang == "en" && settings.nickname == "老大") settings.nickname = "Boss";
                else if (settings.lang == "zh" && settings.nickname == "Boss") settings.nickname = "老大";
                SyncMenuControls();
                ApplyActivePoolToUI(false);
                SaveSettingsToDisk();
            };
            rowLang.Children.Add(langSelectBtn);
            sp.Children.Add(rowLang);

            // 1. 角色 [ Gemini 猫娘 ] [导入]
            DockPanel rowRole = MakeMenuRow("role", "角色", navy);
            btnImportRole = MakeNavySolidBtn("导入", 52);
            btnImportRole.Click += OnImportCustomRole;
            DockPanel.SetDock(btnImportRole, Dock.Right);
            rowRole.Children.Add(btnImportRole);

            roleSelectBtn = MakeOutlineBtn("Gemini 猫娘", softNavyBg, borderNavy, navy);
            roleSelectBtn.Margin = new Thickness(0, 0, 6, 0);
            roleSelectBtn.Click += delegate
            {
                if (settings.skin == "gemini-maid" && !string.IsNullOrEmpty(settings.customImagePath) && File.Exists(settings.customImagePath))
                {
                    settings.skin = "custom";
                }
                else
                {
                    settings.skin = "gemini-maid";
                }
                ApplySkinImage(true);
                SyncMenuControls();
                SaveSettingsToDisk();
            };
            rowRole.Children.Add(roleSelectBtn);
            sp.Children.Add(rowRole);

            // 2. 大小 [====●---] [ 10 ]
            DockPanel rowSize = MakeMenuRow("size", "大小", navy);
            sizeBox = new TextBox();
            sizeBox.Width = 38;
            sizeBox.Height = 23;
            sizeBox.FontSize = 12;
            sizeBox.Foreground = navy;
            sizeBox.BorderBrush = borderNavy;
            sizeBox.VerticalContentAlignment = VerticalAlignment.Center;
            sizeBox.TextAlignment = TextAlignment.Center;
            sizeBox.Text = settings.sizeLevel.ToString();
            sizeBox.LostFocus += delegate { CommitSizeBox(); };
            sizeBox.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Enter) CommitSizeBox(); };
            DockPanel.SetDock(sizeBox, Dock.Right);
            rowSize.Children.Add(sizeBox);

            sizeSlider = new Slider();
            sizeSlider.Minimum = 1;
            sizeSlider.Maximum = 20;
            sizeSlider.SmallChange = 1;
            sizeSlider.LargeChange = 2;
            sizeSlider.IsSnapToTickEnabled = true;
            sizeSlider.TickFrequency = 1;
            sizeSlider.Value = settings.sizeLevel;
            sizeSlider.VerticalAlignment = VerticalAlignment.Center;
            sizeSlider.Margin = new Thickness(0, 0, 8, 0);
            sizeSlider.ValueChanged += delegate
            {
                int nv = (int)Math.Round(sizeSlider.Value);
                if (nv != settings.sizeLevel)
                {
                    settings.sizeLevel = nv;
                    if (sizeBox != null) sizeBox.Text = nv.ToString();
                    ApplyBaseSizeAndSettle(false);
                    SaveSettingsToDisk();
                }
            };
            rowSize.Children.Add(sizeSlider);
            sp.Children.Add(rowSize);

            // 3. 按压音效 [✓] [ 小黄鸭 (Ya1/Ya2) ] [试听]
            DockPanel rowSound = MakeMenuRow("sound", "按压音效", navy);
            soundChk = new CheckBox { IsChecked = settings.soundEnabled, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            soundChk.Click += delegate { settings.soundEnabled = soundChk.IsChecked == true; SaveSettingsToDisk(); };
            rowSound.Children.Add(soundChk);

            btnPreviewPress = MakeNavySolidBtn("试听", 46);
            btnPreviewPress.Click += delegate
            {
                audio.PlayPressDown(settings.soundSet, Math.Max(20, settings.pressVolume));
                audio.PlayPressUp(Math.Max(20, settings.pressVolume));
            };
            DockPanel.SetDock(btnPreviewPress, Dock.Right);
            rowSound.Children.Add(btnPreviewPress);

            soundSetBtn = MakeOutlineBtn("小黄鸭 (Ya)", softNavyBg, borderNavy, navy);
            soundSetBtn.Margin = new Thickness(0, 0, 6, 0);
            soundSetBtn.Click += delegate
            {
                settings.soundSet = settings.soundSet == "duck" ? "fx1" : "duck";
                SyncMenuControls();
                audio.PlayPressDown(settings.soundSet, Math.Max(25, settings.pressVolume));
                audio.PlayPressUp(Math.Max(25, settings.pressVolume));
                SaveSettingsToDisk();
            };
            rowSound.Children.Add(soundSetBtn);
            sp.Children.Add(rowSound);

            // 4. 音效音量 [====●---] 85%
            DockPanel rowVol = MakeMenuRow("vol", "音效音量", navy);
            volPctText = new TextBlock { Width = 38, TextAlignment = TextAlignment.Right, Foreground = navy, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(volPctText, Dock.Right);
            rowVol.Children.Add(volPctText);

            volSlider = new Slider { Minimum = 0, Maximum = 100, Value = settings.pressVolume, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            volSlider.ValueChanged += delegate
            {
                int v = (int)Math.Round(volSlider.Value);
                settings.pressVolume = v;
                settings.turnEndVolume = v;
                if (volPctText != null) volPctText.Text = v.ToString() + "%";
                SaveSettingsToDisk();
            };
            rowVol.Children.Add(volSlider);
            sp.Children.Add(rowVol);

            // 5. 结束提示 [✓] [ MC经验球 ] [试听]
            DockPanel rowTurn = MakeMenuRow("turn", "结束提示", navy);
            turnAlertChk = new CheckBox { IsChecked = settings.turnEndAlert, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            turnAlertChk.Click += delegate
            {
                settings.turnEndAlert = turnAlertChk.IsChecked == true;
                settings.turnEndSound = settings.turnEndAlert;
                SaveSettingsToDisk();
            };
            rowTurn.Children.Add(turnAlertChk);

            btnPreviewEnd = MakeNavySolidBtn("试听", 46);
            btnPreviewEnd.Click += delegate { audio.PlayOneShot(settings.turnEndAudio, Math.Max(25, settings.turnEndVolume)); };
            DockPanel.SetDock(btnPreviewEnd, Dock.Right);
            rowTurn.Children.Add(btnPreviewEnd);

            turnAudioBtn = MakeOutlineBtn("MC经验球", softNavyBg, borderNavy, navy);
            turnAudioBtn.Margin = new Thickness(0, 0, 6, 0);
            turnAudioBtn.Click += delegate
            {
                if (settings.turnEndAudio == "minecraft-exp-orb.wav") settings.turnEndAudio = "task-end-a.wav";
                else if (settings.turnEndAudio == "task-end-a.wav") settings.turnEndAudio = "cost-default.wav";
                else settings.turnEndAudio = "minecraft-exp-orb.wav";
                SyncMenuControls();
                audio.PlayOneShot(settings.turnEndAudio, Math.Max(25, settings.turnEndVolume));
                SaveSettingsToDisk();
            };
            rowTurn.Children.Add(turnAudioBtn);
            sp.Children.Add(rowTurn);

            // 6. 气泡全局开关 [✓]  常驻气泡 [ ]
            DockPanel rowBubble = MakeMenuRow("bubble", "气泡开关", navy);
            bubbleGlobalChk = new CheckBox { Content = "启用 ", Foreground = navy, IsChecked = settings.bubbleOn, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            bubbleGlobalChk.Click += delegate
            {
                settings.bubbleOn = bubbleGlobalChk.IsChecked == true;
                if (!settings.bubbleOn) CloseBubbleNow();
                SaveSettingsToDisk();
            };
            rowBubble.Children.Add(bubbleGlobalChk);

            alwaysBubbleChk = new CheckBox { Content = "常驻不收起", Foreground = navy, IsChecked = settings.alwaysShowBubble, VerticalAlignment = VerticalAlignment.Center };
            alwaysBubbleChk.Click += delegate
            {
                settings.alwaysShowBubble = alwaysBubbleChk.IsChecked == true;
                if (settings.alwaysShowBubble) OpenBubble("quota", 0);
                else CloseBubbleNow();
                SaveSettingsToDisk();
            };
            rowBubble.Children.Add(alwaysBubbleChk);
            sp.Children.Add(rowBubble);

            // Separator
            Border sep = new Border { Height = 1, Background = new SolidColorBrush(Color.FromArgb(64, 32, 49, 112)), Margin = new Thickness(0, 6, 0, 5) };
            sp.Children.Add(sep);

            // 7. 磁吸范围 [ Antigravity 窗口 ▾ ]
            DockPanel rowBound = MakeMenuRow("bound", "磁吸区域", navy);
            boundModeBtn = MakeOutlineBtn("Antigravity 窗口 ▾", softNavyBg, borderNavy, navy);
            boundModeBtn.Click += delegate
            {
                settings.boundMode = settings.boundMode == "screen" ? "window" : "screen";
                lastHostBounds = Rect.Empty;
                SyncMenuControls();
                ApplyBaseSizeAndSettle(false);
                SaveSettingsToDisk();
            };
            rowBound.Children.Add(boundModeBtn);
            sp.Children.Add(rowBound);

            // 8. 磁吸距离 1-15 [====●---] [ 6 ]
            DockPanel rowSnapRange = MakeMenuRow("snapdist", "磁吸距离", navy);
            snapRangeBox = new TextBox();
            snapRangeBox.Width = 38;
            snapRangeBox.Height = 23;
            snapRangeBox.FontSize = 12;
            snapRangeBox.Foreground = navy;
            snapRangeBox.BorderBrush = borderNavy;
            snapRangeBox.VerticalContentAlignment = VerticalAlignment.Center;
            snapRangeBox.TextAlignment = TextAlignment.Center;
            snapRangeBox.Text = settings.snapRangeLevel.ToString();
            snapRangeBox.LostFocus += delegate { CommitSnapRangeBox(); };
            snapRangeBox.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Enter) CommitSnapRangeBox(); };
            DockPanel.SetDock(snapRangeBox, Dock.Right);
            rowSnapRange.Children.Add(snapRangeBox);

            snapRangeSlider = new Slider();
            snapRangeSlider.Minimum = 1;
            snapRangeSlider.Maximum = 15;
            snapRangeSlider.SmallChange = 1;
            snapRangeSlider.LargeChange = 2;
            snapRangeSlider.IsSnapToTickEnabled = true;
            snapRangeSlider.TickFrequency = 1;
            snapRangeSlider.Value = settings.snapRangeLevel;
            snapRangeSlider.VerticalAlignment = VerticalAlignment.Center;
            snapRangeSlider.Margin = new Thickness(0, 0, 8, 0);
            snapRangeSlider.ValueChanged += delegate
            {
                int nv = (int)Math.Round(snapRangeSlider.Value);
                if (nv != settings.snapRangeLevel)
                {
                    settings.snapRangeLevel = nv;
                    if (snapRangeBox != null) snapRangeBox.Text = nv.ToString();
                    SaveSettingsToDisk();
                }
            };
            rowSnapRange.Children.Add(snapRangeSlider);
            sp.Children.Add(rowSnapRange);

            // 9. 吸附与翻转 [✓]  隐藏菜单按钮 [ ]
            DockPanel rowSnap = MakeMenuRow("snap", "贴边翻转", navy);
            snapChk = new CheckBox { Content = "磁吸翻转 ", Foreground = navy, IsChecked = settings.snapEnabled, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            snapChk.Click += delegate
            {
                settings.snapEnabled = snapChk.IsChecked == true;
                if (settings.snapEnabled) SettleToQuarterZones(true);
                SaveSettingsToDisk();
            };
            rowSnap.Children.Add(snapChk);

            hideBtnChk = new CheckBox { Content = "隐藏☰键", Foreground = navy, IsChecked = settings.hideMenuBtn, VerticalAlignment = VerticalAlignment.Center };
            hideBtnChk.Click += delegate
            {
                settings.hideMenuBtn = hideBtnChk.IsChecked == true;
                UpdateMenuBtnVisibility();
                SaveSettingsToDisk();
            };
            rowSnap.Children.Add(hideBtnChk);
            sp.Children.Add(rowSnap);

            // 10. Bottom Full-Width Navy Bar
            Grid bottomBtns = new Grid { Margin = new Thickness(0, 6, 0, 2) };
            bottomBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            bottomBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6, GridUnitType.Pixel) });
            bottomBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            btnLedger = MakeNavySolidBtn("- = 弹额度泡泡 = -", 0);
            btnLedger.Height = 27;
            btnLedger.Click += delegate
            {
                menuPopupWin.Hide();
                RefreshTelemetry(false);
                OpenBubble("quota", Math.Max(6, settings.bubbleAutoCloseSec));
            };
            Grid.SetColumn(btnLedger, 0);
            bottomBtns.Children.Add(btnLedger);

            btnHideWidget = MakeOutlineBtn("暂时隐藏", softNavyBg, borderNavy, navy);
            btnHideWidget.Height = 27;
            btnHideWidget.Click += delegate
            {
                menuPopupWin.Hide();
                settings.desktopVisible = false;
                this.Hide();
                SaveSettingsToDisk();
            };
            Grid.SetColumn(btnHideWidget, 2);
            bottomBtns.Children.Add(btnHideWidget);
            sp.Children.Add(bottomBtns);

            // Version footer
            TextBlock verTxt = new TextBlock();
            verTxt.Text = "antigravity-cat-widget · v1.2.0";
            verTxt.FontSize = 9.5;
            verTxt.Foreground = navy;
            verTxt.Opacity = 0.52;
            verTxt.TextAlignment = TextAlignment.Center;
            verTxt.Margin = new Thickness(0, 2, 0, 2);
            sp.Children.Add(verTxt);

            card.Child = sp;
            menuPopupWin.Content = card;
        }

        private DockPanel MakeMenuRow(string key, string label, Brush fg)
        {
            DockPanel dp = new DockPanel();
            dp.Margin = new Thickness(0, 3.5, 0, 3.5);
            TextBlock tb = new TextBlock();
            tb.Text = label;
            tb.Width = 64;
            tb.FontSize = 12;
            tb.Foreground = fg;
            tb.VerticalAlignment = VerticalAlignment.Center;
            menuRowLabels[key] = tb;
            DockPanel.SetDock(tb, Dock.Left);
            dp.Children.Add(tb);
            return dp;
        }

        private Button MakeNavySolidBtn(string text, double width)
        {
            Button b = new Button();
            b.Content = text;
            if (width > 0) b.Width = width;
            b.Height = 24;
            b.FontSize = 12;
            b.Foreground = Brushes.White;
            b.Background = new SolidColorBrush(Hex("#203170"));
            b.BorderThickness = new Thickness(0);
            b.Cursor = Cursors.Hand;
            return b;
        }

        private Button MakeOutlineBtn(string text, Brush bg, Brush border, Brush fg)
        {
            Button b = new Button();
            b.Content = text;
            b.Height = 24;
            b.FontSize = 12;
            b.Foreground = fg;
            b.Background = bg;
            b.BorderBrush = border;
            b.BorderThickness = new Thickness(1);
            b.Cursor = Cursors.Hand;
            return b;
        }

        private void CommitSizeBox()
        {
            int v;
            if (int.TryParse(sizeBox.Text, out v))
            {
                v = Math.Max(1, Math.Min(20, v));
                settings.sizeLevel = v;
                sizeSlider.Value = v;
                sizeBox.Text = v.ToString();
                ApplyBaseSizeAndSettle(false);
                SaveSettingsToDisk();
            }
            else
            {
                sizeBox.Text = settings.sizeLevel.ToString();
            }
        }

        private void CommitSnapRangeBox()
        {
            int v;
            if (int.TryParse(snapRangeBox.Text, out v))
            {
                v = Math.Max(1, Math.Min(15, v));
                settings.snapRangeLevel = v;
                snapRangeSlider.Value = v;
                snapRangeBox.Text = v.ToString();
                SaveSettingsToDisk();
            }
            else
            {
                snapRangeBox.Text = settings.snapRangeLevel.ToString();
            }
        }

        private void OnImportCustomRole(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "透明角色图片 (*.png;*.gif;*.webp;*.jpg)|*.png;*.gif;*.webp;*.jpg";
            if (dlg.ShowDialog() == true)
            {
                settings.skin = "custom";
                settings.customImagePath = dlg.FileName;
                ApplySkinImage(true);
                SyncMenuControls();
                SaveSettingsToDisk();
            }
        }

        private void SyncMenuControls()
        {
            if (roleSelectBtn == null) return;
            if (langSelectBtn != null) langSelectBtn.Content = IsEn() ? "English ▾" : "简体中文 ▾";

            if (menuRowLabels.ContainsKey("lang")) menuRowLabels["lang"].Text = Tr("界面语言", "Language");
            if (menuRowLabels.ContainsKey("role")) menuRowLabels["role"].Text = Tr("角色", "Mascot");
            if (menuRowLabels.ContainsKey("size")) menuRowLabels["size"].Text = Tr("大小", "Size");
            if (menuRowLabels.ContainsKey("sound")) menuRowLabels["sound"].Text = Tr("按压音效", "Press SFX");
            if (menuRowLabels.ContainsKey("vol")) menuRowLabels["vol"].Text = Tr("音效音量", "Volume");
            if (menuRowLabels.ContainsKey("turn")) menuRowLabels["turn"].Text = Tr("结束提示", "Turn Alert");
            if (menuRowLabels.ContainsKey("bubble")) menuRowLabels["bubble"].Text = Tr("气泡开关", "Bubble");
            if (menuRowLabels.ContainsKey("bound")) menuRowLabels["bound"].Text = Tr("磁吸区域", "Bounds");
            if (menuRowLabels.ContainsKey("snapdist")) menuRowLabels["snapdist"].Text = Tr("磁吸距离", "Snap Dist");
            if (menuRowLabels.ContainsKey("snap")) menuRowLabels["snap"].Text = Tr("贴边翻转", "Snap/Flip");

            if (btnImportRole != null) btnImportRole.Content = Tr("导入", "Import");
            if (btnPreviewPress != null) btnPreviewPress.Content = Tr("试听", "Test");
            if (btnPreviewEnd != null) btnPreviewEnd.Content = Tr("试听", "Test");
            if (btnLedger != null) btnLedger.Content = Tr("- = 弹额度泡泡 = -", "- = Show Quota = -");
            if (btnHideWidget != null) btnHideWidget.Content = Tr("暂时隐藏", "Hide");

            if (settings.skin == "custom") roleSelectBtn.Content = Tr("自定义立绘 ▾", "Custom Sprite ▾");
            else roleSelectBtn.Content = Tr("Gemini 猫娘 ▾", "Gemini Cat ▾");

            sizeSlider.Value = settings.sizeLevel;
            sizeBox.Text = settings.sizeLevel.ToString();
            soundChk.IsChecked = settings.soundEnabled;
            soundSetBtn.Content = settings.soundSet == "fx1"
                ? Tr("默认音效 (D1/D2)", "Default (D1/D2)")
                : Tr("小黄鸭 (Ya1/Ya2)", "Rubber Duck");
            volSlider.Value = settings.pressVolume;
            volPctText.Text = settings.pressVolume.ToString() + "%";
            turnAlertChk.IsChecked = settings.turnEndAlert;

            if (settings.turnEndAudio == "task-end-a.wav") turnAudioBtn.Content = Tr("叮咚预设A", "Chime A");
            else if (settings.turnEndAudio == "cost-default.wav") turnAudioBtn.Content = Tr("消耗提示音", "Cost Chime");
            else turnAudioBtn.Content = Tr("MC经验球", "MC XP Orb");

            bubbleGlobalChk.Content = Tr("启用 ", "Enable ");
            bubbleGlobalChk.IsChecked = settings.bubbleOn;
            alwaysBubbleChk.Content = Tr("常驻不收起", "Always On");
            alwaysBubbleChk.IsChecked = settings.alwaysShowBubble;
            if (boundModeBtn != null)
            {
                boundModeBtn.Content = settings.boundMode == "screen"
                    ? Tr("全屏桌面 ▾", "Full Screen ▾")
                    : Tr("Antigravity 窗口 ▾", "Antigravity Win ▾");
            }
            if (snapRangeSlider != null) snapRangeSlider.Value = settings.snapRangeLevel;
            if (snapRangeBox != null) snapRangeBox.Text = settings.snapRangeLevel.ToString();
            snapChk.Content = Tr("磁吸翻转 ", "Snap & Flip ");
            snapChk.IsChecked = settings.snapEnabled;
            hideBtnChk.Content = Tr("隐藏☰键", "Hide ☰");
            hideBtnChk.IsChecked = settings.hideMenuBtn;

            if (remLblText != null) remLblText.Text = Tr("剩余", "left");
            if (resetBadgeText != null) resetBadgeText.Text = Tr("重置", "Reset");
            if (trayIcon != null)
            {
                trayIcon.Text = Tr("Antigravity 小猫娘 · 额度与陪伴", "Antigravity Cat · Quota & Companion");
                if (trayMiBubble != null) trayMiBubble.Text = Tr("💭 弹出额度泡泡", "💭 Show Quota Bubble");
                if (trayMiSettings != null) trayMiSettings.Text = Tr("⚙️ 打开挂件设置", "⚙️ Widget Settings");
                if (trayMiReset != null) trayMiReset.Text = Tr("📍 回到窗口右下角", "📍 Reset Position");
                if (trayMiToggle != null) trayMiToggle.Text = Tr("👁️ 显示 / 隐藏挂件", "👁️ Show / Hide Widget");
            }
        }

        private void ToggleSettingsMenu()
        {
            if (menuPopupWin.IsVisible)
            {
                menuPopupWin.Hide();
                return;
            }
            if ((DateTime.UtcNow - lastMenuDeactivatedUtc).TotalMilliseconds < 220.0)
            {
                return;
            }
            SyncMenuControls();
            menuPopupWin.Show();
            menuPopupWin.UpdateLayout();

            Rect work = SystemParameters.WorkArea;
            double mw = menuPopupWin.ActualWidth > 10 ? menuPopupWin.ActualWidth : 264;
            double mh = menuPopupWin.ActualHeight > 10 ? menuPopupWin.ActualHeight : 320;

            bool isLeft = tgtFlipX < 0;
            double targetLeft = isLeft
                ? Math.Max(work.Left + 4, this.Left + 4)
                : Math.Min(work.Right - mw - 4, this.Left + this.Width - mw);
            double targetTop = this.Top + this.Height * 0.38 - mh;
            if (targetTop < work.Top + 6) targetTop = Math.Min(work.Bottom - mh - 6, this.Top + 36);

            menuPopupWin.Left = targetLeft;
            menuPopupWin.Top = targetTop;
            menuPopupWin.Activate();
        }

        private void CheckCursorHoverZone()
        {
            if (settings.hideMenuBtn || !this.IsVisible)
            {
                menuBtn.Visibility = Visibility.Collapsed;
                return;
            }
            menuBtn.Visibility = Visibility.Visible;

            if (menuPopupWin != null && menuPopupWin.IsVisible)
            {
                lastHoverUtc = DateTime.UtcNow;
            }
            else
            {
                Win32Point pt;
                if (GetCursorPos(out pt))
                {
                    // Convert physical pixels to WPF DIPs cleanly using PresentationSource if available
                    double dipX = pt.X / dpiScaleX;
                    double dipY = pt.Y / dpiScaleY;
                    PresentationSource src = PresentationSource.FromVisual(this);
                    if (src != null && src.CompositionTarget != null)
                    {
                        Point transformed = src.CompositionTarget.TransformFromDevice.Transform(new Point(pt.X, pt.Y));
                        dipX = transformed.X;
                        dipY = transformed.Y;
                    }

                    // Lower 66% of widget box covers both the cat mascot AND the ☰ button + gap!
                    bool inCatOrBtnZone =
                        dipX >= (this.Left - 12) &&
                        dipX <= (this.Left + this.Width + 12) &&
                        dipY >= (this.Top + this.Height * 0.34) &&
                        dipY <= (this.Top + this.Height + 12);

                    if (inCatOrBtnZone)
                    {
                        lastHoverUtc = DateTime.UtcNow;
                    }
                }
            }

            bool shouldShow = (DateTime.UtcNow - lastHoverUtc).TotalMilliseconds < 500.0;
            double targetOp = shouldShow ? 1.0 : 0.0;
            menuBtn.Opacity += (targetOp - menuBtn.Opacity) * 0.35;
            menuBtn.IsHitTestVisible = menuBtn.Opacity > 0.15;
        }

        private void UpdateMenuBtnVisibility()
        {
            CheckCursorHoverZone();
        }

        // -------------------------------------------------------------------
        // Layout, Host Window Bounds, Quarter-Zone Snap & Left-Edge Mirror Flip
        // -------------------------------------------------------------------

        private Point PhysicalToDip(double px, double py)
        {
            PresentationSource src = PresentationSource.FromVisual(this);
            if (src != null && src.CompositionTarget != null)
            {
                return src.CompositionTarget.TransformFromDevice.Transform(new Point(px, py));
            }
            return new Point(px / dpiScaleX, py / dpiScaleY);
        }

        private bool IsWindowCloaked(IntPtr hWnd)
        {
            int cloaked = 0;
            if (DwmGetWindowAttribute(hWnd, 14 /* DWMWA_CLOAKED */, out cloaked, sizeof(int)) == 0)
            {
                return cloaked != 0;
            }
            return false;
        }

        private bool GetVisibleFrameDipRect(IntPtr hWnd, out Rect dipRect)
        {
            dipRect = Rect.Empty;
            Win32Rect r;
            if (DwmGetWindowAttribute(hWnd, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out r, Marshal.SizeOf(typeof(Win32Rect))) != 0)
            {
                if (!GetWindowRect(hWnd, out r)) return false;
            }
            if (r.Right - r.Left < 200 || r.Bottom - r.Top < 160) return false;
            Point tl = PhysicalToDip(r.Left, r.Top);
            Point br = PhysicalToDip(r.Right, r.Bottom);
            if (br.X <= tl.X || br.Y <= tl.Y) return false;
            dipRect = new Rect(tl, br);
            return true;
        }

        private bool IsOverlayOrShellWindow(IntPtr hWnd)
        {
            const int GWL_EXSTYLE = -20;
            const int WS_EX_TRANSPARENT = 0x00000020;
            const int WS_EX_TOOLWINDOW = 0x00000080;
            const int WS_EX_NOACTIVATE = 0x08000000;

            int ex = GetWindowLong(hWnd, GWL_EXSTYLE);
            if ((ex & WS_EX_TRANSPARENT) != 0 || (ex & WS_EX_TOOLWINDOW) != 0 || (ex & WS_EX_NOACTIVATE) != 0)
            {
                return true;
            }

            StringBuilder clsSb = new StringBuilder(128);
            GetClassName(hWnd, clsSb, clsSb.Capacity);
            string cls = clsSb.ToString();
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "SecondaryTrayWnd" || cls == "NotifyIconOverflowWindow")
            {
                return true;
            }
            return false;
        }

        private bool IsAntigravityProcess(uint pid)
        {
            if (pid == 0) return false;
            bool cached;
            if (pidIsAgyCache.TryGetValue(pid, out cached))
            {
                return cached;
            }
            if (pidIsAgyCache.Count > 512)
            {
                pidIsAgyCache.Clear();
            }

            bool match = false;
            try
            {
                Process p = Process.GetProcessById((int)pid);
                string pName = p.ProcessName ?? "";
                // Strictly verify the real Antigravity executable name — NEVER match window titles,
                // otherwise Chrome/Edge tabs mentioning "Antigravity" would be mistaken for the IDE!
                if (string.Equals(pName, "Antigravity", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(pName, "agy", StringComparison.OrdinalIgnoreCase))
                {
                    match = true;
                }
                else
                {
                    try
                    {
                        string exePath = p.MainModule != null ? (p.MainModule.FileName ?? "") : "";
                        string exeLeaf = System.IO.Path.GetFileNameWithoutExtension(exePath);
                        if (string.Equals(exeLeaf, "Antigravity", StringComparison.OrdinalIgnoreCase))
                        {
                            match = true;
                        }
                    }
                    catch { }
                }
            }
            catch
            {
                return false;
            }

            pidIsAgyCache[pid] = match;
            return match;
        }

        private bool IsValidAntigravityTopWindow(IntPtr hWnd, out uint pid, out Rect dipRect)
        {
            pid = 0;
            dipRect = Rect.Empty;
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd) || !IsWindowVisible(hWnd) || IsWindowCloaked(hWnd))
            {
                return false;
            }

            StringBuilder clsSb = new StringBuilder(128);
            GetClassName(hWnd, clsSb, clsSb.Capacity);
            if (clsSb.ToString() != "Chrome_WidgetWin_1")
            {
                return false;
            }

            GetWindowThreadProcessId(hWnd, out pid);
            if (pid == 0 || !IsAntigravityProcess(pid))
            {
                return false;
            }

            if (!IsIconic(hWnd))
            {
                if (!GetVisibleFrameDipRect(hWnd, out dipRect)) return false;
                if (dipRect.Width < 320 || dipRect.Height < 240) return false;
            }
            return true;
        }

        private Dictionary<uint, bool> pidIsAgyCache = new Dictionary<uint, bool>();

        private void ReassertTopmostNoActivate()
        {
            try
            {
                IntPtr myHwnd = new WindowInteropHelper(this).Handle;
                if (myHwnd != IntPtr.Zero)
                {
                    const uint SWP_NOSIZE = 0x0001;
                    const uint SWP_NOMOVE = 0x0002;
                    const uint SWP_NOACTIVATE = 0x0010;
                    const uint SWP_NOOWNERZORDER = 0x0200;
                    SetWindowPos(myHwnd, new IntPtr(-1), 0, 0, 0, 0,
                        SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
                    lastTopmostReassertUtc = DateTime.UtcNow;
                }
            }
            catch { }
        }

        private void ShowWidgetCleanly()
        {
            hiddenByHostOcclusion = false;
            if (!this.IsVisible)
            {
                this.Show();
                WriteDesktopState();
            }
            ReassertTopmostNoActivate();
        }

        private void HideWidgetForOcclusion()
        {
            hiddenByHostOcclusion = true;
            if (menuPopupWin != null && menuPopupWin.IsVisible)
            {
                menuPopupWin.Hide();
            }
            if (this.IsVisible)
            {
                this.Hide();
                WriteDesktopState();
            }
        }

        private IntPtr ResolveRootWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return IntPtr.Zero;
            IntPtr root = GetAncestor(hWnd, 2 /* GA_ROOT */);
            return root != IntPtr.Zero ? root : hWnd;
        }

        private void EnsureAntigravityHwnd()
        {
            IntPtr fg = GetForegroundWindow();
            IntPtr rootFg = ResolveRootWindow(fg);

            // 1. Immediate zero-latency switch if user is actively focusing an Antigravity window (including child webviews!)
            if (rootFg != IntPtr.Zero && rootFg != cachedAgyHwnd)
            {
                uint fgRootPid;
                Rect fgRootRect;
                if (IsValidAntigravityTopWindow(rootFg, out fgRootPid, out fgRootRect) && !IsIconic(rootFg))
                {
                    cachedAgyHwnd = rootFg;
                    cachedAgyPid = fgRootPid;
                    lastHostBounds = Rect.Empty;
                    return;
                }
            }

            bool cacheHealthy = cachedAgyHwnd != IntPtr.Zero
                && IsWindow(cachedAgyHwnd)
                && IsWindowVisible(cachedAgyHwnd)
                && !IsIconic(cachedAgyHwnd)
                && !IsWindowCloaked(cachedAgyHwnd)
                && IsAntigravityProcess(cachedAgyPid);

            if (cacheHealthy && (DateTime.UtcNow - lastHwndScanUtc).TotalMilliseconds < 900.0)
            {
                return;
            }
            if (!cacheHealthy && cachedAgyHwnd != IntPtr.Zero && (!IsWindow(cachedAgyHwnd) || !IsAntigravityProcess(cachedAgyPid)))
            {
                cachedAgyHwnd = IntPtr.Zero;
                cachedAgyPid = 0;
            }
            if ((DateTime.UtcNow - lastHwndScanUtc).TotalMilliseconds < 650.0 && cachedAgyHwnd != IntPtr.Zero)
            {
                return;
            }
            lastHwndScanUtc = DateTime.UtcNow;

            // EnumWindows walks in top-to-bottom Z-order: pick the topmost visible Antigravity window!
            IntPtr bestVisibleHwnd = IntPtr.Zero;
            uint bestVisiblePid = 0;
            IntPtr bestIconicHwnd = IntPtr.Zero;
            uint bestIconicPid = 0;

            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint pid;
                Rect r;
                if (!IsValidAntigravityTopWindow(hWnd, out pid, out r))
                {
                    return true;
                }

                if (hWnd == rootFg && !IsIconic(hWnd))
                {
                    bestVisibleHwnd = hWnd;
                    bestVisiblePid = pid;
                    return false;
                }

                if (IsIconic(hWnd))
                {
                    if (bestIconicHwnd == IntPtr.Zero)
                    {
                        bestIconicHwnd = hWnd;
                        bestIconicPid = pid;
                    }
                }
                else if (bestVisibleHwnd == IntPtr.Zero)
                {
                    // First visible uncloaked Antigravity window in Z-order is the frontmost one!
                    bestVisibleHwnd = hWnd;
                    bestVisiblePid = pid;
                }
                return true;
            }, IntPtr.Zero);

            IntPtr chosenHwnd = bestVisibleHwnd != IntPtr.Zero ? bestVisibleHwnd : bestIconicHwnd;
            uint chosenPid = bestVisibleHwnd != IntPtr.Zero ? bestVisiblePid : bestIconicPid;

            if (chosenHwnd != IntPtr.Zero && chosenHwnd != cachedAgyHwnd)
            {
                cachedAgyHwnd = chosenHwnd;
                cachedAgyPid = chosenPid;
                lastHostBounds = Rect.Empty;
            }
        }

        private Rect GetActiveBounds()
        {
            if (settings.boundMode == "window")
            {
                EnsureAntigravityHwnd();
                if (cachedAgyHwnd != IntPtr.Zero && IsWindow(cachedAgyHwnd) && !IsIconic(cachedAgyHwnd))
                {
                    Rect agyRect;
                    if (GetVisibleFrameDipRect(cachedAgyHwnd, out agyRect))
                    {
                        return agyRect;
                    }
                }
                if (!lastHostBounds.IsEmpty) return lastHostBounds;
            }
            return SystemParameters.WorkArea;
        }

        private bool IsAntigravityCornerOccluded(IntPtr agyHwnd, Rect agyRect)
        {
            const uint GW_HWNDPREV = 3;
            const int GWL_EXSTYLE = -20;
            const int WS_EX_TRANSPARENT = 0x00000020;
            const int WS_EX_TOOLWINDOW = 0x00000080;
            const int WS_EX_NOACTIVATE = 0x08000000;
            const int WS_EX_LAYERED = 0x00080000;
            const uint LWA_ALPHA = 0x00000002;

            bool onLeft = settings.anchorH == "left" || tgtFlipX < 0;
            double boxLeft = bubbleOpen ? (this.Left + 10) : (onLeft ? (this.Left + 4) : (this.Left + this.Width * 0.38));
            double boxRight = bubbleOpen ? (this.Left + this.Width - 10) : (onLeft ? (this.Left + this.Width * 0.62) : (this.Left + this.Width - 4));
            double boxTop = bubbleOpen ? (this.Top + 16) : (this.Top + this.Height * 0.40);
            double boxBottom = this.Top + this.Height - 4;

            if (boxRight <= boxLeft + 8 || boxBottom <= boxTop + 8)
            {
                boxLeft = this.Left + 8;
                boxRight = this.Left + this.Width - 8;
                boxTop = this.Top + 8;
                boxBottom = this.Top + this.Height - 8;
            }

            Rect rawGuard = new Rect(new Point(boxLeft, boxTop), new Point(Math.Max(boxLeft + 8, boxRight), Math.Max(boxTop + 8, boxBottom)));
            Rect innerAgy = agyRect;
            if (innerAgy.Width > 16 && innerAgy.Height > 16)
            {
                innerAgy.Inflate(-6, -6);
            }
            Rect guardRect = Rect.Intersect(rawGuard, innerAgy);
            if (guardRect.IsEmpty || guardRect.Width < 6 || guardRect.Height < 6)
            {
                guardRect = rawGuard;
            }

            int myPid = Process.GetCurrentProcess().Id;
            IntPtr cur = GetWindow(agyHwnd, GW_HWNDPREV);
            int steps = 0;

            while (cur != IntPtr.Zero && steps < 450)
            {
                steps++;
                if (IsWindowVisible(cur) && !IsIconic(cur) && !IsWindowCloaked(cur))
                {
                    StringBuilder clsSb = new StringBuilder(128);
                    GetClassName(cur, clsSb, clsSb.Capacity);
                    string cls = clsSb.ToString();

                    if (cls == "WorkerW" || cls == "Progman")
                    {
                        if (FindWindowEx(cur, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                        {
                            return true;
                        }
                    }
                    else if (cls != "Shell_TrayWnd"
                        && cls != "SecondaryTrayWnd"
                        && cls != "NotifyIconOverflowWindow"
                        && cls != "Windows.UI.Core.CoreWindow"
                        && cls != "XamlExplorerHostIslandWindow"
                        && cls != "ForegroundStaging"
                        && cls != "ApplicationManager_DesktopShellWindow")
                    {
                        int ex = GetWindowLong(cur, GWL_EXSTYLE);
                        bool isOverlay = ((ex & WS_EX_TRANSPARENT) != 0) || ((ex & WS_EX_TOOLWINDOW) != 0) || ((ex & WS_EX_NOACTIVATE) != 0);
                        if (!isOverlay && (ex & WS_EX_LAYERED) != 0)
                        {
                            uint crKey;
                            byte bAlpha;
                            uint dwFlags;
                            if (GetLayeredWindowAttributes(cur, out crKey, out bAlpha, out dwFlags))
                            {
                                if ((dwFlags & LWA_ALPHA) != 0 && bAlpha < 15)
                                {
                                    isOverlay = true; // Completely transparent layered window
                                }
                            }
                        }

                        if (!isOverlay)
                        {
                            uint wPid = 0;
                            GetWindowThreadProcessId(cur, out wPid);
                            if (wPid != 0 && wPid != (uint)myPid && !IsAntigravityProcess(wPid))
                            {
                                Rect wRect;
                                if (GetVisibleFrameDipRect(cur, out wRect))
                                {
                                    Rect inter = Rect.Intersect(wRect, guardRect);
                                    if (!inter.IsEmpty && inter.Width >= 8 && inter.Height >= 8)
                                    {
                                        return true;
                                    }
                                }
                            }
                        }
                    }
                }
                cur = GetWindow(cur, GW_HWNDPREV);
            }
            return false;
        }

        private void SyncWithHostWindowBounds()
        {
            if (!settings.desktopVisible)
            {
                if (this.IsVisible)
                {
                    if (menuPopupWin != null && menuPopupWin.IsVisible) menuPopupWin.Hide();
                    this.Hide();
                    WriteDesktopState();
                }
                return;
            }

            if (settings.boundMode != "window")
            {
                if (!this.IsVisible)
                {
                    ShowWidgetCleanly();
                }
                else if ((DateTime.UtcNow - lastTopmostReassertUtc).TotalMilliseconds > 1800.0)
                {
                    ReassertTopmostNoActivate();
                }
                return;
            }

            EnsureAntigravityHwnd();
            if (cachedAgyHwnd == IntPtr.Zero || !IsWindow(cachedAgyHwnd))
            {
                prevAgyFocused = false;
                HideWidgetForOcclusion();
                return;
            }

            if (IsIconic(cachedAgyHwnd) || !IsWindowVisible(cachedAgyHwnd) || IsWindowCloaked(cachedAgyHwnd))
            {
                prevAgyFocused = false;
                HideWidgetForOcclusion();
                return;
            }

            Rect agyRect;
            if (!GetVisibleFrameDipRect(cachedAgyHwnd, out agyRect))
            {
                return;
            }

            // IMPORTANT: Always sync widget coordinates onto agyRect BEFORE occlusion check
            // so moving/restoring Antigravity while hidden never tests stale off-window coordinates!
            if (!dragging && agyRect != lastHostBounds)
            {
                double prevL = lastHostBounds.IsEmpty ? agyRect.Left : lastHostBounds.Left;
                double prevT = lastHostBounds.IsEmpty ? agyRect.Top : lastHostBounds.Top;
                lastHostBounds = agyRect;

                if (settings.anchorH == "left") this.Left = agyRect.Left;
                else if (settings.anchorH == "right") this.Left = agyRect.Right - this.Width;
                else this.Left = Math.Max(agyRect.Left, Math.Min(agyRect.Right - this.Width, this.Left + (agyRect.Left - prevL)));

                if (settings.anchorV == "top") this.Top = agyRect.Top;
                else if (settings.anchorV == "bottom") this.Top = agyRect.Bottom - this.Height;
                else this.Top = Math.Max(agyRect.Top, Math.Min(agyRect.Bottom - this.Height, this.Top + (agyRect.Top - prevT)));

                UpdateLeftMirrorState();
            }

            IntPtr fg = GetForegroundWindow();
            IntPtr rootFg = ResolveRootWindow(fg);
            bool isAgyFocused = false;

            if (fg != IntPtr.Zero)
            {
                uint fgPid = 0;
                GetWindowThreadProcessId(fg, out fgPid);
                uint rootPid = 0;
                if (rootFg != IntPtr.Zero) GetWindowThreadProcessId(rootFg, out rootPid);

                isAgyFocused = (fg == cachedAgyHwnd)
                    || (rootFg == cachedAgyHwnd)
                    || IsAntigravityProcess(fgPid)
                    || IsAntigravityProcess(rootPid);
            }

            bool shouldShow = isAgyFocused || !IsAntigravityCornerOccluded(cachedAgyHwnd, agyRect);

            if (shouldShow)
            {
                if (!this.IsVisible)
                {
                    ShowWidgetCleanly();
                }
                else if ((!prevAgyFocused && isAgyFocused) || (DateTime.UtcNow - lastTopmostReassertUtc).TotalMilliseconds > 1800.0)
                {
                    // Periodically & on focus-gain reassert HWND_TOPMOST so DWM/Win+D/lockscreen never buries us behind Antigravity!
                    ReassertTopmostNoActivate();
                }
            }
            else
            {
                HideWidgetForOcclusion();
            }

            prevAgyFocused = isAgyFocused;
        }

        private void InitSystemTrayIcon()
        {
            try
            {
                trayIcon = new System.Windows.Forms.NotifyIcon();
                trayIcon.Text = Tr("Antigravity 小猫娘 · 额度与陪伴", "Antigravity Cat · Quota & Companion");
                UpdateTrayIconImage();
                trayIcon.Visible = true;

                System.Windows.Forms.ContextMenuStrip cms = new System.Windows.Forms.ContextMenuStrip();
                trayMiBubble = cms.Items.Add(Tr("💭 弹出额度泡泡", "💭 Show Quota Bubble"), null, delegate
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        settings.desktopVisible = true;
                        ShowWidgetCleanly();
                        RefreshTelemetry(false);
                        OpenBubble("quota", Math.Max(6, settings.bubbleAutoCloseSec));
                        SaveSettingsToDisk();
                    }));
                });
                trayMiSettings = cms.Items.Add(Tr("⚙️ 打开挂件设置", "⚙️ Widget Settings"), null, delegate
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        settings.desktopVisible = true;
                        ShowWidgetCleanly();
                        ToggleSettingsMenu();
                    }));
                });
                trayMiReset = cms.Items.Add(Tr("📍 回到窗口右下角", "📍 Reset Position"), null, delegate
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        settings.anchorH = "right";
                        settings.anchorV = "bottom";
                        settings.desktopVisible = true;
                        ApplyBaseSizeAndSettle(true);
                        ShowWidgetCleanly();
                        OpenBubble("quota", 5);
                        SaveSettingsToDisk();
                    }));
                });
                cms.Items.Add(new System.Windows.Forms.ToolStripSeparator());
                trayMiToggle = cms.Items.Add(Tr("👁️ 显示 / 隐藏挂件", "👁️ Show / Hide Widget"), null, delegate
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        settings.desktopVisible = !settings.desktopVisible;
                        if (settings.desktopVisible)
                        {
                            ShowWidgetCleanly();
                        }
                        else
                        {
                            menuPopupWin.Hide();
                            this.Hide();
                        }
                        SaveSettingsToDisk();
                    }));
                });
                trayIcon.ContextMenuStrip = cms;

                trayIcon.MouseClick += delegate(object s, System.Windows.Forms.MouseEventArgs me)
                {
                    if (me.Button == System.Windows.Forms.MouseButtons.Left)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            settings.desktopVisible = true;
                            ShowWidgetCleanly();
                            RefreshTelemetry(false);
                            OpenBubble("quota", Math.Max(6, settings.bubbleAutoCloseSec));
                            SaveSettingsToDisk();
                        }));
                    }
                };
            }
            catch { }
        }

        private void UpdateTrayIconImage()
        {
            if (trayIcon == null) return;
            try
            {
                string iconCandidate = (settings.skin == "custom" && !string.IsNullOrEmpty(settings.customImagePath) && File.Exists(settings.customImagePath))
                    ? settings.customImagePath
                    : System.IO.Path.Combine(assetsDir, "gemini-maid.png");
                if (!File.Exists(iconCandidate)) return;

                using (System.Drawing.Bitmap srcBmp = new System.Drawing.Bitmap(iconCandidate))
                using (System.Drawing.Bitmap iconBmp = new System.Drawing.Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(iconBmp))
                {
                    g.Clear(System.Drawing.Color.Transparent);
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                    g.DrawImage(srcBmp, new System.Drawing.Rectangle(0, 0, 32, 32));
                    IntPtr hIcon = iconBmp.GetHicon();
                    trayIcon.Icon = System.Drawing.Icon.FromHandle(hIcon);
                    if (currentTrayHIcon != IntPtr.Zero)
                    {
                        try { DestroyIcon(currentTrayHIcon); } catch { }
                    }
                    currentTrayHIcon = hIcon;
                }
            }
            catch { }
        }

        private void DisposeTrayIcon()
        {
            try
            {
                if (trayIcon != null)
                {
                    trayIcon.Visible = false;
                    trayIcon.Dispose();
                    trayIcon = null;
                }
                if (currentTrayHIcon != IntPtr.Zero)
                {
                    DestroyIcon(currentTrayHIcon);
                    currentTrayHIcon = IntPtr.Zero;
                }
            }
            catch { }
        }

        private void ApplySkinImage(bool force)
        {
            string path = System.IO.Path.Combine(assetsDir, "gemini-maid.png");
            if (settings.skin == "custom" && !string.IsNullOrEmpty(settings.customImagePath) && File.Exists(settings.customImagePath))
            {
                path = settings.customImagePath;
            }

            string key = settings.skin + "::" + path;
            if (!force && key == loadedSkinKey) return;
            loadedSkinKey = key;

            if (File.Exists(path))
            {
                try
                {
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                    bmp.UriSource = new Uri(path, UriKind.Absolute);
                    bmp.EndInit();
                    catImg.Source = bmp;
                }
                catch { }
            }

            Color strokeCol = Hex("#312E68");
            Brush sb = new SolidColorBrush(strokeCol);
            bShape.Stroke = sb;
            bCircle1.Stroke = sb;
            bCircle2.Stroke = sb;
            UpdateTrayIconImage();
        }

        private void ApplyBaseSizeAndSettle(bool initial)
        {
            double basePx = GetBasePixels();
            double headPad = Math.Round(basePx * (96.0 / 1026.0)); // +96u top headroom so oval stroke & spring bounce never clip!
            double winW = basePx;
            double winH = basePx + headPad;

            double oldRight = this.Left + this.Width;
            double oldBottom = this.Top + this.Height;

            this.Width = winW;
            this.Height = winH;
            bodyCanvas.Width = winW;
            bodyCanvas.Height = winH;

            // Mascot cut-out: right:0; bottom:0; width:59.45%; height:59.45% of basePx!
            double imgSize = Math.Round(basePx * 0.5945);
            catImg.Width = imgSize;
            catImg.Height = imgSize;
            Canvas.SetLeft(catImg, winW - imgSize);
            Canvas.SetTop(catImg, winH - imgSize);

            // Thought bubble container: left:0; top:0; width:100%; height: basePx * 820 / 1026 (includes +96u top headroom)
            bubbleViewbox.Width = basePx;
            bubbleViewbox.Height = basePx * (820.0 / 1026.0);
            Canvas.SetLeft(bubbleViewbox, 0);
            Canvas.SetTop(bubbleViewbox, 0);

            // Hamburger button aligned right above the cat mascot's head
            menuBtn.Margin = new Thickness(0, headPad + Math.Round(basePx * 0.4055) + 4, 4, 0);

            Rect work = GetActiveBounds();
            lastHostBounds = work;
            if (initial)
            {
                if (settings.posX > -9000 && settings.posY > -9000 && !settings.snapEnabled)
                {
                    this.Left = Math.Max(work.Left, Math.Min(work.Right - winW, settings.posX));
                    this.Top = Math.Max(work.Top - headPad, Math.Min(work.Bottom - winH, settings.posY));
                }
                else
                {
                    this.Left = settings.anchorH == "left" ? work.Left : (work.Right - winW);
                    this.Top = settings.anchorV == "top" ? work.Top : (work.Bottom - winH);
                }
            }
            else
            {
                // Corner-fixed scaling so the cat mascot stays pinned to her corner!
                if (settings.anchorH == "left") this.Left = work.Left;
                else if (settings.anchorH == "right") this.Left = work.Right - winW;
                else this.Left = Math.Max(work.Left, Math.Min(work.Right - winW, oldRight - winW));

                if (settings.anchorV == "top") this.Top = work.Top;
                else if (settings.anchorV == "bottom") this.Top = work.Bottom - winH;
                else this.Top = Math.Max(work.Top - headPad, Math.Min(work.Bottom - winH, oldBottom - winH));
            }

            UpdateLeftMirrorState();
        }

        private double GetSnapThresholdDip()
        {
            int lv = Math.Max(1, Math.Min(15, settings.snapRangeLevel));
            // 1 -> 12px (touch border to snap), 6 -> 87px, 15 -> 222px (wide magnet zone)
            return 12.0 + (lv - 1) * 15.0;
        }

        private void SettleToQuarterZones(bool save)
        {
            Rect work = GetActiveBounds();
            lastHostBounds = work;
            double thresh = GetSnapThresholdDip();

            if (settings.snapEnabled)
            {
                double distLeft = Math.Abs(this.Left - work.Left);
                double distRight = Math.Abs(work.Right - (this.Left + this.Width));
                double distBottom = Math.Abs(work.Bottom - (this.Top + this.Height));
                double distTop = Math.Abs(this.Top - work.Top);

                if (distLeft <= thresh && distLeft <= distRight)
                {
                    settings.anchorH = "left";
                    this.Left = work.Left;
                }
                else if (distRight <= thresh)
                {
                    settings.anchorH = "right";
                    this.Left = work.Right - this.Width;
                }
                else
                {
                    settings.anchorH = "free";
                    this.Left = Math.Max(work.Left, Math.Min(work.Right - this.Width, this.Left));
                }

                if (distBottom <= thresh)
                {
                    settings.anchorV = "bottom";
                    this.Top = work.Bottom - this.Height;
                }
                else if (distTop <= thresh)
                {
                    settings.anchorV = "top";
                    this.Top = work.Top;
                }
                else
                {
                    settings.anchorV = "free";
                    this.Top = Math.Max(work.Top, Math.Min(work.Bottom - this.Height, this.Top));
                }
            }
            else
            {
                settings.anchorH = "free";
                settings.anchorV = "free";
                this.Left = Math.Max(work.Left, Math.Min(work.Right - this.Width, this.Left));
                this.Top = Math.Max(work.Top, Math.Min(work.Bottom - this.Height, this.Top));
            }

            settings.posX = this.Left;
            settings.posY = this.Top;
            UpdateLeftMirrorState();
            if (save) SaveSettingsToDisk();
        }

        private void UpdateLeftMirrorState()
        {
            Rect work = GetActiveBounds();
            bool isLeft = settings.anchorH == "left" || (Math.Abs(this.Left - work.Left) < 22);
            tgtFlipX = isLeft ? -1.0 : 1.0;
            bubbleTextFlip.ScaleX = isLeft ? -1.0 : 1.0;
        }

        // -------------------------------------------------------------------
        // Pointer Interaction: Press Q-弹 + Paired Audio + Click / Drag
        // -------------------------------------------------------------------

        private void OnMascotPointerDown(object sender, MouseButtonEventArgs e)
        {
            pointerDown = true;
            dragging = false;
            downScreenPt = this.PointToScreen(e.GetPosition(this));
            startWinLeft = this.Left;
            startWinTop = this.Top;
            catImg.CaptureMouse();

            // Bottom-anchored Q-squish: scaleX(1.055) scaleY(0.875)
            tgtSquishX = 1.055;
            tgtSquishY = 0.875;

            if (settings.soundEnabled)
            {
                audio.PlayPressDown(settings.soundSet, settings.pressVolume);
            }
            e.Handled = true;
        }

        private void OnMascotPointerMove(object sender, MouseEventArgs e)
        {
            if (!pointerDown) return;
            Point cur = this.PointToScreen(e.GetPosition(this));
            double dx = cur.X - downScreenPt.X;
            double dy = cur.Y - downScreenPt.Y;
            if (!dragging && (dx * dx + dy * dy) >= 9.0) // > 3px threshold (CLICK_SQ = 9)
            {
                dragging = true;
                tgtSquishX = 1.0;
                tgtSquishY = 1.0;
            }
            if (dragging)
            {
                Rect work = GetActiveBounds();
                this.Left = Math.Max(work.Left, Math.Min(work.Right - this.Width, startWinLeft + dx));
                this.Top = Math.Max(work.Top, Math.Min(work.Bottom - this.Height, startWinTop + dy));
                UpdateLeftMirrorState();
            }
        }

        private void OnMascotPointerUp(object sender, MouseButtonEventArgs e)
        {
            if (!pointerDown) return;
            pointerDown = false;
            catImg.ReleaseMouseCapture();

            // Overshoot spring rebound back to (1, 1)
            tgtSquishX = 1.0;
            tgtSquishY = 1.0;
            velSquishX = -0.04;
            velSquishY = 0.085;

            if (settings.soundEnabled)
            {
                audio.PlayPressUp(settings.pressVolume);
            }

            if (dragging)
            {
                SettleToQuarterZones(true);
            }
            else
            {
                // Clicked the cat mascot! Refresh telemetry & pop open Quota Bubble!
                RefreshTelemetry(false);
                costBubbleActive = false;
                OpenBubble("quota", settings.bubbleAutoCloseSec);
            }
            e.Handled = true;
        }

        private void OnBubbleClicked(object sender, MouseButtonEventArgs e)
        {
            if (!bubbleOpen) return;
            if (costBubbleActive || bubbleMode == "cost")
            {
                costBubbleActive = false;
                if (!settings.alwaysShowBubble) CloseBubbleNow();
                else OpenBubble("quota", 0);
            }
            else if (bubbleMode == "quota")
            {
                // First click on open quota bubble -> switch to fun cat-maid random line!
                PickAndShowRandomLine();
                bubbleMode = "random";
                quotaPanel.Visibility = Visibility.Collapsed;
                randomPanel.Visibility = Visibility.Visible;
            }
            else
            {
                // Second click -> close bubble (or return to quota if pinned)
                if (!settings.alwaysShowBubble) CloseBubbleNow();
                else
                {
                    bubbleMode = "quota";
                    randomPanel.Visibility = Visibility.Collapsed;
                    quotaPanel.Visibility = Visibility.Visible;
                }
            }
            e.Handled = true;
        }

        private void PickAndShowRandomLine()
        {
            int roll = rng.Next(39);
            rndLine1.Visibility = Visibility.Visible;
            rndLine2.Visibility = Visibility.Visible;
            rndLine3.Visibility = Visibility.Visible;

            if (roll < 15)
            {
                rndLine1.Text = Tr("本会话累计消耗:", "Session Usage:");
                rndLine2.Text = string.Format("${0:0.00}", sessionCostUsd);
                rndLine2.Foreground = new SolidColorBrush(Hex("#3B529E"));
                rndLine3.Text = IsEn()
                    ? string.Format("Context {0:0.0}%", contextPct)
                    : string.Format("上下文占用 {0:0.0}%", contextPct);
            }
            else if (roll < 23)
            {
                rndLine1.Visibility = Visibility.Collapsed;
                rndLine2.Text = rng.Next(2) == 0 ? Tr("好模型... ↓", "Good model... ↓") : Tr("好猫娘... ↓", "Good kitty... ↓");
                rndLine2.Foreground = new SolidColorBrush(Hex("#536BA9"));
                rndLine3.Visibility = Visibility.Collapsed;
            }
            else if (roll < 32)
            {
                string[] lines = IsEn()
                    ? new string[] {
                        "Headpats = zero bugs ✨",
                        "Meow~ Plenty of quota left!",
                        "Why are humans still awake...",
                        "Brb stealing cat treats 🐾",
                        "Time to get some rest~",
                        "Zero context tokens wasted~"
                    }
                    : new string[] {
                        "摸摸猫耳朵，代码零 Bug ✨",
                        "喵呜～额度还很充足哦",
                        "不知道人类熬夜在干嘛…",
                        "我去偷吃小鱼干啦 🐾",
                        "早点休息别熬夜啦～",
                        "零上下文 Token 消耗喵～"
                    };
                rndLine1.Text = lines[rng.Next(lines.Length)];
                rndLine1.FontSize = 56;
                rndLine2.Visibility = Visibility.Collapsed;
                rndLine3.Visibility = Visibility.Collapsed;
                return;
            }
            else if (roll < 36)
            {
                string[] lines = IsEn()
                    ? new string[] { "Token burner!", "Token freedom!", "Purr-fect power~" }
                    : new string[] { "大烧货！", "Token 自由！", "满血复活喵～" };
                rndLine1.Visibility = Visibility.Collapsed;
                rndLine2.Text = lines[rng.Next(lines.Length)];
                rndLine2.Foreground = new SolidColorBrush(Hex("#536BA9"));
                rndLine3.Visibility = Visibility.Collapsed;
            }
            else
            {
                rndLine1.Visibility = Visibility.Collapsed;
                rndLine2.Text = Tr("喵呜...", "Meow...");
                rndLine2.Foreground = new SolidColorBrush(Hex("#536BA9"));
                rndLine3.Visibility = Visibility.Collapsed;
            }
            rndLine1.FontSize = 52;
        }

        // -------------------------------------------------------------------
        // Staggered Bubble Open / Close State Machine
        // -------------------------------------------------------------------

        private void OpenBubble(string mode, int autoCloseSeconds)
        {
            if (!settings.bubbleOn) return;
            bubbleMode = mode;
            if (mode == "quota")
            {
                quotaPanel.Visibility = Visibility.Visible;
                randomPanel.Visibility = Visibility.Collapsed;
            }
            else
            {
                quotaPanel.Visibility = Visibility.Collapsed;
                randomPanel.Visibility = Visibility.Visible;
            }

            if (!bubbleOpen)
            {
                bubbleOpen = true;
                bubbleAnimSec = 0.0;
            }
            bubbleViewbox.IsHitTestVisible = true;
            if (settings.alwaysShowBubble || autoCloseSeconds <= 0)
            {
                bubbleCloseAtUtc = DateTime.MaxValue;
            }
            else
            {
                bubbleCloseAtUtc = DateTime.UtcNow.AddSeconds(autoCloseSeconds);
            }
        }

        private void CloseBubbleNow()
        {
            bubbleOpen = false;
            costBubbleActive = false;
            bubbleViewbox.IsHitTestVisible = false;
            bubbleCloseAtUtc = DateTime.MinValue;
        }

        private double StepEase(double t)
        {
            double c = Math.Max(0.0, Math.Min(1.0, t));
            return 1.0 - Math.Pow(1.0 - c, 3.0);
        }

        private void OnAnimFrame(object sender, EventArgs e)
        {
            SyncWithHostWindowBounds();
            CheckCursorHoverZone();

            // 1. Q-squish spring (cubic-bezier(.34, 1.56, .64, 1) feel)
            double k = 0.28;
            double damp = 0.72;
            velSquishX = (velSquishX + (tgtSquishX - curSquishX) * k) * damp;
            velSquishY = (velSquishY + (tgtSquishY - curSquishY) * k) * damp;
            curSquishX += velSquishX;
            curSquishY += velSquishY;
            bodySquishTransform.ScaleX = curSquishX;
            bodySquishTransform.ScaleY = curSquishY;

            // 2. Smooth Left-Edge Mirror Flip (0.3s ease)
            curFlipX += (tgtFlipX - curFlipX) * 0.22;
            rootFlipTransform.ScaleX = Math.Abs(curFlipX) < 0.05 ? 0.05 : curFlipX;

            // 3. Staggered Thought-Bubble Pop Animation (b2 @ 0s -> b1 @ 0.13s -> bshape @ 0.26s -> text @ 0.36s!)
            if (bubbleOpen)
            {
                if (!settings.alwaysShowBubble && DateTime.UtcNow > bubbleCloseAtUtc)
                {
                    CloseBubbleNow();
                }
                else
                {
                    bubbleAnimSec = Math.Min(0.60, bubbleAnimSec + 0.016);
                }
            }
            else
            {
                bubbleAnimSec = Math.Max(0.0, bubbleAnimSec - 0.022);
            }

            double p2 = StepEase((bubbleAnimSec - 0.00) / 0.18);
            double p1 = StepEase((bubbleAnimSec - 0.11) / 0.18);
            double pBig = StepEase((bubbleAnimSec - 0.22) / 0.20);
            double pTxt = StepEase((bubbleAnimSec - 0.32) / 0.16);

            bCircle2.Opacity = p2;
            b2Scale.ScaleX = 0.7 + 0.3 * p2;
            b2Scale.ScaleY = 0.7 + 0.3 * p2;

            bCircle1.Opacity = p1;
            b1Scale.ScaleX = 0.7 + 0.3 * p1;
            b1Scale.ScaleY = 0.7 + 0.3 * p1;

            bShape.Opacity = pBig;
            bShapeScale.ScaleX = 0.7 + 0.3 * pBig;
            bShapeScale.ScaleY = 0.7 + 0.3 * pBig;

            bubbleContentHost.Opacity = pTxt;

            // 4. 700ms Cubic Ease-Out Rolling Number Animation
            if (animElapsedMs < 700.0)
            {
                animElapsedMs = Math.Min(700.0, animElapsedMs + 16.0);
                double prog = StepEase(animElapsedMs / 700.0);
                animDisplayPct = animStartPct + (animTargetPct - animStartPct) * prog;
                RenderQuotaNumbers();
            }
        }

        private void StartRollingPct(double newPct, bool instant)
        {
            if (instant || Math.Abs(newPct - animDisplayPct) < 0.2)
            {
                animStartPct = newPct;
                animTargetPct = newPct;
                animDisplayPct = newPct;
                animElapsedMs = 700.0;
                RenderQuotaNumbers();
            }
            else
            {
                animStartPct = animDisplayPct;
                animTargetPct = newPct;
                animElapsedMs = 0.0;
            }
        }

        private void RenderQuotaNumbers()
        {
            int rounded = (int)Math.Round(animDisplayPct);
            heroPctNum.Text = rounded.ToString();

            double fillW = Math.Max(16.0, Math.Min(540.0, 540.0 * (animDisplayPct / 100.0)));
            barFill.Width = fillW;
            if (animDisplayPct < 20.0)
                barFill.Background = new LinearGradientBrush(Hex("#F87171"), Hex("#DC2626"), 0.0);
            else
                barFill.Background = new LinearGradientBrush(Hex("#8B93FA"), Hex("#727AF5"), 0.0);
        }

        private void ApplyActivePoolToUI(bool animate)
        {
            if (pools.Count == 0) return;
            if (activePoolIdx >= pools.Count) activePoolIdx = 0;
            PoolSnapshot p = pools[activePoolIdx];

            poolTitleText.Text = IsEn() ? (p.label + " Quota") : (p.label + " 额度");
            if (remLblText != null) remLblText.Text = Tr("剩余", "left");
            if (resetBadgeText != null) resetBadgeText.Text = Tr("重置", "Reset");

            if (p.has5h && p.hasWeekly)
            {
                subQuotaLine.Text = IsEn()
                    ? string.Format("5h Pool    Weekly {0:0}%", p.weeklyPct)
                    : string.Format("5小时额度    周额度 {0:0}%", p.weeklyPct);
            }
            else if (!p.has5h && p.hasWeekly)
            {
                subQuotaLine.Text = Tr("周额度 · 无5小时限制", "Weekly Quota · No 5h Limit");
            }
            else if (p.has5h && !p.hasWeekly)
            {
                subQuotaLine.Text = Tr("5小时额度 · 无周额度限制", "5h Quota · No Weekly Limit");
            }
            else
            {
                subQuotaLine.Text = Tr("无额度限制", "No Quota Limit");
            }

            poolSwitchRow.Visibility = pools.Count > 1 ? Visibility.Visible : Visibility.Collapsed;

            UpdateResetCountdownText(p.PrimaryResetUtc);
            StartRollingPct(p.PrimaryRemainingPct, !animate);
        }

        private void UpdateResetCountdownText(DateTime resetUtc)
        {
            if (resetUtc == DateTime.MinValue)
            {
                countdownText.FontSize = 40;
                countdownText.Text = "--:--:--";
                return;
            }
            TimeSpan rem = resetUtc - DateTime.UtcNow;
            if (rem.TotalSeconds <= 0)
            {
                countdownText.FontSize = 40;
                countdownText.Text = "00:00:00";
                return;
            }
            if (rem.TotalHours >= 24.0)
            {
                int days = (int)rem.TotalDays;
                countdownText.FontSize = 34;
                countdownText.Text = IsEn()
                    ? string.Format("{0}d {1:00}:{2:00}:{3:00}", days, rem.Hours, rem.Minutes, rem.Seconds)
                    : string.Format("{0}天 {1:00}:{2:00}:{3:00}", days, rem.Hours, rem.Minutes, rem.Seconds);
                return;
            }
            countdownText.FontSize = 40;
            int h = (int)rem.TotalHours;
            countdownText.Text = string.Format("{0:00}:{1:00}:{2:00}", h, rem.Minutes, rem.Seconds);
        }

        // -------------------------------------------------------------------
        // Telemetry & Sidecar Sync
        // -------------------------------------------------------------------

        private void OnOneSecondTick(object sender, EventArgs e)
        {
            LoadSettingsFromDisk(false);
            CheckCommandsFromDisk();
            RefreshTelemetry(false);
            if (pools.Count > 0 && activePoolIdx < pools.Count)
            {
                UpdateResetCountdownText(pools[activePoolIdx].PrimaryResetUtc);
            }
        }

        private void RefreshTelemetry(bool initial)
        {
            try
            {
                string fallbackSnap = System.IO.Path.Combine(this.dataDir, "fallback-snapshot.json");
                string activeSnap = File.Exists(snapshotPath) ? snapshotPath : fallbackSnap;
                if (!File.Exists(activeSnap)) return;

                string raw = File.ReadAllText(activeSnap, Encoding.UTF8);
                Dictionary<string, object> root = json.Deserialize<Dictionary<string, object>>(raw);
                if (root == null) return;

                bool prevRunning = agentRunning;
                bool prevWaiting = agentWaiting;

                int runCnt = root.ContainsKey("runningCount") ? Convert.ToInt32(root["runningCount"]) : 0;
                agentRunning = runCnt > 0;
                agentWaiting = root.ContainsKey("hasWaiting") && Convert.ToBoolean(root["hasWaiting"]);

                runningDot.Fill = agentWaiting
                    ? new SolidColorBrush(Hex("#F59E0B"))
                    : (agentRunning ? new SolidColorBrush(Hex("#38BDF8")) : new SolidColorBrush(Hex("#818CF8")));

                if (root.ContainsKey("quotas") && root["quotas"] is Dictionary<string, object>)
                {
                    Dictionary<string, object> q = (Dictionary<string, object>)root["quotas"];
                    Dictionary<string, object> fbWeekly = (q.ContainsKey("weekly") && q["weekly"] is Dictionary<string, object>)
                        ? (Dictionary<string, object>)q["weekly"]
                        : null;
                    List<PoolSnapshot> nextPools = new List<PoolSnapshot>();

                    if (q.ContainsKey("pools") && q["pools"] is System.Collections.ArrayList)
                    {
                        System.Collections.ArrayList arr = (System.Collections.ArrayList)q["pools"];
                        for (int i = 0; i < arr.Count; i++)
                        {
                            if (arr[i] is Dictionary<string, object>)
                            {
                                nextPools.Add(ParsePool((Dictionary<string, object>)arr[i], i == 0 ? fbWeekly : null));
                            }
                        }
                    }
                    else if (q.ContainsKey("activePool") && q["activePool"] is Dictionary<string, object>)
                    {
                        nextPools.Add(ParsePool((Dictionary<string, object>)q["activePool"], fbWeekly));
                    }

                    if (nextPools.Count > 0)
                    {
                        pools = nextPools;
                        if (!costBubbleActive) ApplyActivePoolToUI(!initial);
                    }
                }

                if (root.ContainsKey("activeConversation") && root["activeConversation"] is Dictionary<string, object>)
                {
                    Dictionary<string, object> conv = (Dictionary<string, object>)root["activeConversation"];
                    if (conv.ContainsKey("usedPct") && conv["usedPct"] != null) contextPct = Convert.ToDouble(conv["usedPct"]);
                    if (conv.ContainsKey("latestTokPerSec") && conv["latestTokPerSec"] != null) tokPerSec = Convert.ToDouble(conv["latestTokPerSec"]);
                    if (conv.ContainsKey("sessionCostUsd") && conv["sessionCostUsd"] != null) sessionCostUsd = Convert.ToDouble(conv["sessionCostUsd"]);
                    if (conv.ContainsKey("latestStepCostUsd") && conv["latestStepCostUsd"] != null) latestStepCostUsd = Convert.ToDouble(conv["latestStepCostUsd"]);
                }

                // Event transitions (Turn-End Cost Bubble & Approval Alert)
                if (!initial)
                {
                    if (!prevWaiting && agentWaiting)
                    {
                        if (settings.turnEndSound) audio.PlayOneShot("approve-default.wav", settings.turnEndVolume);
                        velSquishY = 0.09;
                        rndLine1.Visibility = Visibility.Visible;
                        rndLine1.FontSize = 46;
                        rndLine1.Text = IsEn()
                            ? (settings.nickname + ", action needs your approval!")
                            : (settings.nickname + "～需要你点一下确认哦！");
                        rndLine2.Visibility = Visibility.Visible;
                        rndLine2.Text = Tr("等待授权 👀", "Approval Needed 👀");
                        rndLine2.Foreground = new SolidColorBrush(Hex("#D97706"));
                        rndLine3.Visibility = Visibility.Collapsed;
                        OpenBubble("cost", 12);
                    }
                    else if (prevRunning && !agentRunning && (DateTime.UtcNow - lastTurnDoneUtc).TotalSeconds > 3.0)
                    {
                        lastTurnDoneUtc = DateTime.UtcNow;
                        if (settings.turnEndAlert)
                        {
                            if (settings.turnEndSound) audio.PlayOneShot(settings.turnEndAudio, settings.turnEndVolume);
                            velSquishY = 0.095;
                            costBubbleActive = true;
                            rndLine1.Visibility = Visibility.Visible;
                            rndLine1.FontSize = 48;
                            rndLine1.Text = Tr("上一轮对话消耗:", "Last Turn Cost:");
                            rndLine2.Visibility = Visibility.Visible;
                            rndLine2.Text = string.Format("${0:0.00}", latestStepCostUsd > 0 ? latestStepCostUsd : sessionCostUsd);
                            rndLine2.Foreground = new SolidColorBrush(Hex("#D9383A")); // Signature coral red!
                            rndLine3.Visibility = Visibility.Visible;
                            int curIdx = (activePoolIdx >= 0 && activePoolIdx < pools.Count) ? activePoolIdx : 0;
                            double remP = pools.Count > 0 ? pools[curIdx].PrimaryRemainingPct : 100.0;
                            rndLine3.Text = IsEn()
                                ? string.Format("Session ${0:0.00} · {1:0}% left", sessionCostUsd, remP)
                                : string.Format("会话累计 ${0:0.00} · 剩余 {1:0}%", sessionCostUsd, remP);
                            OpenBubble("cost", Math.Max(5, settings.bubbleAutoCloseSec));
                        }
                    }
                }
            }
            catch { }
        }

        private DateTime ParseIsoUtc(object rawVal)
        {
            if (rawVal == null) return DateTime.MinValue;
            DateTime rt;
            if (DateTime.TryParse(Convert.ToString(rawVal), null, System.Globalization.DateTimeStyles.RoundtripKind, out rt))
            {
                return rt.ToUniversalTime();
            }
            return DateTime.MinValue;
        }

        private PoolSnapshot ParsePool(Dictionary<string, object> d, Dictionary<string, object> fallbackWeekly)
        {
            PoolSnapshot p = new PoolSnapshot();
            if (d.ContainsKey("poolLabel") && d["poolLabel"] != null)
            {
                p.label = Convert.ToString(d["poolLabel"]);
            }

            bool hasRem5hVal = d.ContainsKey("remainingPct") && d["remainingPct"] != null;
            bool flag5h = (!d.ContainsKey("has5h") || d["has5h"] == null) ? hasRem5hVal : Convert.ToBoolean(d["has5h"]);
            p.has5h = flag5h && hasRem5hVal;
            if (p.has5h)
            {
                p.remainingPct = Convert.ToDouble(d["remainingPct"]);
            }

            bool hasRemWkVal = d.ContainsKey("weeklyRemainingPct") && d["weeklyRemainingPct"] != null;
            bool flagWk = (!d.ContainsKey("hasWeekly") || d["hasWeekly"] == null) ? hasRemWkVal : Convert.ToBoolean(d["hasWeekly"]);
            p.hasWeekly = flagWk && hasRemWkVal;
            if (p.hasWeekly)
            {
                p.weeklyPct = Convert.ToDouble(d["weeklyRemainingPct"]);
            }
            else if (fallbackWeekly != null && fallbackWeekly.ContainsKey("remainingPct") && fallbackWeekly["remainingPct"] != null)
            {
                p.hasWeekly = true;
                p.weeklyPct = Convert.ToDouble(fallbackWeekly["remainingPct"]);
            }

            if (d.ContainsKey("resetTime"))
            {
                p.reset5hUtc = ParseIsoUtc(d["resetTime"]);
            }
            if (d.ContainsKey("weeklyResetTime"))
            {
                p.resetWeeklyUtc = ParseIsoUtc(d["weeklyResetTime"]);
            }
            if (p.resetWeeklyUtc == DateTime.MinValue && fallbackWeekly != null && fallbackWeekly.ContainsKey("resetTime"))
            {
                p.resetWeeklyUtc = ParseIsoUtc(fallbackWeekly["resetTime"]);
            }
            return p;
        }

        private void LoadSettingsFromDisk(bool initial)
        {
            try
            {
                if (!File.Exists(settingsPath))
                {
                    ApplySkinImage(true);
                    SaveSettingsToDisk();
                    return;
                }
                DateTime mtime = File.GetLastWriteTimeUtc(settingsPath);
                if (!initial && mtime <= lastSettingsMtime) return;
                lastSettingsMtime = mtime;

                string raw = File.ReadAllText(settingsPath, Encoding.UTF8);
                Dictionary<string, object> d = json.Deserialize<Dictionary<string, object>>(raw);
                if (d == null) return;

                if (d.ContainsKey("lang"))
                {
                    string lg = Convert.ToString(d["lang"]);
                    if (lg == "en" || lg == "zh") settings.lang = lg;
                }
                if (d.ContainsKey("desktopVisible")) settings.desktopVisible = Convert.ToBoolean(d["desktopVisible"]);
                if (d.ContainsKey("skin"))
                {
                    string sk = Convert.ToString(d["skin"]);
                    settings.skin = sk == "custom" ? "custom" : "gemini-maid";
                }
                if (d.ContainsKey("customImagePath")) settings.customImagePath = Convert.ToString(d["customImagePath"]);
                if (d.ContainsKey("sizeLevel")) settings.sizeLevel = Math.Max(1, Math.Min(20, Convert.ToInt32(d["sizeLevel"])));
                if (d.ContainsKey("soundEnabled")) settings.soundEnabled = Convert.ToBoolean(d["soundEnabled"]);
                if (d.ContainsKey("soundSet")) settings.soundSet = Convert.ToString(d["soundSet"]) == "fx1" ? "fx1" : "duck";
                if (d.ContainsKey("pressVolume")) settings.pressVolume = Convert.ToInt32(d["pressVolume"]);
                if (d.ContainsKey("turnEndAlert")) settings.turnEndAlert = Convert.ToBoolean(d["turnEndAlert"]);
                if (d.ContainsKey("turnEndSound")) settings.turnEndSound = Convert.ToBoolean(d["turnEndSound"]);
                if (d.ContainsKey("turnEndAudio")) settings.turnEndAudio = Convert.ToString(d["turnEndAudio"]);
                if (d.ContainsKey("turnEndVolume")) settings.turnEndVolume = Convert.ToInt32(d["turnEndVolume"]);
                if (d.ContainsKey("bubbleOn")) settings.bubbleOn = Convert.ToBoolean(d["bubbleOn"]);
                if (d.ContainsKey("alwaysShowBubble")) settings.alwaysShowBubble = Convert.ToBoolean(d["alwaysShowBubble"]);
                if (d.ContainsKey("bubbleAutoCloseSec")) settings.bubbleAutoCloseSec = Convert.ToInt32(d["bubbleAutoCloseSec"]);
                if (d.ContainsKey("snapEnabled")) settings.snapEnabled = Convert.ToBoolean(d["snapEnabled"]);
                if (d.ContainsKey("snapRangeLevel")) settings.snapRangeLevel = Math.Max(1, Math.Min(15, Convert.ToInt32(d["snapRangeLevel"])));
                if (d.ContainsKey("boundMode"))
                {
                    string bm = Convert.ToString(d["boundMode"]);
                    settings.boundMode = bm == "screen" ? "screen" : "window";
                }
                if (d.ContainsKey("hideMenuBtn")) settings.hideMenuBtn = Convert.ToBoolean(d["hideMenuBtn"]);
                if (d.ContainsKey("nickname")) settings.nickname = Convert.ToString(d["nickname"]);
                if (initial)
                {
                    if (d.ContainsKey("anchorH")) settings.anchorH = Convert.ToString(d["anchorH"]);
                    if (d.ContainsKey("anchorV")) settings.anchorV = Convert.ToString(d["anchorV"]);
                    if (d.ContainsKey("posX")) settings.posX = Convert.ToDouble(d["posX"]);
                    if (d.ContainsKey("posY")) settings.posY = Convert.ToDouble(d["posY"]);
                }

                ApplySkinImage(false);
                ApplyBaseSizeAndSettle(false);
                UpdateMenuBtnVisibility();
                SyncMenuControls();
                ApplyActivePoolToUI(false);

                SyncWithHostWindowBounds();
                if (settings.alwaysShowBubble && !bubbleOpen) OpenBubble("quota", 0);
                WriteDesktopState();
            }
            catch { }
        }

        private void SaveSettingsToDisk()
        {
            try
            {
                File.WriteAllText(settingsPath, json.Serialize(settings), Encoding.UTF8);
                lastSettingsMtime = File.GetLastWriteTimeUtc(settingsPath);
                WriteDesktopState();
            }
            catch { }
        }

        private void CheckCommandsFromDisk()
        {
            try
            {
                if (!File.Exists(commandPath)) return;
                DateTime mtime = File.GetLastWriteTimeUtc(commandPath);
                if (mtime <= lastCommandMtime) return;
                lastCommandMtime = mtime;

                string raw = File.ReadAllText(commandPath, Encoding.UTF8);
                try { File.Delete(commandPath); } catch { }
                Dictionary<string, object> cmd = json.Deserialize<Dictionary<string, object>>(raw);
                if (cmd == null || !cmd.ContainsKey("action")) return;

                string action = Convert.ToString(cmd["action"]);
                if (action == "show")
                {
                    settings.desktopVisible = true;
                    ShowWidgetCleanly();
                    OpenBubble("quota", Math.Max(5, settings.bubbleAutoCloseSec));
                    SaveSettingsToDisk();
                }
                else if (action == "hide")
                {
                    settings.desktopVisible = false;
                    menuPopupWin.Hide();
                    this.Hide();
                    SaveSettingsToDisk();
                }
                else if (action == "reset_pos")
                {
                    settings.anchorH = "right";
                    settings.anchorV = "bottom";
                    settings.desktopVisible = true;
                    ApplyBaseSizeAndSettle(true);
                    ShowWidgetCleanly();
                    OpenBubble("quota", 5);
                    SaveSettingsToDisk();
                }
                else if (action == "preview_press")
                {
                    string setId = cmd.ContainsKey("soundSet") ? Convert.ToString(cmd["soundSet"]) : settings.soundSet;
                    int vol = cmd.ContainsKey("volume") ? Convert.ToInt32(cmd["volume"]) : settings.pressVolume;
                    audio.PlayPressDown(setId, vol);
                    audio.PlayPressUp(vol);
                }
                else if (action == "preview_end")
                {
                    string f = cmd.ContainsKey("file") ? Convert.ToString(cmd["file"]) : settings.turnEndAudio;
                    int vol = cmd.ContainsKey("volume") ? Convert.ToInt32(cmd["volume"]) : settings.turnEndVolume;
                    audio.PlayOneShot(f, vol);
                }
                else if (action == "quit")
                {
                    DisposeTrayIcon();
                    menuPopupWin.Close();
                    Application.Current.Shutdown();
                }
            }
            catch { }
        }

        private void WriteDesktopState()
        {
            try
            {
                Dictionary<string, object> st = new Dictionary<string, object>();
                st["pid"] = Process.GetCurrentProcess().Id;
                st["visible"] = this.IsVisible;
                st["updatedAtMs"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                File.WriteAllText(stateOutPath, json.Serialize(st), Encoding.UTF8);
            }
            catch { }
        }
    }

    public static class Program
    {
        private static Mutex singleInstanceMutex;

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew = false;
            singleInstanceMutex = new Mutex(true, "Local\\AntigravityCatWidget_v1", out createdNew);
            if (!createdNew) return;

            // Use SoftwareOnly rendering on layered window: eliminates DWM Direct3D dirty-rect top-arc clipping
            // AND drops RAM usage significantly!
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string pluginRoot = args.Length > 0 ? args[0] : System.IO.Path.GetFullPath(System.IO.Path.Combine(exeDir, "..", ".."));
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string defaultDataDir = System.IO.Path.Combine(home, ".gemini", "antigravity", "sidecar_data", "cat-widget", "cat", "data");
            string dataDir = args.Length > 1 ? args[1] : defaultDataDir;

            Application app = new Application();
            CatWindow win = new CatWindow(pluginRoot, dataDir);
            app.Run(win);
        }
    }
}
