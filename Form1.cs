using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Gma.System.MouseKeyHook;

namespace TooltipFreezeOverlay
{
    public partial class Form1 : Form
    {
        private IKeyboardMouseEvents? _globalHook;

        private bool _isCapturingEnabled = true;
        private bool _isProcessingCapture = false;

        // ============================================================
        // USTAWIENIA WYCINKA - STARY DETEKTOR
        // ============================================================

        // Ten duży padding jest używany WYŁĄCZNIE
        // przez stare tryby detekcji.
        private const int FINAL_PADDING_LEFT = 200;
        private const int FINAL_PADDING_RIGHT = 200;
        private const int FINAL_PADDING_TOP = 200;
        private const int FINAL_PADDING_BOTTOM = 200;

        // ============================================================
        // USTAWIENIA WYCINKA - OPENCV
        // ============================================================

        // OpenCV próbuje znaleźć rzeczywistą granicę tooltipa,
        // dlatego nie dokładamy tutaj 200 px.
        //
        // To jest tylko mały margines bezpieczeństwa.
        private const int OPENCV_FINAL_PADDING_LEFT = 12;
        private const int OPENCV_FINAL_PADDING_RIGHT = 12;
        private const int OPENCV_FINAL_PADDING_TOP = 12;
        private const int OPENCV_FINAL_PADDING_BOTTOM = 12;

        // ============================================================
        // SKANOWANIE
        // ============================================================

        // Aktualnie zostawiamy 600 ms.
        // Można później zwiększyć np. do 1000 / 1500 / 2000.
        private const int MIN_SCAN_TIME_MS = 600;

        // Odstęp pomiędzy kolejnymi próbami.
        private const int DETECTION_INTERVAL_MS = 20;

        // Obszar analizowany wokół kursora.
        private const int CAPTURE_RADIUS_X = 800;
        private const int CAPTURE_RADIUS_Y = 800;

        // Maksymalny ruch myszy podczas przytrzymania.
        private const int MaxJitterPixels = 60;

        // ============================================================
        // USTAWIENIA UŻYTKOWNIKA
        // ============================================================

        private MouseButtons _selectedTriggerButton =
            MouseButtons.Left;

        private TriggerMode _selectedTriggerMode =
            TriggerMode.HoldButton;

        private DetectionType _selectedDetectionType =
            DetectionType.BoundingBox;

        private int _cooldownSeconds = 6;
        private int _maxClickDelayMs = 700;
        private int _holdTimeMs = 2000;
        private int _scanDelayMs = 500;

        private string _saveFolderPath =
            string.Empty;

        private bool _isAutoSaveEnabled =
            false;

        private DateTime _lastSuccessfulCaptureTime =
            DateTime.MinValue;

        private DateTime _lastClickTime =
            DateTime.MinValue;

        private Point _lastClickPosition =
            Point.Empty;

        private int _clickCount = 0;

        // ============================================================
        // LOGIKA PRZYTRZYMANIA
        // ============================================================

        private System.Windows.Forms.Timer? _holdTimer;

        private Point _holdStartPos =
            Point.Empty;

        private bool _isHolding =
            false;

        // ============================================================
        // UI
        // ============================================================

        private Button? _btnToggleCapture;

        private ComboBox? _comboTriggerButton;
        private ComboBox? _comboTriggerMode;
        private ComboBox? _comboDetectionType;

        private NumericUpDown? _numHoldTime;
        private NumericUpDown? _numCooldown;
        private NumericUpDown? _numClickDelay;
        private NumericUpDown? _numScanDelay;

        private CheckBox? _chkAutoSave;

        private TextBox? _txtFolderPath;

        private Button? _btnBrowseFolder;

        private Label? _lblStatus;
        private Label? _lblHoldTime;
        private Label? _lblClickDelay;

        private System.Windows.Forms.Timer? _statusTimer;

        // ============================================================
        // HISTORIA KLATEK BAZOWYCH DLA OPENCV V5
        //
        // Trzymamy kilka starszych pełnoekranowych klatek, żeby
        // OpenCV mogło porównać stan "przed" i "po" pojawieniu się
        // tooltipa. To jest szczególnie ważne dla opisów z czatu.
        // ============================================================

        private const int BASELINE_INTERVAL_MS = 700;
        private const int BASELINE_HISTORY_COUNT = 8;

        // Zabezpiecza przed wielokrotnym cleanupem przy zamykaniu.
        private bool _resourcesDisposed = false;

        private readonly object _baselineLock =
            new object();

        private readonly System.Collections.Generic.List<BaselineFrame>
            _baselineHistory =
                new System.Collections.Generic.List<BaselineFrame>();

        private System.Windows.Forms.Timer? _baselineTimer;

        private readonly string _settingsPath =
            Path.Combine(
                Application.StartupPath,
                "settings.json");

        // ============================================================
        // KONSTRUKTOR
        // ============================================================

        public Form1()
        {
            InitializeComponent();

            BuildControlPanelUI();

            LoadSettings();

            ApplySettingsToUI();

            SetupHoldTimer();

            SetupGlobalHook();

            StartStatusTimer();

            StartBaselineTimer();


        }

        // ============================================================
        // USTAWIENIA
        // ============================================================

        private void SaveSettings()
        {
            var settings =
                new AppSettings
                {
                    SelectedTriggerButton =
                        (int)_selectedTriggerButton,

                    SelectedTriggerMode =
                        _selectedTriggerMode,

                    SelectedDetectionType =
                        _selectedDetectionType,

                    CooldownSeconds =
                        _cooldownSeconds,

                    MaxClickDelayMs =
                        _maxClickDelayMs,

                    HoldTimeMs =
                        _holdTimeMs,

                    ScanDelayMs =
                        _scanDelayMs,

                    SaveFolderPath =
                        _saveFolderPath,

                    IsAutoSaveEnabled =
                        _isAutoSaveEnabled
                };

            try
            {
                File.WriteAllText(
                    _settingsPath,
                    JsonSerializer.Serialize(
                        settings,
                        new JsonSerializerOptions
                        {
                            WriteIndented = true
                        }));
            }
            catch
            {
                // Błąd zapisu ustawień
                // nie blokuje zamknięcia programu.
            }
        }

        private void LoadSettings()
        {
            if (!File.Exists(
                    _settingsPath))
            {
                return;
            }

            try
            {
                AppSettings? settings =
                    JsonSerializer.Deserialize<AppSettings>(
                        File.ReadAllText(
                            _settingsPath));

                if (settings == null)
                    return;

                // ====================================================
                // PRZYCISK
                // ====================================================

                _selectedTriggerButton =
                    Enum.IsDefined(
                        typeof(MouseButtons),
                        settings.SelectedTriggerButton)
                        ? (MouseButtons)
                            settings.SelectedTriggerButton
                        : MouseButtons.Left;

                // ====================================================
                // TRYB AKTYWACJI
                // ====================================================

                _selectedTriggerMode =
                    Enum.IsDefined(
                        typeof(TriggerMode),
                        settings.SelectedTriggerMode)
                        ? settings.SelectedTriggerMode
                        : TriggerMode.HoldButton;

                // ====================================================
                // DETEKTOR
                // ====================================================

                _selectedDetectionType =
                    Enum.IsDefined(
                        typeof(DetectionType),
                        settings.SelectedDetectionType)
                        ? settings.SelectedDetectionType
                        : DetectionType.BoundingBox;

                // ====================================================
                // POZOSTAŁE
                // ====================================================

                _cooldownSeconds =
                    Math.Clamp(
                        settings.CooldownSeconds,
                        1,
                        30);

                _maxClickDelayMs =
                    Math.Clamp(
                        settings.MaxClickDelayMs,
                        200,
                        1500);

                _holdTimeMs =
                    Math.Clamp(
                        settings.HoldTimeMs,
                        500,
                        5000);

                _scanDelayMs =
                    Math.Clamp(
                        settings.ScanDelayMs,
                        0,
                        3000);

                _saveFolderPath =
                    settings.SaveFolderPath
                    ?? string.Empty;

                _isAutoSaveEnabled =
                    settings.IsAutoSaveEnabled;
            }
            catch
            {
                // Uszkodzone ustawienia
                // -> wartości domyślne.
            }
        }

        private void ApplySettingsToUI()
        {
            // ========================================================
            // PRZYCISK
            // ========================================================

            if (_comboTriggerButton != null)
            {
                _comboTriggerButton.SelectedIndex =
                    _selectedTriggerButton switch
                    {
                        MouseButtons.Left => 0,
                        MouseButtons.Right => 1,
                        MouseButtons.Middle => 2,
                        _ => 0
                    };
            }

            // ========================================================
            // TRYB AKTYWACJI
            // ========================================================

            if (_comboTriggerMode != null)
            {
                _comboTriggerMode.SelectedIndex =
                    _selectedTriggerMode switch
                    {
                        TriggerMode.HoldButton => 0,
                        TriggerMode.DoubleClick => 1,
                        TriggerMode.TripleClick => 2,
                        TriggerMode.QuadrupleClick => 3,
                        _ => 0
                    };
            }

            // ========================================================
            // TRYB DETEKCJI
            // ========================================================

            if (_comboDetectionType != null)
            {
                _comboDetectionType.SelectedIndex =
                    _selectedDetectionType switch
                    {
                        DetectionType.BoundingBox => 0,
                        DetectionType.ExactShape => 1,
                        DetectionType.OpenCV => 2,
                        _ => 0
                    };
            }

            // ========================================================
            // CZASY
            // ========================================================

            if (_numHoldTime != null)
            {
                _numHoldTime.Value =
                    Math.Clamp(
                        _holdTimeMs,
                        (int)_numHoldTime.Minimum,
                        (int)_numHoldTime.Maximum);
            }

            if (_numClickDelay != null)
            {
                _numClickDelay.Value =
                    Math.Clamp(
                        _maxClickDelayMs,
                        (int)_numClickDelay.Minimum,
                        (int)_numClickDelay.Maximum);
            }

            if (_numScanDelay != null)
            {
                _numScanDelay.Value =
                    Math.Clamp(
                        _scanDelayMs,
                        (int)_numScanDelay.Minimum,
                        (int)_numScanDelay.Maximum);
            }

            if (_numCooldown != null)
            {
                _numCooldown.Value =
                    Math.Clamp(
                        _cooldownSeconds,
                        (int)_numCooldown.Minimum,
                        (int)_numCooldown.Maximum);
            }

            // ========================================================
            // FOLDER
            // ========================================================

            if (_txtFolderPath != null)
            {
                _txtFolderPath.Text =
                    string.IsNullOrWhiteSpace(
                        _saveFolderPath)
                        ? "Nie wybrano folderu"
                        : _saveFolderPath;
            }

            if (_chkAutoSave != null)
            {
                _chkAutoSave.Checked =
                    _isAutoSaveEnabled;
            }

            if (_btnBrowseFolder != null)
            {
                _btnBrowseFolder.Enabled =
                    _isAutoSaveEnabled;
            }

            if (_txtFolderPath != null)
            {
                _txtFolderPath.ForeColor =
                    _isAutoSaveEnabled &&
                    !string.IsNullOrWhiteSpace(
                        _saveFolderPath)
                        ? Color.White
                        : Color.Gray;
            }

            _clickCount = 0;

            _lastClickTime =
                DateTime.MinValue;

            _lastClickPosition =
                Point.Empty;

            UpdateUIFieldsVisibility();
        }

        // ============================================================
        // PODPIS
        // ============================================================

        // ============================================================
        // APP SETTINGS
        // ============================================================

        public class AppSettings
        {
            public int SelectedTriggerButton
            {
                get;
                set;
            }

            public TriggerMode SelectedTriggerMode
            {
                get;
                set;
            }

            public DetectionType SelectedDetectionType
            {
                get;
                set;
            }

            public int CooldownSeconds
            {
                get;
                set;
            }

            public int MaxClickDelayMs
            {
                get;
                set;
            }

            public int HoldTimeMs
            {
                get;
                set;
            }

            public int ScanDelayMs
            {
                get;
                set;
            }

            public string SaveFolderPath
            {
                get;
                set;
            } = "";

            public bool IsAutoSaveEnabled
            {
                get;
                set;
            }
        }

        // ============================================================
        // UI
        // ============================================================

        private void BuildControlPanelUI()
        {
            // ========================================================
            // NOWOCZESNY CIEMNY PANEL
            // ========================================================

            Color bg = Color.FromArgb(18, 20, 24);
            Color card = Color.FromArgb(27, 30, 36);
            Color cardAlt = Color.FromArgb(32, 36, 43);
            Color border = Color.FromArgb(48, 53, 62);
            Color accent = Color.FromArgb(74, 144, 226);
            Color accentHover = Color.FromArgb(88, 158, 240);
            Color success = Color.FromArgb(52, 168, 83);
            Color danger = Color.FromArgb(205, 68, 68);
            Color textPrimary = Color.FromArgb(240, 242, 245);
            Color textSecondary = Color.FromArgb(160, 166, 176);

            this.SuspendLayout();

            this.Text =
                "Tooltip Freeze Overlay";

            this.ClientSize =
                new Size(
                    420,
                    752);

            this.FormBorderStyle =
                FormBorderStyle.FixedSingle;

            this.MaximizeBox =
                false;

            this.StartPosition =
                FormStartPosition.CenterScreen;

            this.BackColor =
                bg;

            this.ForeColor =
                textPrimary;

            this.Font =
                new Font(
                    "Segoe UI",
                    9f);

            // ========================================================
            // NAGŁÓWEK
            // ========================================================

            Label lblTitle =
                new Label
                {
                    Text = "Tooltip Freeze Overlay",
                    Font = new Font(
                        "Segoe UI Semibold",
                        16f,
                        FontStyle.Bold),
                    ForeColor = textPrimary,
                    Location = new Point(22, 18),
                    AutoSize = true
                };

            Label lblSubtitle =
                new Label
                {
                    Text = "Przechwytywanie opisów i tooltipów z gier",
                    Font = new Font(
                        "Segoe UI",
                        9f),
                    ForeColor = textSecondary,
                    Location = new Point(24, 49),
                    AutoSize = true
                };

            // ========================================================
            // STATUS / ON-OFF
            // ========================================================

            _btnToggleCapture =
                new Button
                {
                    Text = "●  NASŁUCHIWANIE WŁĄCZONE",
                    Location = new Point(22, 82),
                    Size = new Size(376, 42),
                    Font = new Font(
                        "Segoe UI Semibold",
                        10f,
                        FontStyle.Bold),
                    BackColor = success,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    TabStop = false
                };

            _btnToggleCapture.FlatAppearance.BorderSize =
                0;

            _btnToggleCapture.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(62, 180, 93);

            _btnToggleCapture.Click +=
                (s, e) =>
                    ToggleCaptureState();

            // ========================================================
            // KARTA: AKTYWACJA
            // ========================================================

            Panel activationCard =
                CreateCard(
                    new Point(22, 142),
                    new Size(376, 148),
                    card,
                    border);

            Label activationTitle =
                CreateSectionTitle(
                    "AKTYWACJA",
                    new Point(16, 12),
                    textSecondary);

            Label lblButton =
                CreateFieldLabel(
                    "Przycisk",
                    new Point(16, 46),
                    textPrimary);

            _comboTriggerButton =
                CreateCombo(
                    new Point(185, 42),
                    new Size(170, 28),
                    cardAlt,
                    textPrimary);

            _comboTriggerButton.Items.AddRange(
                new object[]
                {
                    "Lewy przycisk",
                    "Prawy przycisk",
                    "Środkowy (rolka)"
                });

            _comboTriggerButton.SelectedIndex =
                0;

            _comboTriggerButton.SelectedIndexChanged +=
                (s, e) =>
                {
                    _selectedTriggerButton =
                        _comboTriggerButton.SelectedIndex switch
                        {
                            1 => MouseButtons.Right,
                            2 => MouseButtons.Middle,
                            _ => MouseButtons.Left
                        };
                };

            Label lblMode =
                CreateFieldLabel(
                    "Sposób aktywacji",
                    new Point(16, 82),
                    textPrimary);

            _comboTriggerMode =
                CreateCombo(
                    new Point(185, 78),
                    new Size(170, 28),
                    cardAlt,
                    textPrimary);

            _comboTriggerMode.Items.AddRange(
                new object[]
                {
                    "Przytrzymanie",
                    "Podwójne kliknięcie",
                    "Potrójne kliknięcie",
                    "Poczwórne kliknięcie"
                });

            _comboTriggerMode.SelectedIndex =
                0;

            _comboTriggerMode.SelectedIndexChanged +=
                (s, e) =>
                {
                    _selectedTriggerMode =
                        _comboTriggerMode.SelectedIndex switch
                        {
                            1 => TriggerMode.DoubleClick,
                            2 => TriggerMode.TripleClick,
                            3 => TriggerMode.QuadrupleClick,
                            _ => TriggerMode.HoldButton
                        };

                    _clickCount = 0;
                    _lastClickTime = DateTime.MinValue;

                    UpdateUIFieldsVisibility();
                };

            activationCard.Controls.Add(
                activationTitle);

            activationCard.Controls.Add(
                lblButton);

            activationCard.Controls.Add(
                _comboTriggerButton);

            activationCard.Controls.Add(
                lblMode);

            activationCard.Controls.Add(
                _comboTriggerMode);

            // ========================================================
            // KARTA: DETEKCJA
            // ========================================================

            Panel detectionCard =
                CreateCard(
                    new Point(22, 304),
                    new Size(376, 92),
                    card,
                    border);

            Label detectionTitle =
                CreateSectionTitle(
                    "DETEKCJA",
                    new Point(16, 12),
                    textSecondary);

            Label lblType =
                CreateFieldLabel(
                    "Metoda wycinania",
                    new Point(16, 48),
                    textPrimary);

            _comboDetectionType =
                CreateCombo(
                    new Point(165, 44),
                    new Size(190, 28),
                    cardAlt,
                    textPrimary);

            _comboDetectionType.Items.AddRange(
                new object[]
                {
                    "Pełny prostokąt (stary)",
                    "Dokładny kształt (stary)",
                    "OpenCV V5 — zalecane"
                });

            _comboDetectionType.SelectedIndex =
                0;

            _comboDetectionType.SelectedIndexChanged +=
                (s, e) =>
                {
                    _selectedDetectionType =
                        _comboDetectionType.SelectedIndex switch
                        {
                            1 => DetectionType.ExactShape,
                            2 => DetectionType.OpenCV,
                            _ => DetectionType.BoundingBox
                        };
                };

            detectionCard.Controls.Add(
                detectionTitle);

            detectionCard.Controls.Add(
                lblType);

            detectionCard.Controls.Add(
                _comboDetectionType);

            // ========================================================
            // KARTA: CZASY
            // ========================================================

            Panel timingCard =
                CreateCard(
                    new Point(22, 410),
                    new Size(376, 168),
                    card,
                    border);

            Label timingTitle =
                CreateSectionTitle(
                    "CZASY",
                    new Point(16, 12),
                    textSecondary);

            _lblHoldTime =
                CreateFieldLabel(
                    "Czas przytrzymania (ms)",
                    new Point(16, 47),
                    textPrimary);

            _numHoldTime =
                CreateNumber(
                    new Point(245, 43),
                    new Size(110, 28),
                    500,
                    5000,
                    100,
                    2000,
                    cardAlt,
                    textPrimary);

            _numHoldTime.ValueChanged +=
                (s, e) =>
                {
                    _holdTimeMs =
                        (int)_numHoldTime.Value;

                    if (_holdTimer != null)
                    {
                        _holdTimer.Interval =
                            _holdTimeMs;
                    }
                };

            _lblClickDelay =
                CreateFieldLabel(
                    "Max opóźnienie kliknięć (ms)",
                    new Point(16, 47),
                    textPrimary);

            _numClickDelay =
                CreateNumber(
                    new Point(245, 43),
                    new Size(110, 28),
                    200,
                    1500,
                    50,
                    700,
                    cardAlt,
                    textPrimary);

            _numClickDelay.ValueChanged +=
                (s, e) =>
                {
                    _maxClickDelayMs =
                        (int)_numClickDelay.Value;
                };

            Label lblScanDelay =
                CreateFieldLabel(
                    "Opóźnienie wycinka (ms)",
                    new Point(16, 84),
                    textPrimary);

            _numScanDelay =
                CreateNumber(
                    new Point(245, 80),
                    new Size(110, 28),
                    0,
                    3000,
                    100,
                    500,
                    cardAlt,
                    textPrimary);

            _numScanDelay.ValueChanged +=
                (s, e) =>
                {
                    _scanDelayMs =
                        (int)_numScanDelay.Value;
                };

            timingCard.Controls.Add(
                timingTitle);

            timingCard.Controls.Add(
                _lblHoldTime);

            timingCard.Controls.Add(
                _numHoldTime);

            timingCard.Controls.Add(
                _lblClickDelay);

            timingCard.Controls.Add(
                _numClickDelay);

            timingCard.Controls.Add(
                lblScanDelay);

            timingCard.Controls.Add(
                _numScanDelay);

            // ========================================================
            // KARTA: ZAPIS
            // ========================================================

            Panel saveCard =
                CreateCard(
                    new Point(22, 592),
                    new Size(376, 72),
                    card,
                    border);

            _chkAutoSave =
                new CheckBox
                {
                    Text = "Automatyczny zapis",
                    Location = new Point(16, 12),
                    AutoSize = true,
                    Font = new Font(
                        "Segoe UI Semibold",
                        9f),
                    ForeColor = textPrimary,
                    BackColor = Color.Transparent
                };

            _txtFolderPath =
                new TextBox
                {
                    Location = new Point(16, 38),
                    Size = new Size(250, 25),
                    ReadOnly = true,
                    BorderStyle = BorderStyle.FixedSingle,
                    BackColor = cardAlt,
                    ForeColor = textSecondary,
                    Text = "Nie wybrano folderu"
                };

            _btnBrowseFolder =
                new Button
                {
                    Text = "Wybierz",
                    Location = new Point(274, 36),
                    Size = new Size(81, 28),
                    BackColor = accent,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Enabled = false,
                    Cursor = Cursors.Hand,
                    TabStop = false
                };

            _btnBrowseFolder.FlatAppearance.BorderSize =
                0;

            _btnBrowseFolder.FlatAppearance.MouseOverBackColor =
                accentHover;

            _btnBrowseFolder.Click +=
                SelectSaveFolder;

            _chkAutoSave.CheckedChanged +=
                (s, e) =>
                {
                    _isAutoSaveEnabled =
                        _chkAutoSave.Checked;

                    if (_btnBrowseFolder != null)
                    {
                        _btnBrowseFolder.Enabled =
                            _isAutoSaveEnabled;
                    }

                    if (_txtFolderPath != null)
                    {
                        _txtFolderPath.ForeColor =
                            _isAutoSaveEnabled &&
                            !string.IsNullOrEmpty(
                                _saveFolderPath)
                                ? textPrimary
                                : textSecondary;
                    }
                };

            saveCard.Controls.Add(
                _chkAutoSave);

            saveCard.Controls.Add(
                _txtFolderPath);

            saveCard.Controls.Add(
                _btnBrowseFolder);

            // ========================================================
            // COOLDOWN
            // ========================================================

            Label lblCooldown =
                CreateFieldLabel(
                    "Cooldown (sekundy)",
                    new Point(16, 121),
                    textPrimary);

            _numCooldown =
                CreateNumber(
                    new Point(245, 117),
                    new Size(110, 28),
                    1,
                    30,
                    1,
                    6,
                    cardAlt,
                    textPrimary);

            _numCooldown.ValueChanged +=
                (s, e) =>
                {
                    _cooldownSeconds =
                        (int)_numCooldown.Value;
                };

            timingCard.Controls.Add(
                lblCooldown);

            timingCard.Controls.Add(
                _numCooldown);

            // ========================================================
            // STATUS
            // ========================================================

            _lblStatus =
                new Label
                {
                    Text = "GOTOWY",
                    Location = new Point(22, 676),
                    Size = new Size(376, 28),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font(
                        "Segoe UI Semibold",
                        9f,
                        FontStyle.Bold),
                    BackColor = Color.FromArgb(27, 52, 38),
                    ForeColor = Color.FromArgb(116, 226, 150)
                };

            this.Controls.Add(
                lblTitle);

            this.Controls.Add(
                lblSubtitle);

            this.Controls.Add(
                _btnToggleCapture);

            this.Controls.Add(
                activationCard);

            this.Controls.Add(
                detectionCard);

            this.Controls.Add(
                timingCard);

            this.Controls.Add(
                saveCard);

            this.Controls.Add(
                _lblStatus);

            // ========================================================
            // PODPIS AUTORA
            // ========================================================

            Label signatureLabel =
                new Label
                {
                    Text = "Tooltip Freeze Overlay  •  Created by Artur Świerczyński",
                    Location = new Point(22, 716),
                    Size = new Size(376, 20),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font(
                        "Segoe UI",
                        8.25f,
                        FontStyle.Italic),
                    ForeColor = Color.FromArgb(
                        105,
                        112,
                        122),
                    BackColor = Color.Transparent,
                    Anchor =
                        AnchorStyles.Left |
                        AnchorStyles.Right |
                        AnchorStyles.Bottom
                };

            this.Controls.Add(
                signatureLabel);

            UpdateUIFieldsVisibility();

            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private static Panel CreateCard(
            Point location,
            Size size,
            Color background,
            Color borderColor)
        {
            Panel panel =
                new Panel
                {
                    Location = location,
                    Size = size,
                    BackColor = background,
                    Padding = new Padding(1)
                };

            panel.Paint +=
                (s, e) =>
                {
                    using Pen pen =
                        new Pen(
                            borderColor);

                    e.Graphics.DrawRectangle(
                        pen,
                        0,
                        0,
                        panel.Width - 1,
                        panel.Height - 1);
                };

            return panel;
        }

        private static Label CreateSectionTitle(
            string text,
            Point location,
            Color color)
        {
            return new Label
            {
                Text = text,
                Location = location,
                AutoSize = true,
                Font = new Font(
                    "Segoe UI Semibold",
                    8.25f,
                    FontStyle.Bold),
                ForeColor = color
            };
        }

        private static Label CreateFieldLabel(
            string text,
            Point location,
            Color color)
        {
            return new Label
            {
                Text = text,
                Location = location,
                AutoSize = true,
                Font = new Font(
                    "Segoe UI",
                    9f),
                ForeColor = color
            };
        }

        private static ComboBox CreateCombo(
            Point location,
            Size size,
            Color background,
            Color foreground)
        {
            return new ComboBox
            {
                Location = location,
                Size = size,
                DropDownStyle =
                    ComboBoxStyle.DropDownList,
                FlatStyle =
                    FlatStyle.Flat,
                BackColor =
                    background,
                ForeColor =
                    foreground
            };
        }

        private static NumericUpDown CreateNumber(
            Point location,
            Size size,
            decimal minimum,
            decimal maximum,
            decimal increment,
            decimal value,
            Color background,
            Color foreground)
        {
            return new NumericUpDown
            {
                Location = location,
                Size = size,
                Minimum = minimum,
                Maximum = maximum,
                Increment = increment,
                Value = value,
                BackColor = background,
                ForeColor = foreground,
                BorderStyle = BorderStyle.FixedSingle,
                TextAlign = HorizontalAlignment.Center
            };
        }

        private void SelectSaveFolder(
            object? sender,
            EventArgs e)
        {
            using FolderBrowserDialog fbd =
                new FolderBrowserDialog();

            fbd.Description =
                "Wybierz folder do automatycznego zapisu wycinków";

            if (fbd.ShowDialog() ==
                DialogResult.OK)
            {
                _saveFolderPath =
                    fbd.SelectedPath;

                if (_txtFolderPath != null)
                {
                    _txtFolderPath.Text =
                        _saveFolderPath;

                    if (_isAutoSaveEnabled)
                    {
                        _txtFolderPath.ForeColor =
                            Color.White;
                    }
                }
            }
        }

        // ============================================================
        // ON / OFF
        // ============================================================

        private void ToggleCaptureState()
        {
            _isCapturingEnabled =
                !_isCapturingEnabled;

            if (_btnToggleCapture == null)
            {
                return;
            }

            if (_isCapturingEnabled)
            {
                _btnToggleCapture.Text =
                    "●  NASŁUCHIWANIE WŁĄCZONE";

                _btnToggleCapture.BackColor =
                    Color.FromArgb(
                        52,
                        168,
                        83);
            }
            else
            {
                _btnToggleCapture.Text =
                    "●  NASŁUCHIWANIE WYŁĄCZONE";

                _btnToggleCapture.BackColor =
                    Color.FromArgb(
                        205,
                        68,
                        68);

                _isHolding =
                    false;

                _clickCount =
                    0;

                _holdTimer?.Stop();
            }
        }

        // ============================================================
        // WIDOCZNOŚĆ PÓL
        // ============================================================

        private void UpdateUIFieldsVisibility()
        {
            bool isHold =
                _selectedTriggerMode ==
                TriggerMode.HoldButton;

            if (_lblHoldTime != null)
            {
                _lblHoldTime.Visible =
                    isHold;
            }

            if (_numHoldTime != null)
            {
                _numHoldTime.Visible =
                    isHold;
            }

            if (_lblClickDelay != null)
            {
                _lblClickDelay.Visible =
                    !isHold;
            }

            if (_numClickDelay != null)
            {
                _numClickDelay.Visible =
                    !isHold;
            }

            if (!isHold &&
                _lblClickDelay != null)
            {
                _lblClickDelay.Text =
                    _selectedTriggerMode ==
                    TriggerMode.DoubleClick
                        ? "Max opóźnienie 2x-klik (ms):"

                        : _selectedTriggerMode ==
                          TriggerMode.TripleClick

                            ? "Max opóźnienie 3x-klik (ms):"

                            : "Max opóźnienie 4x-klik (ms):";
            }
        }

        // ============================================================
        // TIMER PRZYTRZYMANIA
        // ============================================================

        private void SetupHoldTimer()
        {
            _holdTimer =
                new System.Windows.Forms.Timer
                {
                    Interval =
                        _holdTimeMs
                };

            _holdTimer.Tick +=
                async (s, e) =>
                {
                    _holdTimer.Stop();

                    if (_isHolding &&
                        _isCapturingEnabled &&
                        !_isProcessingCapture)
                    {
                        _isHolding =
                            false;

                        double secondsSinceLastCapture =
                            (
                                DateTime.Now -
                                _lastSuccessfulCaptureTime
                            )
                            .TotalSeconds;

                        if (secondsSinceLastCapture >=
                            _cooldownSeconds)
                        {
                            await ProcessCaptureAsync(
                                _holdStartPos);
                        }
                    }
                };
        }

        // ============================================================
        // STATUS
        // ============================================================

        private void StartStatusTimer()
        {
            _statusTimer =
                new System.Windows.Forms.Timer
                {
                    Interval = 200
                };

            _statusTimer.Tick +=
                (s, e) =>
                {
                    if (_lblStatus == null)
                    {
                        return;
                    }

                    if (!_isCapturingEnabled)
                    {
                        _lblStatus.Text =
                            "NASŁUCHIWANIE WYŁĄCZONE";

                        _lblStatus.BackColor =
                            Color.FromArgb(
                                52,
                                42,
                                42);

                        _lblStatus.ForeColor =
                            Color.FromArgb(
                                232,
                                132,
                                132);

                        return;
                    }

                    if (_isProcessingCapture)
                    {
                        string detectorName =
                            _selectedDetectionType switch
                            {
                                DetectionType.OpenCV =>
                                    "OpenCV V5",

                                DetectionType.ExactShape =>
                                    "EXACT",

                                _ =>
                                    "STARY"
                            };

                        _lblStatus.Text =
                            $"ANALIZA  •  {detectorName}";

                        _lblStatus.BackColor =
                            Color.FromArgb(
                                30,
                                48,
                                72);

                        _lblStatus.ForeColor =
                            Color.FromArgb(
                                125,
                                187,
                                255);

                        return;
                    }

                    double elapsed =
                        (
                            DateTime.Now -
                            _lastSuccessfulCaptureTime
                        )
                        .TotalSeconds;

                    if (elapsed <
                        _cooldownSeconds)
                    {
                        double remaining =
                            _cooldownSeconds -
                            elapsed;

                        _lblStatus.Text =
                            $"COOLDOWN  •  {remaining:F1}s";

                        _lblStatus.BackColor =
                            Color.FromArgb(
                                60,
                                47,
                                31);

                        _lblStatus.ForeColor =
                            Color.FromArgb(
                                244,
                                187,
                                92);
                    }
                    else
                    {
                        _lblStatus.Text =
                            "GOTOWY";

                        _lblStatus.BackColor =
                            Color.FromArgb(
                                27,
                                52,
                                38);

                        _lblStatus.ForeColor =
                            Color.FromArgb(
                                116,
                                226,
                                150);
                    }
                };

            _statusTimer.Start();
        }

        // ============================================================
        // BASELINE V5
        // ============================================================

        private void StartBaselineTimer()
        {
            _baselineTimer =
                new System.Windows.Forms.Timer
                {
                    Interval = BASELINE_INTERVAL_MS
                };

            _baselineTimer.Tick +=
                (s, e) =>
                {
                    if (_isProcessingCapture ||
                        !_isCapturingEnabled)
                    {
                        return;
                    }

                    CaptureBaselineFrame();
                };

            CaptureBaselineFrame();

            _baselineTimer.Start();
        }

        private void CaptureBaselineFrame()
        {
            Rectangle screenBounds =
                Screen.PrimaryScreen?.Bounds
                ?? Rectangle.Empty;

            if (screenBounds.Width <= 0 ||
                screenBounds.Height <= 0)
            {
                return;
            }

            Bitmap? screenshot = null;

            try
            {
                screenshot =
                    CaptureScreenRegion(
                        screenBounds);

                BaselineFrame frame =
                    new BaselineFrame
                    {
                        Image = screenshot,
                        ScreenBounds = screenBounds,
                        Timestamp = DateTime.Now
                    };

                screenshot = null;

                lock (_baselineLock)
                {
                    _baselineHistory.Add(
                        frame);

                    while (_baselineHistory.Count >
                           BASELINE_HISTORY_COUNT)
                    {
                        BaselineFrame oldest =
                            _baselineHistory[0];

                        _baselineHistory.RemoveAt(0);

                        oldest.Image.Dispose();
                    }
                }
            }
            catch
            {
                screenshot?.Dispose();
            }
        }

        private Bitmap? CloneBaselineRegion(
            Rectangle requestedScreenRegion,
            int desiredAgeMs)
        {
            lock (_baselineLock)
            {
                if (_baselineHistory.Count == 0)
                {
                    return null;
                }

                DateTime targetTime =
                    DateTime.Now.AddMilliseconds(
                        -Math.Max(
                            0,
                            desiredAgeMs));

                BaselineFrame? selected =
                    null;

                double bestDelta =
                    double.MaxValue;

                // Najpierw szukamy klatki sprzed żądanego momentu.
                foreach (BaselineFrame frame in _baselineHistory)
                {
                    if (frame.Timestamp > targetTime)
                    {
                        continue;
                    }

                    double delta =
                        Math.Abs(
                            (targetTime -
                             frame.Timestamp)
                            .TotalMilliseconds);

                    if (delta < bestDelta)
                    {
                        bestDelta = delta;
                        selected = frame;
                    }
                }

                // Jeżeli nie mamy aż tak starej klatki,
                // bierzemy najstarszą dostępną.
                selected ??=
                    _baselineHistory[0];

                if (!selected.ScreenBounds.Contains(
                        requestedScreenRegion))
                {
                    return null;
                }

                Rectangle localRect =
                    new Rectangle(
                        requestedScreenRegion.X -
                            selected.ScreenBounds.X,

                        requestedScreenRegion.Y -
                            selected.ScreenBounds.Y,

                        requestedScreenRegion.Width,
                        requestedScreenRegion.Height);

                Rectangle imageBounds =
                    new Rectangle(
                        0,
                        0,
                        selected.Image.Width,
                        selected.Image.Height);

                if (!imageBounds.Contains(
                        localRect))
                {
                    return null;
                }

                return selected.Image.Clone(
                    localRect,
                    selected.Image.PixelFormat);
            }
        }

        private int GetDesiredBaselineAgeMs()
        {
            if (_selectedTriggerMode ==
                TriggerMode.HoldButton)
            {
                // Chcemy klatkę jeszcze sprzed rozpoczęcia
                // przytrzymania, a nie klatkę z tooltipem.
                return Math.Min(
                    5400,
                    _holdTimeMs + 450);
            }

            // Dla multi-click cofamy się mniej więcej o sekundę.
            return Math.Min(
                3000,
                Math.Max(
                    900,
                    _maxClickDelayMs + 350));
        }

        // ============================================================
        // GLOBAL HOOK
        // ============================================================

        private void SetupGlobalHook()
        {
            _globalHook =
                Hook.GlobalEvents();

            _globalHook.MouseDownExt +=
                OnGlobalMouseDown;

            _globalHook.MouseUpExt +=
                OnGlobalMouseUp;

            _globalHook.MouseMoveExt +=
                OnGlobalMouseMove;
        }

        // ============================================================
        // MOUSE DOWN
        // ============================================================

        private async void OnGlobalMouseDown(
            object? sender,
            MouseEventExtArgs e)
        {
            if (!_isCapturingEnabled ||
                _isProcessingCapture)
            {
                return;
            }

            if (e.Button !=
                _selectedTriggerButton)
            {
                return;
            }

            DateTime now =
                DateTime.Now;

            Point currentPos =
                e.Location;

            // ========================================================
            // PRZYTRZYMANIE
            // ========================================================

            if (_selectedTriggerMode ==
                TriggerMode.HoldButton)
            {
                double secondsSinceLastCapture =
                    (
                        now -
                        _lastSuccessfulCaptureTime
                    )
                    .TotalSeconds;

                if (secondsSinceLastCapture <
                    _cooldownSeconds)
                {
                    return;
                }

                _isHolding =
                    true;

                _holdStartPos =
                    currentPos;

                if (_holdTimer != null)
                {
                    _holdTimer.Interval =
                        _holdTimeMs;

                    _holdTimer.Start();
                }

                return;
            }

            // ========================================================
            // MULTI CLICK
            // ========================================================

            TimeSpan timePassed =
                now -
                _lastClickTime;

            if (timePassed.TotalMilliseconds <=
                    _maxClickDelayMs &&
                IsWithinJitterRange(
                    _lastClickPosition,
                    currentPos))
            {
                _clickCount++;
            }
            else
            {
                _clickCount =
                    1;
            }

            _lastClickTime =
                now;

            _lastClickPosition =
                currentPos;

            int targetClicks =
                _selectedTriggerMode switch
                {
                    TriggerMode.DoubleClick => 2,
                    TriggerMode.TripleClick => 3,
                    TriggerMode.QuadrupleClick => 4,
                    _ => 1
                };

            if (_clickCount <
                targetClicks)
            {
                return;
            }

            _clickCount =
                0;

            _lastClickTime =
                DateTime.MinValue;

            double secondsSinceCapture =
                (
                    now -
                    _lastSuccessfulCaptureTime
                )
                .TotalSeconds;

            if (secondsSinceCapture <
                _cooldownSeconds)
            {
                return;
            }

            await ProcessCaptureAsync(
                currentPos);
        }

        // ============================================================
        // MOUSE UP
        // ============================================================

        private void OnGlobalMouseUp(
            object? sender,
            MouseEventExtArgs e)
        {
            if (e.Button ==
                _selectedTriggerButton)
            {
                _isHolding =
                    false;

                _holdTimer?.Stop();
            }
        }

        // ============================================================
        // MOUSE MOVE
        // ============================================================

        private void OnGlobalMouseMove(
            object? sender,
            MouseEventExtArgs e)
        {
            if (_isHolding &&
                !IsWithinJitterRange(
                    _holdStartPos,
                    e.Location))
            {
                _isHolding =
                    false;

                _holdTimer?.Stop();
            }
        }

        // ============================================================
        // GŁÓWNA FUNKCJA WYKRYWANIA
        // ============================================================

        private async Task ProcessCaptureAsync(
            Point freezePoint)
        {
            if (_isProcessingCapture ||
                !_isCapturingEnabled)
            {
                return;
            }

            _isProcessingCapture = true;

            Bitmap? finalCroppedTooltip = null;
            Bitmap? previousScreenshot = null;
            Bitmap? openCvBaseline = null;

            try
            {
                // ====================================================
                // OBSZAR SKANOWANIA
                // ====================================================

                Rectangle requestedArea =
                    new Rectangle(
                        freezePoint.X -
                            CAPTURE_RADIUS_X,

                        freezePoint.Y -
                            CAPTURE_RADIUS_Y,

                        CAPTURE_RADIUS_X * 2,
                        CAPTURE_RADIUS_Y * 2);

                Rectangle screenBounds =
                    Screen.PrimaryScreen?.Bounds
                    ?? Rectangle.Empty;

                Rectangle actualCapturedArea =
                    Rectangle.Intersect(
                        requestedArea,
                        screenBounds);

                if (actualCapturedArea.Width <= 0 ||
                    actualCapturedArea.Height <= 0)
                {
                    return;
                }

                // ====================================================
                // KLATKA BAZOWA DLA OPENCV
                //
                // Pobieramy ją PRZED ScanDelay, z historii wcześniejszych
                // klatek. Dla przytrzymania cofamy się dalej niż sam
                // czas przytrzymania.
                // ====================================================

                if (_selectedDetectionType ==
                    DetectionType.OpenCV)
                {
                    openCvBaseline =
                        CloneBaselineRegion(
                            actualCapturedArea,
                            GetDesiredBaselineAgeMs());
                }

                // ====================================================
                // OPÓŹNIENIE PRZED WŁAŚCIWYM SKANEM
                // ====================================================

                if (_scanDelayMs > 0)
                {
                    await Task.Delay(
                        _scanDelayMs);
                }

                if (!_isCapturingEnabled)
                {
                    return;
                }

                TooltipDetector legacyDetector =
                    new TooltipDetector();

                OpenCvTooltipDetector openCvDetector =
                    new OpenCvTooltipDetector();

                DateTime scanEnd =
                    DateTime.Now.AddMilliseconds(
                        MIN_SCAN_TIME_MS);

                Rectangle bestDetectedRect =
                    Rectangle.Empty;

                int bestArea = 0;

                double bestOpenCvScore = 0.0;

                // ====================================================
                // SKAN KOLEJNYCH KLATEK
                // ====================================================

                while (DateTime.Now < scanEnd)
                {
                    if (!_isCapturingEnabled)
                    {
                        break;
                    }

                    using Bitmap rawScreenshot =
                        CaptureScreenRegion(
                            actualCapturedArea);

                    Point mouseInRaw =
                        new Point(
                            freezePoint.X -
                                actualCapturedArea.X,

                            freezePoint.Y -
                                actualCapturedArea.Y);

                    if (_selectedDetectionType ==
                        DetectionType.OpenCV)
                    {
                        OpenCvDetectionResult result =
                            await openCvDetector
                                .FindTooltipAsync(
                                    rawScreenshot,
                                    openCvBaseline,
                                    mouseInRaw);

                        if (result.Found &&
                            result.Score >
                            bestOpenCvScore)
                        {
                            bestOpenCvScore =
                                result.Score;

                            bestDetectedRect =
                                result.Bounds;
                        }
                    }
                    else
                    {
                        Rectangle detectedRect =
                            await legacyDetector
                                .FindTooltipBoundsAsync(
                                    rawScreenshot,
                                    mouseInRaw,
                                    actualCapturedArea.Location,
                                    previousScreenshot);

                        if (detectedRect !=
                            Rectangle.Empty)
                        {
                            int area =
                                detectedRect.Width *
                                detectedRect.Height;

                            if (bestDetectedRect ==
                                    Rectangle.Empty ||
                                area > bestArea)
                            {
                                bestDetectedRect =
                                    detectedRect;

                                bestArea =
                                    area;
                            }
                        }

                        Bitmap nextPrevious =
                            (Bitmap)
                            rawScreenshot.Clone();

                        previousScreenshot?.Dispose();

                        previousScreenshot =
                            nextPrevious;
                    }

                    await Task.Delay(
                        DETECTION_INTERVAL_MS);
                }

                // ====================================================
                // FINALNY SCREEN I CROP
                // ====================================================

                if (bestDetectedRect !=
                    Rectangle.Empty)
                {
                    using Bitmap finalScreenshot =
                        CaptureScreenRegion(
                            actualCapturedArea);

                    Rectangle finalRect;

                    if (_selectedDetectionType ==
                        DetectionType.OpenCV)
                    {
                        finalRect =
                            Rectangle.FromLTRB(
                                bestDetectedRect.Left -
                                    OPENCV_FINAL_PADDING_LEFT,

                                bestDetectedRect.Top -
                                    OPENCV_FINAL_PADDING_TOP,

                                bestDetectedRect.Right +
                                    OPENCV_FINAL_PADDING_RIGHT,

                                bestDetectedRect.Bottom +
                                    OPENCV_FINAL_PADDING_BOTTOM);
                    }
                    else
                    {
                        finalRect =
                            Rectangle.FromLTRB(
                                bestDetectedRect.Left -
                                    FINAL_PADDING_LEFT,

                                bestDetectedRect.Top -
                                    FINAL_PADDING_TOP,

                                bestDetectedRect.Right +
                                    FINAL_PADDING_RIGHT,

                                bestDetectedRect.Bottom +
                                    FINAL_PADDING_BOTTOM);
                    }

                    Rectangle finalBounds =
                        new Rectangle(
                            0,
                            0,
                            finalScreenshot.Width,
                            finalScreenshot.Height);

                    finalRect.Intersect(
                        finalBounds);

                    if (finalRect.Width > 0 &&
                        finalRect.Height > 0)
                    {
                        switch (_selectedDetectionType)
                        {
                            case DetectionType.BoundingBox:

                                finalCroppedTooltip =
                                    CropBitmap(
                                        finalScreenshot,
                                        finalRect);

                                break;

                            case DetectionType.ExactShape:

                                finalCroppedTooltip =
                                    await legacyDetector
                                        .CropExactShapeAsync(
                                            finalScreenshot,
                                            finalRect);

                                break;

                            case DetectionType.OpenCV:

                                finalCroppedTooltip =
                                    CropBitmap(
                                        finalScreenshot,
                                        finalRect);

                                break;
                        }
                    }
                }
            }
            finally
            {
                previousScreenshot?.Dispose();
                openCvBaseline?.Dispose();

                _isProcessingCapture = false;
            }

            // ========================================================
            // WYNIK
            // ========================================================

            if (finalCroppedTooltip != null &&
                _isCapturingEnabled)
            {
                _lastSuccessfulCaptureTime =
                    DateTime.Now;

                if (_isAutoSaveEnabled)
                {
                    AutoSaveImageIfPathSet(
                        finalCroppedTooltip);
                }

                new OverlayForm(
                    finalCroppedTooltip)
                    .Show();
            }
            else if (_isCapturingEnabled)
            {
                new NotFoundNotificationForm()
                    .Show();
            }
        }

        // ============================================================
        // AUTOSAVE
        // ============================================================

        private void AutoSaveImageIfPathSet(
            Bitmap image)
        {
            if (string.IsNullOrWhiteSpace(
                    _saveFolderPath) ||
                !Directory.Exists(
                    _saveFolderPath))
            {
                return;
            }

            try
            {
                string filename =
                    $"Tooltip_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png";

                string fullPath =
                    Path.Combine(
                        _saveFolderPath,
                        filename);

                image.Save(
                    fullPath,
                    ImageFormat.Png);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Błąd podczas automatycznego zapisu pliku:\n{ex.Message}",
                    "Błąd zapisu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // ============================================================
        // JITTER MYSZY
        // ============================================================

        private bool IsWithinJitterRange(
            Point p1,
            Point p2)
        {
            return
                Math.Abs(
                    p1.X -
                    p2.X) <=
                MaxJitterPixels &&

                Math.Abs(
                    p1.Y -
                    p2.Y) <=
                MaxJitterPixels;
        }

        // ============================================================
        // SCREEN CAPTURE
        // ============================================================

        private Bitmap CaptureScreenRegion(
            Rectangle region)
        {
            Bitmap bmp =
                new Bitmap(
                    region.Width,
                    region.Height);

            using Graphics g =
                Graphics.FromImage(
                    bmp);

            g.CopyFromScreen(
                region.Location,
                Point.Empty,
                region.Size);

            return bmp;
        }

        // ============================================================
        // CROP
        // ============================================================

        private Bitmap? CropBitmap(
            Bitmap source,
            Rectangle cropArea)
        {
            Rectangle bounds =
                new Rectangle(
                    0,
                    0,
                    source.Width,
                    source.Height);

            cropArea.Intersect(
                bounds);

            if (cropArea.Width <= 0 ||
                cropArea.Height <= 0)
            {
                return null;
            }

            return source.Clone(
                cropArea,
                source.PixelFormat);
        }


        // ============================================================
        // KLATKA HISTORII BASELINE
        // ============================================================

        private sealed class BaselineFrame
        {
            public Bitmap Image { get; init; } =
                null!;

            public Rectangle ScreenBounds { get; init; } =
                Rectangle.Empty;

            public DateTime Timestamp { get; init; } =
                DateTime.MinValue;
        }

        // ============================================================
        // ZAMKNIĘCIE PROGRAMU
        // ============================================================

        private void DisposeRuntimeResources()
        {
            if (_resourcesDisposed)
            {
                return;
            }

            _resourcesDisposed =
                true;

            try
            {
                _statusTimer?.Stop();
                _statusTimer?.Dispose();
                _statusTimer = null;
            }
            catch
            {
            }

            try
            {
                _holdTimer?.Stop();
                _holdTimer?.Dispose();
                _holdTimer = null;
            }
            catch
            {
            }

            try
            {
                _baselineTimer?.Stop();
                _baselineTimer?.Dispose();
                _baselineTimer = null;
            }
            catch
            {
            }

            try
            {
                if (_globalHook != null)
                {
                    _globalHook.MouseDownExt -=
                        OnGlobalMouseDown;

                    _globalHook.MouseUpExt -=
                        OnGlobalMouseUp;

                    _globalHook.MouseMoveExt -=
                        OnGlobalMouseMove;

                    _globalHook.Dispose();
                    _globalHook = null;
                }
            }
            catch
            {
            }

            lock (_baselineLock)
            {
                foreach (BaselineFrame frame
                         in _baselineHistory)
                {
                    try
                    {
                        frame.Image.Dispose();
                    }
                    catch
                    {
                    }
                }

                _baselineHistory.Clear();
            }
        }

        protected override void OnFormClosing(
            FormClosingEventArgs e)
        {
            SaveSettings();

            DisposeRuntimeResources();

            base.OnFormClosing(
                e);
        }
    }
}