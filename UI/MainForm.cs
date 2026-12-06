using FreezeEyes.Capture;
using FreezeEyes.Models;
using System.Drawing;
using FreezeEyes.Settings;
using FreezeEyes.Input;


namespace FreezeEyes;

public class MainForm : Form
{

    private readonly GlobalMouseHook
    _mouseHook =
        new();

private readonly MouseTriggerService
    _trigger =
        new();

    private readonly ScreenCaptureService _captureService =
        new();

    private readonly HistoryManager _history =
        new();

    private Panel _sidebar = null!;
    private Panel _header = null!;
    private Panel _content = null!;

    private Button _freezeButton = null!;
    private Button _historyButton = null!;
    private Button _settingsButton = null!;
    private Button _exitButton = null!;
    private Button _detectButton = null!;

public MainForm()
{
    BuildUi();

    SettingsManager settingsManager =
        new();

    AppSettings settings =
        settingsManager.Load();

    _trigger.Configure(
        settings.FreezeTrigger.Button,
        settings.FreezeTrigger.ClickCount,
        settings.FreezeTrigger.TimeWindowMs,
        settings.FreezeTrigger.CooldownMs);

    _mouseHook.MouseClicked +=
        button =>
        {
            _trigger.RegisterClick(
                button);
        };

        _mouseHook.MouseReleased +=
    button =>
    {
        // Future Hold Trigger
    };

    _trigger.Triggered +=
        () =>
        {
            BeginInvoke(
                () =>
                {
                    FreezeButton_Click(
                        null,
                        EventArgs.Empty);
                });
        };

    _mouseHook.Start();
}

    private void BuildUi()
    {
        Text = "FreezingEyes 2.0";

        Width = 1400;
        Height = 850;

        MinimumSize =
            new Size(1200, 750);

        StartPosition =
            FormStartPosition.CenterScreen;

        BackColor =
            Color.FromArgb(18, 20, 24);

        _sidebar =
            new Panel
            {
                Dock = DockStyle.Left,
                Width = 230,
                BackColor =
                    Color.FromArgb(
                        25,
                        28,
                        34)
            };

        _header =
            new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor =
                    Color.FromArgb(
                        30,
                        34,
                        40)
            };

        _content =
            new Panel
            {
                Dock = DockStyle.Fill,
                BackColor =
                    Color.FromArgb(
                        18,
                        20,
                        24)
            };

        Label title =
            new Label
            {
                Text = "FREEZING EYES",

                ForeColor =
                    Color.White,

                Font =
                    new Font(
                        "Segoe UI",
                        18,
                        FontStyle.Bold),

                AutoSize = true,

                Left = 20,
                Top = 17
            };

        _header.Controls.Add(title);

        _freezeButton =
            CreateMenuButton(
                "Freeze Screen");

        _detectButton =
            CreateMenuButton(
                "Dashboard");

        _historyButton =
            CreateMenuButton(
                "History");

        _settingsButton =
            CreateMenuButton(
                "Settings");

        _exitButton =
            CreateMenuButton(
                "Exit");

        _freezeButton.Top = 120;
        _detectButton.Top = 185;
        _historyButton.Top = 250;
        _settingsButton.Top = 315;
        _exitButton.Top = 380;

        _freezeButton.Click +=
            FreezeButton_Click;

            _detectButton.Click +=
            (_, _) =>
            {
                _trigger.Enabled = false;

                ShowHomeView();
            };

        _historyButton.Click +=
            (_, _) =>
            {
                ShowHistoryView();
            };

_settingsButton.Click +=
(_, _) =>
{
    _trigger.Enabled = false;

    ShowSettingsView();
};


        _exitButton.Click +=
            (_, _) =>
            {
                Close();
            };

        _sidebar.Controls.Add(
            _freezeButton);

        _sidebar.Controls.Add(
            _detectButton);

        _sidebar.Controls.Add(
            _historyButton);

        _sidebar.Controls.Add(
            _settingsButton);

        _sidebar.Controls.Add(
            _exitButton);

        Controls.Add(_content);
        Controls.Add(_header);
        Controls.Add(_sidebar);

        ShowHomeView();
        _trigger.Enabled = true;
    }

    private Button CreateMenuButton(
        string text)
    {
        Button button =
            new Button
            {
                Text = text,

                Width = 180,
                Height = 50,

                Left = 20,

                FlatStyle =
                    FlatStyle.Flat,

                BackColor =
                    Color.FromArgb(
                        40,
                        44,
                        52),

                ForeColor =
                    Color.White,

                Font =
                    new Font(
                        "Segoe UI",
                        10,
                        FontStyle.Bold)
            };

        button.FlatAppearance.BorderSize = 0;

        return button;
    }

    private void ShowHomeView()
    {
        _content.Controls.Clear();

        Label info =
            new Label
            {
                Text =
$@"FreezingEyes 2.0

A lightweight accessibility tool for capturing
and pinning screen regions.

Features

✓ Region Capture
✓ Persistent History
✓ Overlay Windows
✓ Multi-Monitor Support
✓ Custom Mouse Triggers

Stored Captures: {_history.Items.Count}", 

                ForeColor =
                    Color.White,

                Font =
                    new Font(
                        "Segoe UI",
                        12),

                AutoSize = true,

                Left = 30,
                Top = 30
            };

        _content.Controls.Add(info);
    }

private void ShowHistoryView()
{
    _content.Controls.Clear();

    Label title =
        new Label
        {
            Text = "History",

            ForeColor =
                Color.White,

            Font =
                new Font(
                    "Segoe UI",
                    18,
                    FontStyle.Bold),

            AutoSize = true,

            Left = 20,
            Top = 20
        };

    Button clearButton =
        new Button
        {
            Text = "Clear History",

            Width = 160,
            Height = 45,

            Left = 220,
            Top = 15,

            FlatStyle =
                FlatStyle.Flat,

            BackColor =
                Color.FromArgb(
                    170,
                    60,
                    60),

            ForeColor =
                Color.White
        };

    clearButton.FlatAppearance.BorderSize = 0;

    clearButton.Click +=
        (_, _) =>
        {
            _history.Clear();

            ShowHistoryView();
        };

    FlowLayoutPanel historyPanel =
        new FlowLayoutPanel
        {
            Left = 20,
            Top = 80,

            Width =
                _content.Width - 40,

            Height =
                _content.Height - 100,

            Anchor =
                AnchorStyles.Top |
                AnchorStyles.Bottom |
                AnchorStyles.Left |
                AnchorStyles.Right,

            AutoScroll = true,

            BackColor =
                Color.FromArgb(
                    18,
                    20,
                    24)
        };

    foreach (var item in _history.Items)
    {
        Panel card =
            new Panel
            {
                Width = 260,
                Height = 240,

                Margin =
                    new Padding(10),

                BackColor =
                    Color.FromArgb(
                        35,
                        40,
                        48)

                        
            };

        PictureBox preview =
            new PictureBox
            {
                Width = 240,
                Height = 160,

                Left = 10,
                Top = 10,

                SizeMode =
                    PictureBoxSizeMode.Zoom,

                Image = item.Image,

                Cursor = Cursors.Hand
            };

        Label name =
            new Label
            {
                Text = item.Name,

                Left = 10,
                Top = 180,

                Width = 240,

                ForeColor =
                    Color.White
            };

        Label time =
            new Label
            {
                Text =
                    item.CreatedAt
                        .ToString(
                            "yyyy-MM-dd HH:mm:ss"),

                Left = 10,
                Top = 205,

                Width = 240,

                ForeColor =
                    Color.Silver
            };

            Button deleteButton =
    new Button
    {
        Text = "✕",

        Width = 28,
        Height = 28,

        Left = 220,
        Top = 10,

        FlatStyle =
            FlatStyle.Flat,

        BackColor =
            Color.FromArgb(
                180,
                60,
                60),

        ForeColor =
            Color.White
    };

deleteButton.FlatAppearance.BorderSize = 0;

deleteButton.Click +=
    (_, _) =>
    {
        

        var internalList =
            typeof(HistoryManager)
                .GetField(
                    "_items",
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance)
                ?.GetValue(_history)
                as List<CaptureHistoryItem>;

        _history.Remove(item);

        ShowHistoryView();
    };

        void OpenCapture()
        {
            if (item.Image == null)
            {
                return;
            }

            new OverlayForm(
                (Bitmap)item.Image.Clone())
                .Show();
        }

        preview.Click +=
            (_, _) => OpenCapture();

        card.Click +=
            (_, _) => OpenCapture();

        card.Controls.Add(preview);
        card.Controls.Add(name);
        card.Controls.Add(time);
        card.Controls.Add(deleteButton);
        deleteButton.BringToFront();

        historyPanel.Controls.Add(card);
    }

    _content.Controls.Add(
        title);

    _content.Controls.Add(
        clearButton);

    _content.Controls.Add(
        historyPanel);
}

private void ShowSettingsView()
{
    _content.Controls.Clear();

    SettingsManager settingsManager =
        new();

    AppSettings settings =
        settingsManager.Load();

    Label title =
        new Label
        {
            Text = "Settings",

            ForeColor = Color.White,

            Font =
                new Font(
                    "Segoe UI",
                    18,
                    FontStyle.Bold),

            AutoSize = true,

            Left = 30,
            Top = 20
        };

    Label triggerLabel =
        new Label
        {
            Text = "Trigger Button",

            ForeColor = Color.White,

            AutoSize = true,

            Left = 30,
            Top = 90
        };

    ComboBox triggerCombo =
        new ComboBox
        {
            Left = 30,
            Top = 115,
            Width = 250,
            DropDownStyle =
                ComboBoxStyle.DropDownList
        };

    triggerCombo.Items.AddRange(
        new[]
        {
            "Left",
            "Middle",
            "Right"
        });

    triggerCombo.SelectedIndex =
        (int)settings
            .FreezeTrigger
            .Button;

    Label clicksLabel =
        new Label
        {
            Text = "Click Count",

            ForeColor = Color.White,

            AutoSize = true,

            Left = 30,
            Top = 170
        };

    NumericUpDown clicks =
        new NumericUpDown
        {
            Left = 30,
            Top = 195,
            Width = 250,

            Minimum = 2,
            Maximum = 10,

            Value =
                settings
                    .FreezeTrigger
                    .ClickCount
        };

    Label timeLabel =
        new Label
        {
            Text = "Time Window (ms)",

            ForeColor = Color.White,

            AutoSize = true,

            Left = 30,
            Top = 250
        };

    NumericUpDown timeWindow =
        new NumericUpDown
        {
            Left = 30,
            Top = 275,
            Width = 250,

            Minimum = 250,
            Maximum = 10000,

            Increment = 250,

            Value =
                settings
                    .FreezeTrigger
                    .TimeWindowMs
        };

    Label cooldownLabel =
        new Label
        {
            Text = "Cooldown (ms)",

            ForeColor = Color.White,

            AutoSize = true,

            Left = 30,
            Top = 330
        };

    NumericUpDown cooldown =
        new NumericUpDown
        {
            Left = 30,
            Top = 355,
            Width = 250,

            Minimum = 0,
            Maximum = 30000,

            Increment = 500,

            Value =
                settings
                    .FreezeTrigger
                    .CooldownMs
        };

    CheckBox historyEnabled =
        new CheckBox
        {
            Text =
                "Enable History",

            Left = 30,
            Top = 420,

            Width = 250,

            ForeColor = Color.White,

            Checked =
                settings.EnableHistory
        };

    Label preview =
        new Label
        {
            Left = 350,
            Top = 115,

            Width = 350,
            Height = 120,

            ForeColor =
                Color.FromArgb(
                    120,
                    180,
                    255),

            Font =
                new Font(
                    "Segoe UI",
                    11,
                    FontStyle.Bold)
        };

    void UpdatePreview()
    {
        preview.Text =
$@"Current Trigger

{triggerCombo.SelectedItem} Mouse × {clicks.Value}

within {timeWindow.Value} ms

Cooldown {cooldown.Value} ms";
    }

    triggerCombo.SelectedIndexChanged +=
        (_, _) => UpdatePreview();

    clicks.ValueChanged +=
        (_, _) => UpdatePreview();

    timeWindow.ValueChanged +=
        (_, _) => UpdatePreview();

    cooldown.ValueChanged +=
        (_, _) => UpdatePreview();

    UpdatePreview();

    Button saveButton =
        new Button
        {
            Text =
                "Save Settings",

            Width = 220,
            Height = 50,

            Left = 30,
            Top = 480,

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

    saveButton.FlatAppearance.BorderSize = 0;

 saveButton.Click +=
    (_, _) =>
    {
        settings
            .FreezeTrigger
            .Button =
            (TriggerMouseButton)
            triggerCombo
            .SelectedIndex;

        settings
            .FreezeTrigger
            .ClickCount =
            (int)clicks.Value;

        settings
            .FreezeTrigger
            .TimeWindowMs =
            (int)timeWindow.Value;

        settings
            .FreezeTrigger
            .CooldownMs =
            (int)cooldown.Value;

        settings.EnableHistory =
            historyEnabled.Checked;

        settingsManager.Save(
            settings);

        _trigger.Configure(
            settings.FreezeTrigger.Button,
            settings.FreezeTrigger.ClickCount,
            settings.FreezeTrigger.TimeWindowMs,
            settings.FreezeTrigger.CooldownMs);

        MessageBox.Show(
            "Settings saved.");
    };
        

    _content.Controls.Add(title);

    _content.Controls.Add(triggerLabel);
    _content.Controls.Add(triggerCombo);

    _content.Controls.Add(clicksLabel);
    _content.Controls.Add(clicks);

    _content.Controls.Add(timeLabel);
    _content.Controls.Add(timeWindow);

    _content.Controls.Add(cooldownLabel);
    _content.Controls.Add(cooldown);

    _content.Controls.Add(historyEnabled);

    _content.Controls.Add(preview);

    _content.Controls.Add(saveButton);
}

private void FreezeButton_Click(
    object? sender,
    EventArgs e)
    {
    _trigger.Enabled = false;

    try
    {
        Hide();

        Thread.Sleep(150);

        using Bitmap screenshot =
            _captureService
                .CaptureScreen();

        using SelectionOverlayForm overlay =
            new SelectionOverlayForm(
                (Bitmap)screenshot.Clone());

        if (overlay.ShowDialog() ==
            DialogResult.OK)
        {
            Rectangle rect =
                overlay.SelectedRectangle;

            if (rect.Width > 5 &&
                rect.Height > 5)
            {
                Bitmap cropped =
                    _captureService
                        .CropRegion(
                            screenshot,
                            rect);

                _history.Add(
                    cropped);

                new OverlayForm(
                    cropped)
                    .Show();
            }
        }

            Show();

            ShowHomeView();
        }
        finally
        {
            _trigger.Enabled = true;
        }
    }
protected override void Dispose(
    bool disposing)
{
    if (disposing)
    {
        _mouseHook.Dispose();
    }

    base.Dispose(disposing);
}
}