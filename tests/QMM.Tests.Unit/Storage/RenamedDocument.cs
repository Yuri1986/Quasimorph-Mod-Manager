namespace QMM.Tests.Unit.Storage;

/// <summary>
/// Version 2 of <see cref="SampleDocument" />'s shape: <c>name</c> became <c>title</c>.
/// </summary>
public sealed record RenamedDocument(string Title, int Count);