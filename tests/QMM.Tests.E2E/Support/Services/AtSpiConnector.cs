using Tmds.DBus.Protocol;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Opens a connection to the AT-SPI2 accessibility bus, whose address the session bus's <c>org.a11y.Bus</c> service
/// hands out. Needs a session bus (<c>dbus-run-session</c>) and a running <c>at-spi-bus-launcher</c>.
/// </summary>
public sealed class AtSpiConnector
{
    /// <summary>
    /// Connects to the accessibility bus.
    /// </summary>
    /// <exception cref="InvalidOperationException">When there is no session bus.</exception>
    public static async Task<AtSpiDesktop> ConnectAsync()
    {
        var sessionAddress = DBusAddress.Session
            ?? throw new InvalidOperationException("No D-Bus session bus. Run the tests under dbus-run-session.");
        string accessibilityAddress;
        using (var session = new DBusConnection(sessionAddress))
        {
            await session.ConnectAsync();
            accessibilityAddress = await session.CallMethodAsync(GetAddressMessage(session), (message, _) => message.GetBodyReader().ReadString(), null);
        }

        var connection = new DBusConnection(accessibilityAddress);
        await connection.ConnectAsync();
        return new AtSpiDesktop(connection);
    }

    // MessageWriter is a ref struct, so the message is built before any await.
    private static MessageBuffer GetAddressMessage(DBusConnection session)
    {
        using var writer = session.GetMessageWriter();
        writer.WriteMethodCallHeader("org.a11y.Bus", "/org/a11y/bus", "org.a11y.Bus", "GetAddress", signature: null, MessageFlags.None);
        return writer.CreateMessage();
    }
}