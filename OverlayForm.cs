using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TooltipFreezeOverlay
{
    public sealed class OverlayForm : Form
    {
        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HT_CAPTION = 0x2;

        [DllImport("user32.dll")]
        private static extern int SendMessage(
            IntPtr hWnd,
            int msg,
            int wParam,
            int lParam);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        // OverlayForm przejmuje własność bitmapy przekazanej w konstruktorze.
        private Bitmap? _ownedImage;
        private PictureBox? _pictureBox;
        private Panel? _imageContainer;

        private bool _imageDisposed = false;

        private float _currentZoom = 1.0f;
        private int _baseDisplayWidth;
        private int _baseDisplayHeight;

        public OverlayForm(
            Bitmap image)
        {
            if (image == null)
            {
                throw new ArgumentNullException(
                    nameof(image));
            }

            _ownedImage =
                image;

            BuildUI();
        }

        private void BuildUI()
        {
            if (_ownedImage == null)
            {
                return;
            }

            Color background =
                Color.FromArgb(
                    17,
                    19,
                    23);

            Color topBarColor =
                Color.FromArgb(
                    27,
                    30,
                    36);

            Color buttonColor =
                Color.FromArgb(
                    39,
                    44,
                    52);

            Color accent =
                Color.FromArgb(
                    74,
                    144,
                    226);

            Screen? screen =
                Screen.FromPoint(
                    Cursor.Position)
                ?? Screen.PrimaryScreen;

            if (screen == null)
            {
                return;
            }

            Rectangle workingArea =
                screen.WorkingArea;

            int maxDisplayW =
                (int)(
                    workingArea.Width *
                    0.86);

            int maxDisplayH =
                (int)(
                    workingArea.Height *
                    0.82);

            double scale =
                Math.Min(
                    1.0,
                    Math.Min(
                        maxDisplayW /
                        (double)_ownedImage.Width,
                        maxDisplayH /
                        (double)_ownedImage.Height));

            _baseDisplayWidth =
                Math.Max(
                    1,
                    (int)(
                        _ownedImage.Width *
                        scale));

            _baseDisplayHeight =
                Math.Max(
                    1,
                    (int)(
                        _ownedImage.Height *
                        scale));

            this.SuspendLayout();

            this.Text =
                "Tooltip";

            this.FormBorderStyle =
                FormBorderStyle.None;

            this.StartPosition =
                FormStartPosition.CenterScreen;

            this.BackColor =
                background;

            this.Padding =
                new Padding(1);

            this.Size =
                new Size(
                    _baseDisplayWidth + 2,
                    _baseDisplayHeight + 48);

            this.MinimumSize =
                new Size(
                    360,
                    48);

            // Nie wymuszamy TopMost, żeby nie przeszkadzać w grze.
            this.TopMost =
                false;

            Panel topBar =
                new Panel
                {
                    Dock = DockStyle.Top,
                    Height = 46,
                    BackColor = topBarColor,
                    Cursor = Cursors.SizeAll,
                    Padding = new Padding(
                        10,
                        0,
                        0,
                        0)
                };

            Label title =
                new Label
                {
                    Text = "TOOLTIP CAPTURE",
                    Location = new Point(12, 0),
                    Size = new Size(142, 46),
                    TextAlign =
                        ContentAlignment.MiddleLeft,
                    Font =
                        new Font(
                            "Segoe UI Semibold",
                            9f,
                            FontStyle.Bold),
                    ForeColor =
                        Color.FromArgb(
                            225,
                            228,
                            233),
                    Cursor =
                        Cursors.SizeAll
                };

            Label hint =
                new Label
                {
                    Text = "przeciągnij okno",
                    Location = new Point(156, 0),
                    Size = new Size(106, 46),
                    TextAlign =
                        ContentAlignment.MiddleLeft,
                    Font =
                        new Font(
                            "Segoe UI",
                            8.5f),
                    ForeColor =
                        Color.FromArgb(
                            125,
                            132,
                            143),
                    Cursor =
                        Cursors.SizeAll
                };

            Button closeButton =
                CreateTopButton(
                    "✕",
                    44,
                    Color.FromArgb(
                        154,
                        54,
                        54),
                    Color.White);

            Button minimizeButton =
                CreateTopButton(
                    "—",
                    44,
                    buttonColor,
                    Color.White);

            Button saveButton =
                CreateTopButton(
                    "Zapisz",
                    68,
                    accent,
                    Color.White);

            Button zoomInButton =
                CreateTopButton(
                    "+",
                    42,
                    buttonColor,
                    Color.White);

            Button zoomOutButton =
                CreateTopButton(
                    "−",
                    42,
                    buttonColor,
                    Color.White);

            _imageContainer =
                new Panel
                {
                    Dock = DockStyle.Fill,
                    AutoScroll = true,
                    BackColor =
                        Color.FromArgb(
                            8,
                            9,
                            11)
                };

            _pictureBox =
                new PictureBox
                {
                    Image = _ownedImage,
                    SizeMode =
                        PictureBoxSizeMode.Zoom,
                    Size =
                        new Size(
                            _baseDisplayWidth,
                            _baseDisplayHeight),
                    Location =
                        Point.Empty,
                    BackColor =
                        Color.Black,
                    Cursor =
                        Cursors.Hand
                };

            ApplyZoom(
                1.0f);

            zoomInButton.Click +=
                (s, e) =>
                    ApplyZoom(
                        _currentZoom + 0.20f);

            zoomOutButton.Click +=
                (s, e) =>
                    ApplyZoom(
                        _currentZoom - 0.20f);

            saveButton.Click +=
                (s, e) =>
                {
                    if (_ownedImage != null)
                    {
                        SaveImageDialog(
                            _ownedImage);
                    }
                };

            minimizeButton.Click +=
                (s, e) =>
                {
                    this.WindowState =
                        FormWindowState.Minimized;
                };

            closeButton.Click +=
                (s, e) =>
                    this.Close();

            closeButton.Visible =
                true;

            closeButton.BringToFront();

            MouseEventHandler dragWindow =
                (s, e) =>
                {
                    if (e.Button ==
                        MouseButtons.Left)
                    {
                        ReleaseCapture();

                        SendMessage(
                            this.Handle,
                            WM_NCLBUTTONDOWN,
                            HT_CAPTION,
                            0);
                    }
                };

            topBar.MouseDown +=
                dragWindow;

            title.MouseDown +=
                dragWindow;

            hint.MouseDown +=
                dragWindow;

            _pictureBox.MouseWheel +=
                (s, e) =>
                {
                    if (e.Delta > 0)
                    {
                        ApplyZoom(
                            _currentZoom + 0.12f);
                    }
                    else if (e.Delta < 0)
                    {
                        ApplyZoom(
                            _currentZoom - 0.12f);
                    }
                };

            _imageContainer.MouseWheel +=
                (s, e) =>
                {
                    if (e.Delta > 0)
                    {
                        ApplyZoom(
                            _currentZoom + 0.12f);
                    }
                    else if (e.Delta < 0)
                    {
                        ApplyZoom(
                            _currentZoom - 0.12f);
                    }
                };

            topBar.Controls.Add(
                title);

            topBar.Controls.Add(
                hint);

            topBar.Controls.Add(
                zoomOutButton);

            topBar.Controls.Add(
                zoomInButton);

            topBar.Controls.Add(
                saveButton);

            topBar.Controls.Add(
                minimizeButton);

            // X dodajemy na końcu i pozycjonujemy ręcznie.
            // Dzięki temu zawsze jest skrajnie po prawej stronie
            // i nie zależy od kolejności Dock.
            topBar.Controls.Add(
                closeButton);

            Action layoutTopButtons =
                () =>
                {
                    int right =
                        topBar.ClientSize.Width;

                    closeButton.Location =
                        new Point(
                            Math.Max(
                                0,
                                right - closeButton.Width),
                            0);

                    right -=
                        closeButton.Width;

                    minimizeButton.Location =
                        new Point(
                            Math.Max(
                                0,
                                right - minimizeButton.Width),
                            0);

                    right -=
                        minimizeButton.Width;

                    saveButton.Location =
                        new Point(
                            Math.Max(
                                0,
                                right - saveButton.Width),
                            0);

                    right -=
                        saveButton.Width;

                    zoomInButton.Location =
                        new Point(
                            Math.Max(
                                0,
                                right - zoomInButton.Width),
                            0);

                    right -=
                        zoomInButton.Width;

                    zoomOutButton.Location =
                        new Point(
                            Math.Max(
                                0,
                                right - zoomOutButton.Width),
                            0);

                    // Przy bardzo wąskim wycinku chowamy wyłącznie
                    // tekst pomocniczy, NIGDY przycisk X.
                    hint.Visible =
                        topBar.ClientSize.Width >= 560;

                    title.Width =
                        Math.Max(
                            60,
                            Math.Min(
                                142,
                                right - 18));
                };

            topBar.Resize +=
                (s, e) =>
                    layoutTopButtons();

            layoutTopButtons();

            _imageContainer.Controls.Add(
                _pictureBox);

            this.Controls.Add(
                _imageContainer);

            this.Controls.Add(
                topBar);

            this.ResumeLayout(false);
        }

        private static Button CreateTopButton(
            string text,
            int width,
            Color background,
            Color foreground)
        {
            Button button =
                new Button
                {
                    Text = text,
                    Dock = DockStyle.None,
                    Size = new Size(
                        width,
                        46),
                    BackColor = background,
                    ForeColor = foreground,
                    FlatStyle = FlatStyle.Flat,
                    Font =
                        new Font(
                            "Segoe UI Semibold",
                            9f),
                    Cursor = Cursors.Hand,
                    TabStop = false
                };

            button.FlatAppearance.BorderSize =
                0;

            return button;
        }

        private void ApplyZoom(
            float requestedZoom)
        {
            if (_pictureBox == null ||
                _imageContainer == null)
            {
                return;
            }

            _currentZoom =
                Math.Clamp(
                    requestedZoom,
                    0.60f,
                    3.00f);

            int newWidth =
                Math.Max(
                    1,
                    (int)(
                        _baseDisplayWidth *
                        _currentZoom));

            int newHeight =
                Math.Max(
                    1,
                    (int)(
                        _baseDisplayHeight *
                        _currentZoom));

            _pictureBox.Size =
                new Size(
                    newWidth,
                    newHeight);

            _pictureBox.SizeMode =
                _currentZoom <= 1.0f
                    ? PictureBoxSizeMode.Zoom
                    : PictureBoxSizeMode.StretchImage;

            if (_currentZoom <= 1.0f)
            {
                _pictureBox.Location =
                    Point.Empty;
            }
        }

        private void SaveImageDialog(
            Bitmap image)
        {
            using SaveFileDialog sfd =
                new SaveFileDialog
                {
                    Filter =
                        "Obraz PNG (*.png)|*.png|Obraz JPEG (*.jpg)|*.jpg",
                    FileName =
                        $"Tooltip_{DateTime.Now:yyyyMMdd_HHmmss}.png"
                };

            if (sfd.ShowDialog() !=
                DialogResult.OK)
            {
                return;
            }

            ImageFormat format =
                sfd.FileName.EndsWith(
                    ".jpg",
                    StringComparison.OrdinalIgnoreCase)
                    ? ImageFormat.Jpeg
                    : ImageFormat.Png;

            image.Save(
                sfd.FileName,
                format);
        }

        private void DisposeOwnedImage()
        {
            if (_imageDisposed)
            {
                return;
            }

            _imageDisposed =
                true;

            // Najpierw odpinamy obraz od PictureBoxa,
            // żeby kontrolka nie próbowała go malować po Dispose().
            if (_pictureBox != null)
            {
                _pictureBox.Image =
                    null;
            }

            _ownedImage?.Dispose();
            _ownedImage = null;
        }

        protected override void OnFormClosed(
            FormClosedEventArgs e)
        {
            DisposeOwnedImage();

            base.OnFormClosed(
                e);
        }

        protected override void Dispose(
            bool disposing)
        {
            if (disposing)
            {
                DisposeOwnedImage();

                _pictureBox?.Dispose();
                _imageContainer?.Dispose();

                _pictureBox = null;
                _imageContainer = null;
            }

            base.Dispose(
                disposing);
        }
    }
}