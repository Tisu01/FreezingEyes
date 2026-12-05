using FreezeEyes.Input;

namespace FreezeEyes.Models;

public sealed class TriggerSettings
{
    public TriggerMouseButton Button
    {
        get;
        set;
    } = TriggerMouseButton.Left;

    public int ClickCount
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
}