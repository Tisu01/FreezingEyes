using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace FreezeEyes;

public class OverlayForm : Form
{
    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(
        IntPtr hWnd,
        int msg,
        int wParam,
        int lParam);

    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HT_CAPTION = 0x2;

    private readonly Bitmap _image;

    private readonly PictureBox _picture;

    private readonly Button _closeButton;
    private readonly Button _saveButton;
    private readonly Button _pinButton;

    private float _zoom = 1.0f;

    public OverlayForm(Bitmap image)
    {
        _image = image;

        Text = "FreezingEyes Overlay";

        FormBorderStyle =
            FormBorderStyle.None;

        StartPosition =
            FormStartPosition.CenterScreen;

        BackColor =
            Color.FromArgb(20, 20, 20);

        Width =
            Math.Min(
                image.Width + 30,
                1400);

        Height =
            Math.Min(
                image.Height + 80,
                1000);

        Panel titleBar =
            new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor =
                    Color.FromArgb(
                        35,
                        35,
                        35)
            };

        Label title =
            new Label
            {
                Text = "FREEZING EYES",

                ForeColor = Color.White,

                Width = 250,

                Height = 48,

                TextAlign =
                    ContentAlignment.MiddleLeft,

                Left = 10
            };

        _saveButton =
    new Button
    {
        Text = "Save",
        Width = 75,
        Height = 36,
        Top = 6,

        BackColor =
            Color.FromArgb(
                74,
                94,
                125),

        ForeColor =
            Color.White,

        FlatStyle =
            FlatStyle.Flat
    };

_saveButton.FlatAppearance.BorderSize = 0;

_pinButton =
    new Button
    {
        Text = "Pin",
        Width = 75,
        Height = 36,
        Top = 6,

        BackColor =
            Color.FromArgb(
                74,
                94,
                125),

        ForeColor =
            Color.White,

        FlatStyle =
            FlatStyle.Flat
    };

_pinButton.FlatAppearance.BorderSize = 0;

        _closeButton =
            new Button
            {
                Text = "✕",

                Width = 46,

                Height = 36,

                Top = 6,

                BackColor =
                    Color.FromArgb(
                        200,
                        60,
                        60),

                ForeColor =
                    Color.White,

                FlatStyle =
                    FlatStyle.Flat
            };

        _closeButton.FlatAppearance.BorderSize = 0;

        titleBar.Resize += (_, _) =>
        {
            _closeButton.Left =
                titleBar.Width -
                _closeButton.Width -
                6;

            _pinButton.Left =
                _closeButton.Left -
                _pinButton.Width -
                8;

            _saveButton.Left =
                _pinButton.Left -
                _saveButton.Width -
                8;
        };

        _picture =
            new PictureBox
            {
                Dock = DockStyle.Fill,

                Image = image,

                BackColor = Color.Black,

                SizeMode =
                    PictureBoxSizeMode.Zoom
            };

        _saveButton.Click +=
            (_, _) => SaveImage();

        _pinButton.Click +=
            (_, _) =>
            {
                TopMost =
                    !TopMost;

if (TopMost)
{
    _pinButton.Text = "Pinned";

    _pinButton.BackColor =
        Color.FromArgb(
            90,
            130,
            190);
}
else
{
    _pinButton.Text = "Pin";

    _pinButton.BackColor =
        Color.FromArgb(
            74,
            94,
            125);
}
            };

        _closeButton.Click +=
            (_, _) =>
            {
                Close();
            };

        titleBar.MouseDown +=
            BeginDrag;

        title.MouseDown +=
            BeginDrag;

        _picture.MouseWheel +=
            Picture_MouseWheel;

        MouseWheel +=
            Picture_MouseWheel;

        KeyPreview = true;

        KeyDown +=
            (_, e) =>
            {
                if (e.KeyCode ==
                    Keys.Escape)
                {
                    Close();
                }
            };

        titleBar.Controls.Add(
            title);

        titleBar.Controls.Add(
            _saveButton);

        titleBar.Controls.Add(
            _pinButton);

        titleBar.Controls.Add(
            _closeButton);

        Controls.Add(
            _picture);

        Controls.Add(
            titleBar);

        // wymusza pierwszy layout
        titleBar.PerformLayout();

        _closeButton.Left =
            titleBar.Width -
            _closeButton.Width -
            6;

        _pinButton.Left =
            _closeButton.Left -
            _pinButton.Width -
            8;

        _saveButton.Left =
            _pinButton.Left -
            _saveButton.Width -
            8;
    }

    private void Picture_MouseWheel(
        object? sender,
        MouseEventArgs e)
    {
        if (e.Delta > 0)
        {
            _zoom += 0.10f;
        }
        else
        {
            _zoom -= 0.10f;
        }

        _zoom =
            Math.Clamp(
                _zoom,
                0.5f,
                4.0f);

        Width =
            Math.Min(
                (int)(_image.Width * _zoom) + 30,
                1800);

        Height =
            Math.Min(
                (int)(_image.Height * _zoom) + 80,
                1200);
    }

    private void SaveImage()
    {
        using SaveFileDialog dialog =
            new();

        dialog.Filter =
            "PNG (*.png)|*.png";

        dialog.FileName =
            $"Capture_{DateTime.Now:yyyyMMdd_HHmmss}.png";

        if (dialog.ShowDialog() !=
            DialogResult.OK)
        {
            return;
        }

        try
        {
            _image.Save(
                dialog.FileName,
                ImageFormat.Png);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Save Error");
        }
    }

    private void BeginDrag(
        object? sender,
        MouseEventArgs e)
    {
        if (e.Button !=
            MouseButtons.Left)
        {
            return;
        }

        ReleaseCapture();

        SendMessage(
            Handle,
            WM_NCLBUTTONDOWN,
            HT_CAPTION,
            0);
    }

    protected override void Dispose(
        bool disposing)
    {
        if (disposing)
        {
            _picture.Image = null;

            _picture.Dispose();

            _image.Dispose();
        }

        base.Dispose(disposing);
    }
}