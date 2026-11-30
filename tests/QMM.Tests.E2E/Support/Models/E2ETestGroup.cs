namespace QMM.Tests.E2E.Support.Models;

/// <summary>
/// The <c>[NotInParallel]</c> key every E2E test shares: they drive one desktop with one mouse and keyboard, so only one
/// QMM window may be under test at a time.
/// </summary>
public static class E2ETestGroup
{
    /// <summary>
    /// The key for <c>[NotInParallel]</c>.
    /// </summary>
    public const string Desktop = "Desktop";
}