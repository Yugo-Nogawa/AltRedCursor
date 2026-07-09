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

    internal sealed class TrayAppContext : ApplicationContext
    {
        private readonly NotifyIcon _trayIcon;
        private readonly OverlayForm _overlay;
        private readonly Timer _pollTimer;

        public TrayAppContext()
        {
            _overlay = new OverlayForm();
            IntPtr forceHandle = _overlay.Handle; // realizes the window + pushes the dot bitmap
            _overlay.Visible = false;

            var menu = new ContextMenuStrip();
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
