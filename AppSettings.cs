using System.Windows.Forms;

namespace TooltipFreezeOverlay
{
    public class AppSettings
    {
        public MouseButtons SelectedTriggerButton { get; set; } = MouseButtons.Left;
        public TriggerMode SelectedTriggerMode { get; set; } = TriggerMode.HoldButton;
        public DetectionType SelectedDetectionType { get; set; } = DetectionType.BoundingBox;
        public int CooldownSeconds { get; set; } = 6;
        public int MaxClickDelayMs { get; set; } = 700;
        public int HoldTimeMs { get; set; } = 2000;
        public int ScanDelayMs { get; set; } = 500;
        public string SaveFolderPath { get; set; } = string.Empty;
        public bool IsAutoSaveEnabled { get; set; } = false;
        public enum TriggerMode
{
    HoldButton,
    DoubleClick,
    TripleClick,
    QuadrupleClick // Dodaj to
}
    }
}