namespace OpenCampfire.Contracts;

/// <summary>
/// A client's edit to a single templated setting. The control API validates
/// the value against the compile-time settings template before persisting.
/// </summary>
/// <param name="Value">The new value; bool/enum settings send it verbatim.</param>
public sealed record OpenCampfireSettingUpdateRequest(string Value);