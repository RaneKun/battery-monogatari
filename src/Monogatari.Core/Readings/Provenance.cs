namespace Monogatari.Core.Readings;

/// <summary>Where and when a reading was obtained.</summary>
/// <param name="Source">The kind of source.</param>
/// <param name="Detail">A short, human-readable note about the exact source, such as an IOCTL name.</param>
/// <param name="At">When the reading was taken.</param>
public readonly record struct Provenance(SourceKind Source, string Detail, DateTimeOffset At);
