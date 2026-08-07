using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MediaViewer.Core;

namespace MediaViewer
{
    public sealed class ZoomableImageControl : Control
    {
        private const float DefaultZoom = 1f;
        private const float MinimumZoom = 0.1f;
        private const float MaximumZoom = 5f;
        private const float ZoomIncrement = 0.1f;

        private Image? image;
        private float zoom = DefaultZoom;
        private PointF pan = PointF.Empty;
        private bool isPanning;
        private Point lastMousePosition;

        public ZoomableImageControl()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable |
                ControlStyles.UserPaint,
                true);

            BackColor = Color.FromArgb(233, 235, 239);
            Cursor = Cursors.Default;
            TabStop = true;
        }

        public event EventHandler? ZoomChanged;

        public Image? Image
        {
            get => image;
            set
            {
                if (ReferenceEquals(image, value))
                {
                    return;
                }

                Image? previousImage = image;
                image = value;
                ResetView(raiseEvent: true);
                previousImage?.Dispose();
                Invalidate();
            }
        }

        public float Zoom => zoom;

        public PointF Pan => pan;

        public bool IsZoomed => Math.Abs(zoom - DefaultZoom) > 0.001f;

        public bool CanPan => zoom > DefaultZoom + 0.001f;

        public void ResetZoom()
        {
            ResetView(raiseEvent: true);
            Invalidate();
        }

        public void SetZoom(float requestedZoom)
        {
            PointF center = new PointF(ClientSize.Width / 2f, ClientSize.Height / 2f);
            SetZoom(requestedZoom, center);
        }

        public void SetZoom(float requestedZoom, PointF anchor)
        {
            if (image == null || ClientSize.Width <= 0 || ClientSize.Height <= 0)
            {
                return;
            }

            float newZoom = Math.Max(MinimumZoom, Math.Min(MaximumZoom, requestedZoom));
            if (Math.Abs(newZoom - zoom) < 0.001f)
            {
                return;
            }

            pan = ViewportTransformCalculator.CalculatePanForZoom(
                ClientSize,
                image.Size,
                zoom,
                newZoom,
                pan,
                anchor);
            zoom = newZoom;
            OnZoomChanged();
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            Focus();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();

            if (e.Button == MouseButtons.Left && CanPan && image != null)
            {
                isPanning = true;
                lastMousePosition = e.Location;
                Cursor = Cursors.Hand;
                Capture = true;
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (isPanning && image != null)
            {
                PointF requestedPan = new PointF(
                    pan.X + e.X - lastMousePosition.X,
                    pan.Y + e.Y - lastMousePosition.Y);
                pan = ViewportTransformCalculator.ClampPan(
                    ClientSize,
                    image.Size,
                    zoom,
                    requestedPan);
                lastMousePosition = e.Location;
                Invalidate();
            }

            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                StopPanning();
            }

            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (image != null)
            {
                float requestedZoom = zoom + (e.Delta > 0 ? ZoomIncrement : -ZoomIncrement);
                SetZoom(requestedZoom, e.Location);
            }

            base.OnMouseWheel(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            StopPanning();
            base.OnLostFocus(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            if (image != null && ClientSize.Width > 0 && ClientSize.Height > 0)
            {
                pan = ViewportTransformCalculator.ClampPan(ClientSize, image.Size, zoom, pan);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);

            if (image != null && ClientSize.Width > 0 && ClientSize.Height > 0)
            {
                e.Graphics.CompositingQuality = CompositingQuality.HighQuality;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                e.Graphics.SmoothingMode = SmoothingMode.HighQuality;

                RectangleF destination = ViewportTransformCalculator.CalculateDrawRectangle(
                    ClientSize,
                    image.Size,
                    zoom,
                    pan);
                e.Graphics.DrawImage(image, destination);
            }

            base.OnPaint(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Image? ownedImage = image;
                image = null;
                ownedImage?.Dispose();
            }

            base.Dispose(disposing);
        }

        private void ResetView(bool raiseEvent)
        {
            zoom = DefaultZoom;
            pan = PointF.Empty;
            StopPanning();

            if (raiseEvent)
            {
                OnZoomChanged();
            }
        }

        private void StopPanning()
        {
            if (!isPanning)
            {
                return;
            }

            isPanning = false;
            Capture = false;
            Cursor = Cursors.Default;
        }

        private void OnZoomChanged()
        {
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
