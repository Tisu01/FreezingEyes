using FreezeEyes.Models;

namespace FreezeEyes.Settings;

public sealed class AppSettings
{
    public TriggerSettings FreezeTrigger
    {
        get;
        set;
    } = new();

    public bool StartMinimized
    {
        get;
        set;
    } = false;

    public bool EnableHistory
    {
        get;
        set;
    } = true;
}