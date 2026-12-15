namespace Monogatari.Core.Readings;

/// <summary>Says whether a reading carries a usable value and, if not, why.</summary>
public enum Availability
{
    /// <summary>The source reported a value.</summary>
    Available,

    /// <summary>The source answered that it does not report this value.</summary>
    NotReported,

    /// <summary>The platform, driver or provider cannot supply this value.</summary>
    Unsupported,

    /// <summary>The read was attempted and failed.</summary>
    Failed,

    /// <summary>The value is older than the staleness limit.</summary>
    Stale,
}
