using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AltRedCursor
{
    internal static class NativeMethods
    {
        public const int WS_EX_LAYERED = 0x80000;
        public const int WS_EX_TRANSPARENT = 0x20;
        public const int WS_EX_TOOLWINDOW = 0x80;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_TOPMOST = 0x00000008;

        public const int ULW_ALPHA = 0x02;
        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;

        public const int VK_MENU = 0x12; // Alt (left or right)

        // --- Raw Input ---
        // Raw Input は「どのキーボードが打ったか」が分かる唯一の経路。キーを飲み込む
        // 必要が無いこのツールでは制約なく使える (飲み込むと Raw Input も消えるが、
        // ここでは何も飲み込まない)。
        public const int HWND_MESSAGE = -3;
        public const uint WM_INPUT = 0x00FF;
        public const uint RID_INPUT = 0x10000003;
        public const uint RIDEV_INPUTSINK = 0x00000100; // 非フォーカスでも受け取る
        public const uint RIDI_DEVICENAME = 0x20000007;
        public const uint RIM_TYPEKEYBOARD = 1;
        public const ushort RI_KEY_BREAK = 0x01; // キーを離した
        public const ushort RI_KEY_E0 = 0x02;    // 拡張キー = 右側の修飾キー

        [StructLayout(LayoutKind.Sequential)]
        public struct RAWINPUTDEVICE
        {
            public ushort usUsagePage;
            public ushort usUsage;
            public uint dwFlags;
            public IntPtr hwndTarget;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RAWINPUTHEADER
        {
            public uint dwType;
            public uint dwSize;
            public IntPtr hDevice;
            public IntPtr wParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RAWKEYBOARD
        {
            public ushort MakeCode;
            public ushort Flags;
            public ushort Reserved;
            public ushort VKey;
            public uint Message;
            public uint ExtraInformation;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RAWINPUT
        {
            public RAWINPUTHEADER header;
            public RAWKEYBOARD keyboard;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct WNDCLASSEX
        {
            public uint cbSize;
            public uint style;
            public IntPtr lpfnWndProc;
            public int cbClsExtra;
            public int cbWndExtra;
            public IntPtr hInstance;
            public IntPtr hIcon;
            public IntPtr hCursor;
            public IntPtr hbrBackground;
            [MarshalAs(UnmanagedType.LPWStr)] public string lpszMenuName;
            [MarshalAs(UnmanagedType.LPWStr)] public string lpszClassName;
            public IntPtr hIconSm;
        }

        public delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern ushort RegisterClassEx(ref WNDCLASSEX lpwcx);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr CreateWindowEx(uint dwExStyle, string lpClassName, string lpWindowName,
            uint dwStyle, int x, int y, int w, int h, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

        [DllImport("user32.dll")]
        public static extern bool DestroyWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] pRawInputDevices, uint uiNumDevices, uint cbSize);

        [DllImport("user32.dll")]
        public static extern uint GetRawInputData(IntPtr hRawInput, uint uiCommand, IntPtr pData, ref uint pcbSize, uint cbSizeHeader);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern uint GetRawInputDeviceInfo(IntPtr hDevice, uint uiCommand, IntPtr pData, ref uint pcbSize);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr OpenMutex(uint dwDesiredAccess, bool bInheritHandle, string lpName);

        [DllImport("kernel32.dll")]
        public static extern bool CloseHandle(IntPtr hObject);

        public const uint SYNCHRONIZE = 0x00100000;
        public const int ERROR_ACCESS_DENIED = 5;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
            public POINT(int x, int y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int cx;
            public int cy;
            public SIZE(int cx, int cy) { this.cx = cx; this.cy = cy; }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);
    }

    // Borderless, click-through, always-on-top window that draws a soft red
    // "laser pointer" dot. Content (bitmap) is pushed once via UpdateLayeredWindow;
    // afterwards it is just moved / shown / hidden like a normal form.
    internal sealed class OverlayForm : Form
    {
        private const int DotSize = 64;

        public OverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(OverlayForm.DotSize, OverlayForm.DotSize);
            TopMost = true;
            BackColor = Color.Black; // irrelevant once layered bitmap is pushed
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                             | NativeMethods.WS_EX_TRANSPARENT
                             | NativeMethods.WS_EX_TOOLWINDOW
                             | NativeMethods.WS_EX_NOACTIVATE
                             | NativeMethods.WS_EX_TOPMOST;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            using (Bitmap bmp = CreateDotBitmap(OverlayForm.DotSize, OverlayForm.DotSize))
            {
                PushBitmap(bmp);
            }
        }

        public void Reposition(Point cursorScreenPos)
        {
            Location = new Point(
                cursorScreenPos.X - ClientSize.Width / 2,
                cursorScreenPos.Y - ClientSize.Height / 2);
        }

        private static Bitmap CreateDotBitmap(int w, int h)
        {
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                float margin = 3f;
                var rect = new RectangleF(margin, margin, w - margin * 2, h - margin * 2);

                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(rect);
                    using (var glow = new PathGradientBrush(path))
                    {
                        glow.CenterColor = Color.FromArgb(170, 255, 30, 30);
                        glow.SurroundColors = new[] { Color.FromArgb(0, 255, 30, 30) };
                        g.FillEllipse(glow, rect);
                    }
                }

                float coreSize = w * 0.34f;
                var coreRect = new RectangleF((w - coreSize) / 2f, (h - coreSize) / 2f, coreSize, coreSize);
                using (var core = new SolidBrush(Color.FromArgb(235, 255, 20, 20)))
                {
                    g.FillEllipse(core, coreRect);
                }
                using (var corePen = new Pen(Color.FromArgb(160, 120, 0, 0), 1.2f))
                {
                    g.DrawEllipse(corePen, coreRect);
                }
            }
            return bmp;
        }

        private void PushBitmap(Bitmap bitmap)
        {
            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            IntPtr memDc = NativeMethods.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;

            try
            {
                hBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
                oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);

                var size = new NativeMethods.SIZE(bitmap.Width, bitmap.Height);
                var srcPos = new NativeMethods.POINT(0, 0);
                var dstPos = new NativeMethods.POINT(Left, Top);
                var blend = new NativeMethods.BLENDFUNCTION
                {
                    BlendOp = NativeMethods.AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = 255,
                    AlphaFormat = NativeMethods.AC_SRC_ALPHA
                };

                NativeMethods.UpdateLayeredWindow(Handle, screenDc, ref dstPos, ref size,
                    memDc, ref srcPos, 0, ref blend, NativeMethods.ULW_ALPHA);
            }
            finally
            {
                NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
                if (oldBitmap != IntPtr.Zero) NativeMethods.SelectObject(memDc, oldBitmap);
                if (hBitmap != IntPtr.Zero) NativeMethods.DeleteObject(hBitmap);
                NativeMethods.DeleteDC(memDc);
            }
        }
    }

    // 「今 Alt になっているキー」だけを拾うための判定器。
    //
    // 背景: 内蔵キーボードの左下を kbdremap (../kbdremap) で
    //   物理 Ctrl/Fn/Win/Alt -> 出力 Win/Fn/Alt/Ctrl
    // に入れ替えている。つまり Alt 刻印のキーは今は Ctrl で、Alt が出るのは
    // Win 刻印のキー。ところが GetAsyncKeyState(VK_MENU) は「論理的に Alt が
    // 下がっているか」しか答えないので、リマップが漏れて物理 Alt が素通りした
    // 瞬間にも赤丸が出てしまう。
    //
    // Raw Input なら打鍵元が分かるので、Alt の出どころを 3 通りに分けられる:
    //   hDevice == NULL       -> リマッパーが注入した Alt = 今 Alt になっているキー → 出す
    //   外付けキーボード      -> そこでは Alt は本物の Alt                          → 出す
    //   内蔵キーボードの左Alt -> 今は Ctrl のはずのキー (リマップの漏れ)            → 出さない
    //
    // 内蔵の右 Alt は kbdremap の対象外なので本物の Alt として扱う。
    // kbdremap が動いていないときは内蔵の左 Alt も本物の Alt なので出す。
    internal sealed class AltSourceWatcher : IDisposable
    {
        private const string RemapperMutexName = @"Global\KbdRemapSingleton";
        private const int RawBufferSize = 256;

        // 内蔵キーボードのデバイス名に現れる文字列。本体キーボードは i8042 配下なので
        // ACPI デバイスか PS/2->HID 変換として見える。USB / Bluetooth は必ず
        // HID#VID_.... になるので衝突しない。
        private static readonly string[] InternalMarkers = { "converteddevice", "acpi#hpq" };

        private readonly NativeMethods.WndProcDelegate _wndProc; // GC から守る
        private readonly IntPtr _hwnd;
        private readonly IntPtr _rawBuffer;
        private readonly System.Collections.Generic.Dictionary<IntPtr, bool> _internalCache =
            new System.Collections.Generic.Dictionary<IntPtr, bool>();

        private bool _eligible;

        // true にすると内蔵キーボードの左 Alt (= 今は Ctrl のキー) でも赤丸を出す。
        public bool AllowInternalLeftAlt { get; set; }

        // 直近に下がった Alt が「今 Alt になっているキー」由来かどうか。
        public bool Eligible { get { return _eligible; } }

        // Raw Input が使えなかったときは判定できないので、従来どおり Alt すべてで出す。
        public bool Available { get { return _hwnd != IntPtr.Zero; } }

        public string LastDecision { get; private set; }

        public AltSourceWatcher()
        {
            LastDecision = "(まだ Alt を検出していません)";
            _rawBuffer = Marshal.AllocHGlobal(AltSourceWatcher.RawBufferSize);
            _wndProc = WndProc;

            IntPtr hInstance = NativeMethods.GetModuleHandle(null);
            var wc = new NativeMethods.WNDCLASSEX();
            wc.cbSize = (uint)Marshal.SizeOf(typeof(NativeMethods.WNDCLASSEX));
            wc.lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc);
            wc.hInstance = hInstance;
            wc.lpszClassName = "AltRedCursorRawInput";
            NativeMethods.RegisterClassEx(ref wc); // 既に登録済みでも害は無い

            // メッセージ専用ウィンドウ。点いたり消えたりするオーバーレイではなく、
            // 状態が変わらないこちらを Raw Input の受け口にする。
            _hwnd = NativeMethods.CreateWindowEx(0, wc.lpszClassName, "AltRedCursorRawInput", 0,
                0, 0, 0, 0, (IntPtr)NativeMethods.HWND_MESSAGE, IntPtr.Zero, hInstance, IntPtr.Zero);
            if (_hwnd == IntPtr.Zero) return;

            var rid = new NativeMethods.RAWINPUTDEVICE[1];
            rid[0].usUsagePage = 0x01; // generic desktop
            rid[0].usUsage = 0x06;     // keyboard
            rid[0].dwFlags = NativeMethods.RIDEV_INPUTSINK; // 非フォーカスでも受け取る
            rid[0].hwndTarget = _hwnd;
            NativeMethods.RegisterRawInputDevices(rid, 1,
                (uint)Marshal.SizeOf(typeof(NativeMethods.RAWINPUTDEVICE)));
        }

        // Alt の UP を取りこぼしたときの自己復帰用。
        public void Reset()
        {
            _eligible = false;
        }

        private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            if (msg == NativeMethods.WM_INPUT)
            {
                HandleRawInput(lParam);
                return IntPtr.Zero;
            }
            return NativeMethods.DefWindowProc(hWnd, msg, wParam, lParam);
        }

        private void HandleRawInput(IntPtr hRawInput)
        {
            uint size = AltSourceWatcher.RawBufferSize;
            uint cbHeader = (uint)Marshal.SizeOf(typeof(NativeMethods.RAWINPUTHEADER));
            uint got = NativeMethods.GetRawInputData(hRawInput, NativeMethods.RID_INPUT,
                _rawBuffer, ref size, cbHeader);
            if (got == 0xFFFFFFFF || got == 0) return;

            var ri = (NativeMethods.RAWINPUT)Marshal.PtrToStructure(_rawBuffer, typeof(NativeMethods.RAWINPUT));
            if (ri.header.dwType != NativeMethods.RIM_TYPEKEYBOARD) return;

            // Raw Input の VKey は左右の区別が無い汎用 VK (Alt は必ず VK_MENU)。
            // 左右は RI_KEY_E0 で見る。
            if (ri.keyboard.VKey != NativeMethods.VK_MENU) return;

            if ((ri.keyboard.Flags & NativeMethods.RI_KEY_BREAK) != 0)
            {
                _eligible = false;
                return;
            }

            bool rightAlt = (ri.keyboard.Flags & NativeMethods.RI_KEY_E0) != 0;

            if (ri.header.hDevice == IntPtr.Zero)
            {
                _eligible = true;
                LastDecision = "注入された Alt (リマップ後のキー) → 表示";
            }
            else if (!IsInternalKeyboard(ri.header.hDevice))
            {
                _eligible = true;
                LastDecision = "外付けキーボードの Alt → 表示";
            }
            else if (rightAlt)
            {
                _eligible = true;
                LastDecision = "内蔵キーボードの右 Alt (リマップ対象外) → 表示";
            }
            else if (AllowInternalLeftAlt)
            {
                _eligible = true;
                LastDecision = "内蔵キーボードの左 Alt (設定で許可) → 表示";
            }
            else if (!IsRemapperRunning())
            {
                _eligible = true;
                LastDecision = "内蔵キーボードの左 Alt (kbdremap 停止中なので本物) → 表示";
            }
            else
            {
                _eligible = false;
                LastDecision = "内蔵キーボードの左 Alt (今は Ctrl のキー) → 無視";
            }
        }

        private bool IsInternalKeyboard(IntPtr hDevice)
        {
            bool cached;
            if (_internalCache.TryGetValue(hDevice, out cached)) return cached;

            string name = AltSourceWatcher.DeviceName(hDevice).ToLowerInvariant();
            bool verdict = false;
            foreach (string marker in AltSourceWatcher.InternalMarkers)
            {
                if (name.IndexOf(marker, StringComparison.Ordinal) >= 0) { verdict = true; break; }
            }
            _internalCache[hDevice] = verdict;
            return verdict;
        }

        private static string DeviceName(IntPtr hDevice)
        {
            uint size = 0;
            NativeMethods.GetRawInputDeviceInfo(hDevice, NativeMethods.RIDI_DEVICENAME, IntPtr.Zero, ref size);
            if (size == 0) return string.Empty;

            IntPtr buf = Marshal.AllocHGlobal((int)(size + 2) * 2);
            try
            {
                if (NativeMethods.GetRawInputDeviceInfo(hDevice, NativeMethods.RIDI_DEVICENAME, buf, ref size) == 0xFFFFFFFF)
                {
                    return string.Empty;
                }
                return Marshal.PtrToStringUni(buf) ?? string.Empty;
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        // kbdremap.py が起動時に作る単一起動用ミューテックスの有無で見る。
        // 見えなければリマップは効いていないので、内蔵の左 Alt は本物の Alt。
        private static bool IsRemapperRunning()
        {
            IntPtr h = NativeMethods.OpenMutex(NativeMethods.SYNCHRONIZE, false,
                AltSourceWatcher.RemapperMutexName);
            if (h != IntPtr.Zero)
            {
                NativeMethods.CloseHandle(h);
                return true;
            }
            // 存在はするが開く権限が無い場合も「動いている」と見なす。
            return Marshal.GetLastWin32Error() == NativeMethods.ERROR_ACCESS_DENIED;
        }

        public void Dispose()
        {
            if (_hwnd != IntPtr.Zero) NativeMethods.DestroyWindow(_hwnd);
            if (_rawBuffer != IntPtr.Zero) Marshal.FreeHGlobal(_rawBuffer);
        }
    }

    internal sealed class TrayAppContext : ApplicationContext
    {
        private readonly NotifyIcon _trayIcon;
        private readonly OverlayForm _overlay;
        private readonly Timer _pollTimer;
        private readonly AltSourceWatcher _altSource;
        private readonly ToolStripMenuItem _internalAltItem;

        public TrayAppContext()
        {
            _overlay = new OverlayForm();
            IntPtr forceHandle = _overlay.Handle; // realizes the window + pushes the dot bitmap
            _overlay.Visible = false;

            _altSource = new AltSourceWatcher();

            var menu = new ContextMenuStrip();
            _internalAltItem = new ToolStripMenuItem("内蔵キーボードの Alt キー(今は Ctrl)でも表示")
            {
                CheckOnClick = true,
                Checked = false,
                Enabled = _altSource.Available,
                ToolTipText = "内蔵の左下 Alt は kbdremap で Ctrl になっているので、既定では赤丸を出しません。"
            };
            _internalAltItem.CheckedChanged += (s, e) =>
                _altSource.AllowInternalLeftAlt = _internalAltItem.Checked;
            menu.Items.Add(_internalAltItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("直近の判定を表示", null, (s, e) =>
                MessageBox.Show(_altSource.Available
                        ? _altSource.LastDecision
                        : "Raw Input が使えないため、すべての Alt で表示しています。",
                    "AltRedCursor", MessageBoxButtons.OK, MessageBoxIcon.Information));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("終了", null, (s, e) => ExitApp());

            _trayIcon = new NotifyIcon
            {
                Icon = CreateTrayIcon(),
                Text = "Alt Red Cursor (Altキーで赤いポインター)",
                ContextMenuStrip = menu,
                Visible = true
            };

            _pollTimer = new Timer { Interval = 15 };
            _pollTimer.Tick += PollTimer_Tick;
            _pollTimer.Start();
        }

        private void PollTimer_Tick(object sender, EventArgs e)
        {
            bool altDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_MENU) & 0x8000) != 0;

            // Alt が上がっていたら判定をたたむ。ロック画面などで UP を取りこぼしても
            // ここで必ず復帰する。
            if (!altDown) _altSource.Reset();

            // Raw Input が使えない環境では判定できないので従来どおり全部の Alt で出す。
            if (altDown && _altSource.Available && !_altSource.Eligible) altDown = false;

            if (altDown)
            {
                _overlay.Reposition(Cursor.Position);
                if (!_overlay.Visible) _overlay.Visible = true;
            }
            else if (_overlay.Visible)
            {
                _overlay.Visible = false;
            }
        }

        private static Icon CreateTrayIcon()
        {
            using (var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    using (var brush = new SolidBrush(Color.FromArgb(255, 220, 20, 20)))
                    {
                        g.FillEllipse(brush, 3, 3, 26, 26);
                    }
                    using (var pen = new Pen(Color.FromArgb(255, 120, 0, 0), 1.5f))
                    {
                        g.DrawEllipse(pen, 3, 3, 26, 26);
                    }
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        private void ExitApp()
        {
            _pollTimer.Stop();
            _overlay.Visible = false;
            _trayIcon.Visible = false;
            _overlay.Close();
            _altSource.Dispose();
            ExitThread();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new TrayAppContext());
        }
    }
}
