using System.Drawing;

namespace FreezeEyes;

public class SelectionOverlayForm : Form
{
    private readonly Bitmap _screen;

    private bool _selecting;

    private Point _start;

    private Rectangle _selection;

    public Rectangle SelectedRectangle =>
        _selection;

    public SelectionOverlayForm(
        Bitmap screenshot)
    {
        _screen =
            screenshot;

        FormBorderStyle =
            FormBorderStyle.None;

        Rectangle bounds =
    SystemInformation.VirtualScreen;

StartPosition =
    FormStartPosition.Manual;

Location =
    bounds.Location;

Size =
    bounds.Size;


        TopMost = true;

        DoubleBuffered = true;

        Cursor = Cursors.Cross;

        KeyPreview = true;

        BackgroundImage = _screen;

        BackgroundImageLayout =
            ImageLayout.None;

        MouseDown += SelectionOverlay_MouseDown;
        MouseMove += SelectionOverlay_MouseMove;
        MouseUp += SelectionOverlay_MouseUp;

        KeyDown += SelectionOverlay_KeyDown;

        KeyDown += SelectionOverlay_KeyDown;

System.Windows.Forms.Timer timeout =
    new System.Windows.Forms.Timer();

timeout.Interval = 30000;

timeout.Tick +=
    (_, _) =>
    {
        timeout.Stop();

        DialogResult =
            DialogResult.Cancel;

        Close();
    };

timeout.Start();
    }

    private void SelectionOverlay_MouseDown(
        object? sender,
        MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;

        _selecting = true;

        _start = e.Location;

        _selection = Rectangle.Empty;

        Invalidate();
    }

    private void SelectionOverlay_MouseMove(
        object? sender,
        MouseEventArgs e)
    {
        if (!_selecting)
            return;

        _selection =
            CreateRectangle(
                _start,
                e.Location);

        Invalidate();
    }

private void SelectionOverlay_MouseUp(
    object? sender,
    MouseEventArgs e)
{
    if (e.Button != MouseButtons.Left)
        return;

    _selecting = false;

    Invalidate();

    if (_selection.Width > 5 &&
        _selection.Height > 5)
    {
        DialogResult =
            DialogResult.OK;

        Close();
    }
}

    private void SelectionOverlay_KeyDown(
        object? sender,
        KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            DialogResult =
                DialogResult.Cancel;

            Close();
        }

        if (e.KeyCode == Keys.Enter)
        {
            DialogResult =
                DialogResult.OK;

            Close();
        }
    }

    protected override void OnPaint(
        PaintEventArgs e)
    {
        base.OnPaint(e);

        using Brush darkBrush =
            new SolidBrush(
                Color.FromArgb(
                    120,
                    Color.Black));

        e.Graphics.FillRectangle(
            darkBrush,
            ClientRectangle);

        if (_selection.Width > 0 &&
            _selection.Height > 0)
        {
            e.Graphics.DrawImage(
                _screen,
                _selection,
                _selection,
                GraphicsUnit.Pixel);

            using Pen pen =
                new Pen(
                    Color.Lime,
                    2);

            e.Graphics.DrawRectangle(
                pen,
                _selection);

            string text =
                $"{_selection.Width} x {_selection.Height}";

            using Font font =
                new Font(
                    "Segoe UI",
                    11,
                    FontStyle.Bold);

            SizeF size =
                e.Graphics.MeasureString(
                    text,
                    font);

            Rectangle labelRect =
                new Rectangle(
                    _selection.X,
                    Math.Max(
                        0,
                        _selection.Y - 30),
                    (int)size.Width + 10,
                    25);

            using SolidBrush back =
                new SolidBrush(
                    Color.Black);

            e.Graphics.FillRectangle(
                back,
                labelRect);

            e.Graphics.DrawString(
                text,
                font,
                Brushes.White,
                labelRect.X + 5,
                labelRect.Y + 3);
        }
    }

    private Rectangle CreateRectangle(
        Point p1,
        Point p2)
    {
        int x =
            Math.Min(
                p1.X,
                p2.X);

        int y =
            Math.Min(
                p1.Y,
                p2.Y);

        int w =
            Math.Abs(
                p2.X - p1.X);

        int h =
            Math.Abs(
                p2.Y - p1.Y);

        return new Rectangle(
            x,
            y,
            w,
            h);
    }

    
}