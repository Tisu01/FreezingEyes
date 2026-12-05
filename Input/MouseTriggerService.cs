using System.Windows.Forms;

namespace FreezeEyes.Input;

public enum TriggerMouseButton
{
    Left,
    Middle,
    Right
}

public sealed class MouseTriggerService
{
    public event Action? Triggered;

    public TriggerMouseButton Button
    {
        get;
        set;
    } = TriggerMouseButton.Left;

    public int RequiredClicks
    {
        get;
        set;
    } = 4;

    public int TimeWindowMs
    {
        get;
        set;
    } = 1500;

    public int CooldownMs
    {
        get;
        set;
    } = 3000;

    private int _currentClicks;

    private DateTime _lastClick =
        DateTime.MinValue;

    private DateTime _lastTrigger =
        DateTime.MinValue;

    public bool Enabled
    {
        get;
        set;
    } = true;

    public void RegisterClick(
        MouseButtons button)
    {
        if (!Enabled)
        {
            return;
        }

        if (!Matches(button))
        {
            return;
        }

        DateTime now =
            DateTime.Now;

        if ((now - _lastTrigger)
            .TotalMilliseconds <
            CooldownMs)
        {
            return;
        }

        if ((now - _lastClick)
            .TotalMilliseconds >
            TimeWindowMs)
        {
            _currentClicks = 0;
        }

        _lastClick = now;

        _currentClicks++;

        if (_currentClicks >=
            RequiredClicks)
        {
            _currentClicks = 0;

            _lastTrigger = now;

            Triggered?.Invoke();
        }
    }

    private bool Matches(
        MouseButtons button)
    {
        return Button switch
        {
            TriggerMouseButton.Left =>
                button ==
                MouseButtons.Left,

            TriggerMouseButton.Middle =>
                button ==
                MouseButtons.Middle,

            TriggerMouseButton.Right =>
                button ==
                MouseButtons.Right,

            _ => false
        };
    }

    public void Reset()
    {
        _currentClicks = 0;

        _lastClick =
            DateTime.MinValue;
    }

    public void Configure(
        TriggerMouseButton button,
        int clickCount,
        int timeWindowMs,
        int cooldownMs)
    {
        Button = button;

        RequiredClicks =
            Math.Max(
                2,
                clickCount);

        TimeWindowMs =
            Math.Max(
                250,
                timeWindowMs);

        CooldownMs =
            Math.Max(
                0,
                cooldownMs);
    }
}