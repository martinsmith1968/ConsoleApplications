namespace IniFileHandler.Services;

/// <summary>A single key and its value, with the section it is in (empty for the global section).</summary>
public sealed record IniEntry(string Section, string Key, string Value);
