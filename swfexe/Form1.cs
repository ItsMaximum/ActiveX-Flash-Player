using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static swfexe.WindowsApi;

namespace swfexe
{
    public partial class Form1 : Form
    {
        private int gameIndex = 0;
        private SWF currSwf;
        private readonly SWF[] swfs;
        private bool fullscreen = false;
        private bool ignoreMoves = false;
        private readonly GameView gameView = new GameView();
        private FlashControl flash; // A new one is made for every game
        private Size minimumGameSize;
        private Size border; // The title bar and borders in windowed mode
        private Size gameSize; // In windowed mode, when the window isn't maximized
        private ScalingMode scalingMode = ScalingMode.Smooth; // In fullscreen
        private Size? renderResolution = null; // In fullscreen, or null for the default

        public Form1()
        {
            InitializeComponent();
            gameView.Dock = DockStyle.Fill;
            Controls.Add(gameView);

            swfs = SWF.GetBakedGames();
            if (swfs.Length == 0)
            {
                swfs = new[] { new SWF(GetFilePath()) };
            }

            KeyPreview = true;
            KeyDown += KeyHandler;

            OpenSwf(swfs[gameIndex]);
            if (currSwf == null)
            {
                Environment.Exit(1); // The game couldn't be opened
            }
        }

        // The file given on the command line, or one the user picks.
        private static string GetFilePath()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (args.Length > 1)
            {
                return args[1];
            }
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "SWF files (*.swf)|*.swf";
                if (openFileDialog.ShowDialog() != DialogResult.OK)
                {
                    // Application.Exit() does nothing yet, since the app's main loop hasn't started.
                    Environment.Exit(0);
                }
                return openFileDialog.FileName;
            }
        }

        // The original size of the game for integer scaling. Otherwise, the resolution of the monitor the player is on,
        // reduced to fit in 2560x1440 if it is higher.
        private Size GetDefaultRenderResolution(ScalingMode mode)
        {
            if (mode == ScalingMode.Integer)
            {
                return currSwf.Size;
            }
            Size screen = Screen.FromControl(this).Bounds.Size;
            double scale = Math.Min(1, Math.Min(2560.0 / screen.Width, 1440.0 / screen.Height));
            return new Size((int)Math.Round(screen.Width * scale), (int)Math.Round(screen.Height * scale));
        }

        // The original size of the game, or the default resolution if that is smaller.
        private Size GetMinimumRenderResolution()
        {
            Size size = GetDefaultRenderResolution(ScalingMode.Smooth);
            return new Size(Math.Min(currSwf.Size.Width, size.Width), Math.Min(currSwf.Size.Height, size.Height));
        }

        private Size GetRenderResolution()
        {
            Size size = renderResolution ?? GetDefaultRenderResolution(scalingMode);
            Size minimum = GetMinimumRenderResolution(); // It could have been set for a smaller game
            return new Size(Math.Max(size.Width, minimum.Width), Math.Max(size.Height, minimum.Height));
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // The exact border size is only known once the window exists.
            FitWindow();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // When the file picker closes, Windows gives the focus back to the app that was used before.
            Activate();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_GETDPISCALEDSIZE && WindowState == FormWindowState.Normal)
            {
                // The window is moving to a monitor with different display scaling, and Windows asks for its new size.
                // Only the title bar and borders should change, not the game.
                Size size = ClientSize + GetBorderSize(m.WParam.ToInt32());
                Marshal.StructureToPtr(size, m.LParam, false);
                m.Result = new IntPtr(1);
                return;
            }
            if (m.Msg == WM_WINDOWPOSCHANGED)
            {
                // When the window is no longer maximized, .NET moves it back to where it was before, even if it has been moved
                // to another monitor since then. Windows has already put it in the right place.
                ignoreMoves = true;
                base.WndProc(ref m);
                ignoreMoves = false;
                return;
            }
            if (m.Msg == WM_DPICHANGED)
            {
                int dpi = m.WParam.ToInt32() & 0xFFFF; // Both halves hold the same DPI, so take the lower one
                border = GetBorderSize(dpi);
            }
            base.WndProc(ref m);
            if (m.Msg == WM_DPICHANGED && WindowState == FormWindowState.Normal)
            {
                // Windows only suggests a new position, with the size from WM_GETDPISCALEDSIZE above, so apply it here.
                Rect rect = Marshal.PtrToStructure<Rect>(m.LParam);
                SetWindowPos(Handle, IntPtr.Zero, rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top, SWP_NOZORDER | SWP_NOACTIVATE);
            }
            if (m.Msg == WM_DPICHANGED && WindowState == FormWindowState.Maximized)
            {
                // Windows is about to scale the un-maximized size too, which would give the game the wrong size later.
                // BeginInvoke waits until that is done, and then FitNormalPosition sets the right size again.
                BeginInvoke(new Action(FitNormalPosition));
            }
            if (m.Msg == WM_GETMINMAXINFO && FormBorderStyle != FormBorderStyle.None)
            {
                // Keeps the window from getting smaller than the game. Not in fullscreen, since a game that is larger than
                // the monitor would make the window too large.
                // Form.MinimumSize isn't used because changing it would cancel a move to another monitor.
                MinMaxInfo info = Marshal.PtrToStructure<MinMaxInfo>(m.LParam);
                info.MinTrackSize = minimumGameSize + border;
                Marshal.StructureToPtr(info, m.LParam, false);
            }
        }

        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (!ignoreMoves)
            {
                base.SetBoundsCore(x, y, width, height, specified);
            }
        }

        // The size of the title bar and borders at a certain display scaling (96 is 100%).
        private Size GetBorderSize(int dpi)
        {
            CreateParams window = CreateParams;
            Rect rect = new Rect();
            AdjustWindowRectExForDpi(ref rect, window.Style, false, window.ExStyle, dpi);
            return new Size(rect.Right - rect.Left, rect.Bottom - rect.Top);
        }

        // Sets the size of the game area in windowed mode, in actual pixels.
        private void SetGameSize(Size size)
        {
            gameSize = size;
            if (!fullscreen)
            {
                FitWindow();
            }
        }

        // Sizes the window so the game area is exactly gameSize.
        private void FitWindow()
        {
            border = GetBorderSize();
            if (WindowState == FormWindowState.Maximized)
            {
                FitNormalPosition();
            }
            else
            {
                Size = gameSize + border;
            }
        }

        // Changes where a maximized window goes when it is no longer maximized: the game area is exactly gameSize,
        // and the window fits on the monitor it is on now.
        private void FitNormalPosition()
        {
            WindowPlacement placement = new WindowPlacement();
            placement.Length = Marshal.SizeOf(placement);
            GetWindowPlacement(Handle, ref placement);

            Size size = gameSize + border;
            Rectangle area = Screen.FromControl(this).WorkingArea;
            Rect position = placement.NormalPosition;
            position.Left = Math.Max(area.Left, Math.Min(position.Left, area.Right - size.Width));
            position.Top = Math.Max(area.Top, Math.Min(position.Top, area.Bottom - size.Height));
            position.Right = position.Left + size.Width;
            position.Bottom = position.Top + size.Height;
            placement.NormalPosition = position;
            SetWindowPlacement(Handle, ref placement);
        }

        // This asks Windows directly, since Size and ClientSize can be wrong just after leaving fullscreen
        // on a monitor with different display scaling.
        private Size GetBorderSize()
        {
            GetWindowRect(Handle, out Rect window);
            GetClientRect(Handle, out Rect client);
            return new Size(window.Right - window.Left - client.Right, window.Bottom - window.Top - client.Bottom);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            // Before the window is visible, its border can still have the wrong size.
            if (Visible && !fullscreen && WindowState == FormWindowState.Normal && FormBorderStyle == FormBorderStyle.Sizable)
            {
                gameSize = ClientSize;
            }
            if (IsFullscreenShrunk())
            {
                // This also happens while ToggleFullscreen leaves fullscreen, so check again once it is done.
                BeginInvoke(new Action(() =>
                {
                    if (IsFullscreenShrunk())
                    {
                        ToggleFullscreen();
                    }
                }));
            }
        }

        // Whether Windows shrunk the window in fullscreen, such as with Win + Down.
        private bool IsFullscreenShrunk()
        {
            return fullscreen && WindowState == FormWindowState.Normal;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            // Flash takes a moment to shut down, which would leave an empty black window on screen.
            Hide();
            base.OnFormClosed(e);
        }

        private void KeyHandler(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F21)
            {
                ToggleFullscreen();
            }
            else if (e.Control && e.Shift)
            {
                switch (e.KeyCode)
                {
                    case Keys.F:
                        ToggleFullscreen();
                        break;
                    case Keys.P:
                        flash.Play();
                        break;
                    case Keys.Q:
                        string q = flash.Quality2;
                        if (q == "Low")
                        {
                            q = "Medium";
                        }
                        else if (q == "Medium")
                        {
                            q = "High";
                        }
                        else if (q == "High")
                        {
                            q = "Low";
                        }
                        flash.Quality2 = q;
                        break;
                    case Keys.K:
                        OpenSizeMenu();
                        break;
                    case Keys.R:
                        OpenSwf(currSwf);
                        break;
                    case Keys.V:
                        if (flash.ScaleMode == 0)
                        {
                            flash.ScaleMode = 3;
                        }
                        else
                        {
                            flash.ScaleMode = 0;
                        }
                        break;
                }
                if (swfs.Length > 1)
                {
                    switch (e.KeyCode)
                    {
                        case Keys.Right:
                            gameIndex = (gameIndex + 1) % swfs.Length;
                            OpenSwf(swfs[gameIndex]);
                            break;
                        case Keys.Left:
                            gameIndex--;
                            if (gameIndex == -1)
                            {
                                gameIndex = swfs.Length - 1;
                            }
                            OpenSwf(swfs[gameIndex]);
                            break;
                    }
                }
            }
        }

        private void OpenSwf(SWF swf)
        {
            try
            {
                swf.Load();
            }
            catch (Exception e)
            {
                // Without this, the message opens behind other windows after the file picker closes.
                const MessageBoxOptions MB_SETFOREGROUND = (MessageBoxOptions)0x10000;
                MessageBox.Show(Visible ? this : null, "This game can't be opened.\n\n" + e.Message, Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1, MB_SETFOREGROUND);
                return;
            }

            currSwf = swf;
            minimumGameSize = swf.Size;
            SetGameSize(swf.Size);
            if (fullscreen)
            {
                UpdateRendering(); // The default resolution can depend on the game
            }

            flash?.Dispose();
            flash = new FlashControl();
            flash.BeginInit();
            flash.Dock = DockStyle.Fill;
            gameView.SetFlash(flash);
            flash.EndInit();
            FrameLimiter.Attach(flash.GetOcx());

            flash.Movie = swf.FilePath;
            if (swf.StartFrame.HasValue)
            {
                flash.FrameNum = swf.StartFrame.Value; // Flash also pauses the game there
            }
            flash.ScaleMode = 0;
        }

        private void UpdateRendering()
        {
            gameView.SetRendering(GetRenderResolution(), scalingMode);
        }

        private void OpenSizeMenu()
        {
            using (var form = new Form2())
            {
                Size oldSize = fullscreen ? gameSize : ClientSize;
                form.WindowSize = oldSize;
                form.MinimumWindowSize = currSwf.Size;
                form.ScalingMode = scalingMode;
                form.RenderResolution = GetRenderResolution();
                form.MinimumRenderResolution = GetMinimumRenderResolution();
                form.scalingInput.SelectedIndexChanged += (sender, e) => form.RenderResolution = GetDefaultRenderResolution(form.ScalingMode);
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    Size newSize = form.WindowSize;
                    if (newSize != oldSize)
                    {
                        if (!fullscreen)
                        {
                            WindowState = FormWindowState.Normal;
                        }
                        SetGameSize(newSize);
                    }

                    scalingMode = form.ScalingMode;
                    renderResolution = form.RenderResolution;
                    if (renderResolution == GetDefaultRenderResolution(scalingMode))
                    {
                        renderResolution = null;
                    }
                    if (fullscreen)
                    {
                        UpdateRendering();
                    }
                }
            }
            flash.Focus(); // Doesn't happen by itself if Flash is in a separate window
        }

        private void ToggleFullscreen()
        {
            if (fullscreen)
            {
                gameView.BeginShrink(gameSize);
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.Sizable;
                fullscreen = false;
                FitWindow();
                gameView.EndShrink();
            }
            else
            {
                // The border has to go first. Otherwise, Windows shows an animation of a maximized window getting smaller,
                // which makes the game look enlarged for a moment.
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Normal;
                UpdateRendering();
                WindowState = FormWindowState.Maximized;
                fullscreen = true;
            }
        }
    }
}
