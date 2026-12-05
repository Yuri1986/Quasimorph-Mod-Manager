namespace QMM.Tests.E2E.Support.Models;

/// <summary>
/// One accessible object on the AT-SPI2 bus: the bus name of the application that owns it and its object path.
/// </summary>
/// <param name="BusName">The owning application's unique bus name.</param>
/// <param name="Path">The object's path.</param>
public sealed record AtSpiElement(string BusName, string Path);