namespace Monogatari.Core.Readings;

/// <summary>A value, or the reason there is none, together with where it came from.</summary>
/// <typeparam name="T">The type of the value.</typeparam>
/// <param name="Value">The value when the reading is available; otherwise the default.</param>
/// <param name="Availability">Whether the value is usable and, if not, why.</param>
/// <param name="Provenance">Where the reading came from.</param>
public readonly record struct Reading<T>(T? Value, Availability Availability, Provenance Provenance);
