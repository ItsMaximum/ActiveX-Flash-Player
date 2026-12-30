using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using AxShockwaveFlashObjects;
using static swfexe.WindowsApi;

namespace swfexe
{
    // How the picture is scaled in fullscreen. Integer only enlarges by whole numbers and keeps the pixels sharp.
    public enum ScalingMode { Smooth, Integer }

    // Holds the Flash control. In fullscreen, Flash can draw at another resolution than the screen's, and the graphics
    // card scales the result to fit. It keeps its shape, with black bars around it if needed.
    public class GameView : Control
    {
        private const byte OPAQUE = 255, NEARLY_INVISIBLE = 1;

        private readonly FlashSurface surface = new FlashSurface();
        private FlashControl flash;
        private Compositor compositor;
        private bool compositorFailed = false;
        private Size? renderResolution = null;
        private ScalingMode scalingMode = ScalingMode.Smooth;
        private float scale = 1;
        private Rectangle shown; // The area of the view that shows the game
        private bool shrinking = false;

        public GameView()
        {
            SetStyle(ControlStyles.Selectable, false); // Keyboard focus belongs on Flash
            BackColor = Color.Black;
            surface.BackColor = Color.Black;
            Controls.Add(surface);
        }

        // Sets the resolution Flash draws at, or null to match the view.
        public void SetRendering(Size? resolution, ScalingMode mode = ScalingMode.Smooth)
        {
            renderResolution = resolution;
            scalingMode = mode;
            UpdateView();
        }

        // Call this just before leaving fullscreen, with the size the view will have. The scaled picture is lost when
        // the window shrinks, so Flash draws at the new size first. Otherwise, the game would be black for a moment.
        public void BeginShrink(Size newSize)
        {
            SetRendering(Scaled ? newSize : (Size?)null);
            if (Scaled && !surface.Separate)
            {
                shrinking = true;
                surface.Location = Point.Empty;
                flash.Refresh(); // Draws right away
            }
        }

        // Call this once the window has its new size.
        public void EndShrink()
        {
            shrinking = false;
            SetRendering(null);
            flash.Refresh(); // Turning off scaling clears the picture
        }

        public void SetFlash(FlashControl control)
        {
            flash = control;
            flash.View = this;
            surface.Controls.Add(control);
            UpdateView();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateView();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            surface.HideWindow();
            Detach();
            base.OnHandleDestroyed(e);
        }

        private void UpdateView()
        {
            Size view = ClientSize;
            if (view.Width <= 0 || view.Height <= 0)
            {
                return; // Minimized
            }
            if (shrinking)
            {
                // Flash already has the right size, so stop scaling and leave it alone.
                compositor.SetTransform(1, Point.Empty, scalingMode);
                return;
            }

            Size render = renderResolution ?? view;
            scale = Math.Min((float)view.Width / render.Width, (float)view.Height / render.Height);
            if (scalingMode == ScalingMode.Integer && scale > 1)
            {
                scale = (float)Math.Floor(scale);
            }
            SetSeparate(scale < 1 && !compositorFailed);
            if (scale != 1 && compositor == null && !compositorFailed)
            {
                try
                {
                    compositor = new Compositor(Handle, surface.Handle, surface.Separate ? NEARLY_INVISIBLE : OPAQUE);
                }
                catch (Exception e) when (e is COMException || e is DllNotFoundException || e is EntryPointNotFoundException || e is System.ComponentModel.Win32Exception)
                {
                    compositorFailed = true;
                    SetSeparate(false);
                }
            }
            else if (scale == 1)
            {
                Detach();
            }

            Size shownSize = new Size((int)Math.Round(render.Width * scale), (int)Math.Round(render.Height * scale));
            Point corner = new Point((view.Width - shownSize.Width) / 2, (view.Height - shownSize.Height) / 2);
            if (compositor == null)
            {
                // The size already fits, or scaling isn't possible, so draw at the size that is shown.
                render = shownSize;
                scale = 1;
            }

            shown = new Rectangle(corner, shownSize);
            surface.Place(new Rectangle(corner, render));
            surface.ShowWindow();
            if (compositor != null)
            {
                compositor.SetTransform(scale, corner, scalingMode);
                FollowMouse();
            }
        }

        // Whether the game is shown at another size than Flash draws it.
        public bool Scaled
        {
            get { return compositor != null; }
        }

        // Converts a position in the view to the matching position in the picture Flash draws.
        public Point ToRenderPoint(Point point)
        {
            return new Point((int)Math.Floor((point.X - shown.X) / scale), (int)Math.Floor((point.Y - shown.Y) / scale));
        }

        // The actual Flash window has another size than the scaled picture. Flash keeps checking where the mouse is and
        // whether it is over its window, so this moves the window to have the right spot under the mouse.
        public void FollowMouse()
        {
            if (!Scaled || shrinking)
            {
                return;
            }
            Point mouse = PointToClient(Cursor.Position);
            surface.IgnoresMouse = surface.Separate && !shown.Contains(mouse);
            mouse.X = Math.Max(shown.Left, Math.Min(shown.Right - 1, mouse.X));
            mouse.Y = Math.Max(shown.Top, Math.Min(shown.Bottom - 1, mouse.Y));
            Point spot = ToRenderPoint(mouse);
            surface.Place(new Rectangle(new Point(mouse.X - spot.X, mouse.Y - spot.Y), surface.Size));
        }

        // Only happens when the mouse moved too fast for the Flash window to stay under it, or is on a black bar.
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            FollowMouse();
        }

        // Whether this view has the keyboard focus instead of Flash. If the separate Flash window had it, that would be the
        // active window, and shortcuts like Alt + F4 or Win + Shift + Arrow would affect it instead of the player.
        public bool KeepsFocus
        {
            get { return surface.Separate; }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return KeepsFocus || base.IsInputKey(keyData);
        }

        protected override void WndProc(ref Message m)
        {
            bool focus = m.Msg == WM_SETFOCUS || m.Msg == WM_KILLFOCUS;
            bool input = m.Msg >= WM_KEYFIRST && m.Msg <= WM_DEADCHAR || m.Msg == WM_MOUSEWHEEL;
            if (!input || !KeepsFocus)
            {
                base.WndProc(ref m);
            }
            if ((input || focus) && KeepsFocus && flash.IsHandleCreated)
            {
                // The focus messages are passed on too, so Flash acts as if it had the focus itself.
                SendMessage(flash.Handle, m.Msg, m.WParam, m.LParam);
            }
        }

        private void SetSeparate(bool value)
        {
            if (surface.Separate != value)
            {
                surface.HideWindow(); // Without scaling, it would cover other monitors for a moment
                Detach();
                surface.SetSeparate(value);
            }
        }

        private void Detach()
        {
            if (compositor != null)
            {
                compositor.Dispose();
                compositor = null;
            }
        }
    }

    // The window Flash is in, normally inside of the view. Windows cuts off the parts of a window that are outside of its
    // parent, so to draw at more than the size of the view, it becomes a separate window on top of the player. That one is
    // almost invisible, but it can't be hidden, since Flash only reacts to the mouse if its window is under it.
    internal class FlashSurface : Panel
    {
        private bool hidden = false;
        private bool hadFocus = false;
        private bool ignoresMouse = false;

        public bool Separate { get; private set; }

        // Whether the mouse goes to what is behind the window. The separate window is larger than the view, so it would
        // block other monitors otherwise.
        public bool IgnoresMouse
        {
            get { return ignoresMouse; }
            set
            {
                if (ignoresMouse != value)
                {
                    ignoresMouse = value;
                    ChangeStyle(Handle, GWL_EXSTYLE, WS_EX_TRANSPARENT, value);
                }
            }
        }

        // Call this while the window is hidden.
        public void SetSeparate(bool value)
        {
            if (value)
            {
                SetParent(Handle, IntPtr.Zero);
            }
            ChangeStyle(Handle, GWL_STYLE, WS_CHILD, !value);
            ChangeStyle(Handle, GWL_STYLE, WS_POPUP, value);
            ChangeStyle(Handle, GWL_EXSTYLE, WS_EX_TOOLWINDOW, value); // Not in the taskbar
            SetOwner(Handle, value ? FindForm().Handle : IntPtr.Zero); // Stays on top of its owner
            if (!value)
            {
                SetParent(Handle, Parent.Handle);
                UpdateBounds();
            }
            Separate = value;
            IgnoresMouse = value;
        }

        // Moves the window to a position in the view.
        public void Place(Rectangle bounds)
        {
            if (Separate)
            {
                Point location = Parent.PointToScreen(bounds.Location);
                SetWindowPos(Handle, IntPtr.Zero, location.X, location.Y, bounds.Width, bounds.Height, SWP_NOZORDER | SWP_NOACTIVATE);
            }
            else
            {
                Bounds = bounds;
            }
        }

        public void HideWindow()
        {
            if (!hidden)
            {
                hidden = true;
                hadFocus = ContainsFocus || Parent.Focused; // Hiding a window takes away its keyboard focus
                SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_HIDEWINDOW);
            }
        }

        // Shows the window again after HideWindow.
        public void ShowWindow()
        {
            if (hidden)
            {
                hidden = false;
                IntPtr HWND_TOP = IntPtr.Zero, HWND_TOPMOST = new IntPtr(-1);
                IntPtr position = Separate && FindForm().TopMost ? HWND_TOPMOST : HWND_TOP;
                SetWindowPos(Handle, position, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
                if (hadFocus && Controls.Count > 0)
                {
                    (Separate ? Parent : Controls[0]).Focus();
                }
            }
        }
    }

    // The Flash control, with mouse positions converted from the scaled picture to the one Flash draws.
    public class FlashControl : AxShockwaveFlash
    {
        public GameView View;

        protected override void WndProc(ref Message m)
        {
            if (View != null && View.KeepsFocus && (m.Msg == WM_SETFOCUS || m.Msg == WM_KILLFOCUS))
            {
                if (Focused)
                {
                    BeginInvoke(new Action(() => View.Focus())); // Flash takes the focus when it is clicked
                }
                if (m.Msg == WM_SETFOCUS || m.WParam != View.Handle) // Don't tell Flash when the focus only moves to the view
                {
                    DefWndProc(ref m);
                }
                return;
            }
            if (View != null && View.Scaled)
            {
                // Wheel messages are left alone, since they use screen positions.
                bool hasPosition = m.Msg >= WM_MOUSEFIRST && m.Msg <= WM_XBUTTONDBLCLK && m.Msg != WM_MOUSEWHEEL;
                Point point = Point.Empty;
                if (hasPosition)
                {
                    int packed = unchecked((int)m.LParam.ToInt64());
                    point = View.PointToClient(PointToScreen(new Point((short)(packed & 0xFFFF), (short)(packed >> 16))));
                }
                View.FollowMouse();
                if (hasPosition)
                {
                    point = View.ToRenderPoint(point);
                    m.LParam = new IntPtr((point.Y << 16) | (point.X & 0xFFFF));
                }
            }
            base.WndProc(ref m);
        }
    }
}
