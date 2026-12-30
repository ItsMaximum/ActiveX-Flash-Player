using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using static swfexe.WindowsApi;

namespace swfexe
{
    // Shows the picture of one window scaled on top of another, using DirectComposition.
    internal sealed class Compositor : IDisposable
    {
        private const int DCOMPOSITION_BITMAP_INTERPOLATION_MODE_NEAREST_NEIGHBOR = 0;
        private const int DCOMPOSITION_BITMAP_INTERPOLATION_MODE_LINEAR = 1;

        private readonly IntPtr source;
        private IDCompositionDevice device;
        private IDCompositionTarget target;
        private IDCompositionVisual visual;
        private object content;

        // The alpha only applies to the source window itself, not to the scaled picture.
        public Compositor(IntPtr parent, IntPtr source, byte alpha)
        {
            this.source = source;
            try
            {
                // Only a layered window's picture can be used by DirectComposition.
                SetLayered(source, alpha);

                Guid id = typeof(IDCompositionDevice).GUID;
                Marshal.ThrowExceptionForHR(DCompositionCreateDevice(IntPtr.Zero, ref id, out device));
                device.CreateTargetForHwnd(parent, true, out target);
                device.CreateVisual(out visual);
                device.CreateSurfaceFromHwnd(source, out content);
                visual.SetContent(content);
                target.SetRoot(visual);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private static void SetLayered(IntPtr window, byte alpha)
        {
            ChangeStyle(window, GWL_EXSTYLE, WS_EX_LAYERED, true);
            if (!SetLayeredWindowAttributes(window, 0, alpha, LWA_ALPHA))
            {
                throw new Win32Exception();
            }
        }

        public void SetTransform(float scale, Point corner, ScalingMode mode)
        {
            // Integer mode only uses nearest neighbor for enlarging. When shrinking, it would leave out pixels, so blend them instead.
            visual.SetBitmapInterpolationMode(mode == ScalingMode.Integer && scale > 1
                ? DCOMPOSITION_BITMAP_INTERPOLATION_MODE_NEAREST_NEIGHBOR
                : DCOMPOSITION_BITMAP_INTERPOLATION_MODE_LINEAR);
            Matrix3x2 matrix = new Matrix3x2 { M11 = scale, M22 = scale, DX = corner.X, DY = corner.Y };
            visual.SetTransform(ref matrix);
            device.Commit();
        }

        public void Dispose()
        {
            if (target != null)
            {
                target.SetRoot(null);
                device.Commit();
            }
            foreach (object com in new object[] { content, visual, target, device })
            {
                if (com != null)
                {
                    Marshal.ReleaseComObject(com);
                }
            }
            content = null;
            visual = null;
            target = null;
            device = null;
            ChangeStyle(source, GWL_EXSTYLE, WS_EX_LAYERED, false);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Matrix3x2
        {
            public float M11, M12, M21, M22, DX, DY;
        }

        // Only the methods used here have real signatures. The others keep the order of the interface.
        [ComImport, Guid("C37EA93A-E7AA-450D-B16F-9746CB0407F3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDCompositionDevice
        {
            void Commit();
            void WaitForCommitCompletion_();
            void GetFrameStatistics_();
            void CreateTargetForHwnd(IntPtr window, [MarshalAs(UnmanagedType.Bool)] bool topmost, out IDCompositionTarget target);
            void CreateVisual(out IDCompositionVisual visual);
            void CreateSurface_();
            void CreateVirtualSurface_();
            void CreateSurfaceFromHandle_();
            void CreateSurfaceFromHwnd(IntPtr window, [MarshalAs(UnmanagedType.IUnknown)] out object surface);
        }

        [ComImport, Guid("EACDD04C-117E-4E17-88F4-D1B12B0E3D89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDCompositionTarget
        {
            void SetRoot(IDCompositionVisual visual);
        }

        [ComImport, Guid("4D93059D-097B-4651-9A60-F0F25116E2F3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDCompositionVisual
        {
            void SetOffsetXAnimation_();
            void SetOffsetX_();
            void SetOffsetYAnimation_();
            void SetOffsetY_();
            void SetTransformObject_();
            void SetTransform(ref Matrix3x2 matrix);
            void SetTransformParent_();
            void SetEffect_();
            void SetBitmapInterpolationMode(int mode);
            void SetBorderMode_();
            void SetClipObject_();
            void SetClip_();
            void SetContent([MarshalAs(UnmanagedType.IUnknown)] object content);
        }

        [DllImport("dcomp.dll")]
        private static extern int DCompositionCreateDevice(IntPtr dxgiDevice, ref Guid id, out IDCompositionDevice device);
    }
}
