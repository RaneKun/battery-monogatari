namespace Monogatari.Core.Readings;

/// <summary>Where a reading came from.</summary>
public enum SourceKind
{
    /// <summary>The Windows battery class driver (IOCTLs).</summary>
    BatteryClass,

    /// <summary>The WinRT battery APIs.</summary>
    WinRt,

    /// <summary>The Win32 system power status.</summary>
    PowerStatus,

    /// <summary>Windows Management Instrumentation.</summary>
    Wmi,

    /// <summary>SMBIOS tables.</summary>
    Smbios,

    /// <summary>A snapshot inside a powercfg battery report.</summary>
    ReportSnapshot,

    /// <summary>Computed from other readings.</summary>
    Derived,

    /// <summary>A connected peripheral such as a Bluetooth device.</summary>
    Peripheral,
}
