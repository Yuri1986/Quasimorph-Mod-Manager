using System.Diagnostics;

using QMM.Tests.E2E.Support.Models;

using Tmds.DBus.Protocol;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// A small AT-SPI2 client over D-Bus, the Linux twin of the Appium session: Avalonia publishes every control on the
/// accessibility bus with its <c>AutomationProperties.AutomationId</c> as the AT-SPI <c>AccessibleId</c>, so the
/// Windows flows' locators work here too (plan 130, spike of 2026-12-05). It finds elements in every application on
/// the bus, clicks them through their AT-SPI action, and reads their text. Waits poll.
/// </summary>
public sealed class AtSpiDesktop(DBusConnection connection) : IDisposable
{
    private const string RegistryName = "org.a11y.atspi.Registry";
    private const string RootPath = "/org/a11y/atspi/accessible/root";
    private const string AccessibleInterface = "org.a11y.atspi.Accessible";
    private const string ActionInterface = "org.a11y.atspi.Action";
    private const string TextInterface = "org.a11y.atspi.Text";
    private const string EditableTextInterface = "org.a11y.atspi.EditableText";
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";
    private const int MaxDepth = 64;

    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
    // Buttons and menu items click; list items (library rows, queue entries) select.
    private static readonly string[] ClickActions = ["click", "press", "activate", "select"];

    // AT-SPI state bits (atspi-constants.h): ATSPI_STATE_ENABLED and ATSPI_STATE_SENSITIVE, both in the first word.
    private const uint EnabledState = 1u << 8;
    private const uint SensitiveState = 1u << 24;

    private readonly DBusConnection _connection = connection;

    /// <summary>
    /// Limits every search to the application of this process, or searches every application when
    /// <see langword="null" /> (the default). Lets a test ignore a QMM that an earlier test left on the bus.
    /// </summary>
    public int? ProcessId { get; set; }

    /// <summary>
    /// Waits for the element with <paramref name="automationId" /> in any application on the bus.
    /// </summary>
    /// <exception cref="TimeoutException">When it doesn't appear in time.</exception>
    public async Task<AtSpiElement> FindAsync(string automationId, TimeSpan? timeout = null)
    {
        var stopwatch = Stopwatch.StartNew();
        var limit = timeout ?? DefaultTimeout;
        while (true)
        {
            if (await TryFindAsync(automationId) is { } found)
            {
                return found;
            }

            if (stopwatch.Elapsed > limit)
            {
                throw new TimeoutException($"Waited {limit.TotalSeconds:0} s for {automationId} to appear on the AT-SPI bus.");
            }

            await Task.Delay(PollInterval);
        }
    }

    /// <summary>
    /// The element with <paramref name="automationId" />, or <see langword="null" /> when no application shows it now.
    /// </summary>
    public async Task<AtSpiElement?> TryFindAsync(string automationId)
    {
        foreach (var application in await ChildrenAsync(new AtSpiElement(RegistryName, RootPath)))
        {
            if (ProcessId is { } processId && await ProcessIdOfAsync(application.BusName) != processId)
            {
                continue;
            }

            if (await FindBelowAsync(application, automationId, depth: 0) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>
    /// Waits for the element and runs its click action.
    /// </summary>
    /// <exception cref="InvalidOperationException">When the element has no click action.</exception>
    public async Task ClickAsync(string automationId, TimeSpan? timeout = null)
    {
        var element = await FindAsync(automationId, timeout);
        var actions = await CallAsync(element, ActionInterface, "GetActions", ReadActionNames);
        var index = actions.FindIndex(name => ClickActions.Contains(name, StringComparer.OrdinalIgnoreCase));
        if (index < 0)
        {
            throw new InvalidOperationException($"{automationId} has no click action (actions: {string.Join(", ", actions)}).");
        }

        await _connection.CallMethodAsync(Message(element, ActionInterface, "DoAction", "i", index), (message, _) => message.GetBodyReader().ReadBool(), null);
    }

    /// <summary>
    /// Waits for the element and replaces its text (AT-SPI EditableText).
    /// </summary>
    public async Task TypeAsync(string automationId, string text, TimeSpan? timeout = null)
    {
        var element = await FindAsync(automationId, timeout);
        await _connection.CallMethodAsync(Message(element, EditableTextInterface, "SetTextContents", "s", text), (message, _) => message.GetBodyReader().ReadBool(), null);
    }

    /// <summary>
    /// Waits for the element and reads its text: the AT-SPI Text content, or its accessible name when it has none.
    /// </summary>
    public async Task<string> ReadTextAsync(string automationId, TimeSpan? timeout = null)
    {
        var element = await FindAsync(automationId, timeout);
        try
        {
            var text = await _connection.CallMethodAsync(Message(element, TextInterface, "GetText", "ii", 0, -1), (message, _) => message.GetBodyReader().ReadString(), null);
            if (!string.IsNullOrEmpty(text))
            {
                return text;
            }
        }
        catch (DBusExceptionBase)
        {
            // Not every element implements Text; the name holds a TextBlock's text.
        }

        return await PropertyAsync(element, "Name");
    }

    /// <summary>
    /// Waits for the element and tells whether it is enabled (AT-SPI states Enabled and Sensitive).
    /// </summary>
    public async Task<bool> IsEnabledAsync(string automationId, TimeSpan? timeout = null)
    {
        var element = await FindAsync(automationId, timeout);
        var states = await CallAsync(element, AccessibleInterface, "GetState", (message, _) => message.GetBodyReader().ReadArrayOfUInt32());
        return states.Length > 0 && (states[0] & EnabledState) != 0 && (states[0] & SensitiveState) != 0;
    }

    /// <summary>
    /// Waits for <paramref name="condition" />, polling.
    /// </summary>
    /// <exception cref="TimeoutException">When it isn't met in time; the message names <paramref name="description" />.</exception>
    public static async Task WaitUntilAsync(Func<Task<bool>> condition, string description, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        var stopwatch = Stopwatch.StartNew();
        var limit = timeout ?? DefaultTimeout;
        while (!await condition())
        {
            if (stopwatch.Elapsed > limit)
            {
                throw new TimeoutException($"Waited {limit.TotalSeconds:0} s for {description}.");
            }

            await Task.Delay(PollInterval);
        }
    }

    public void Dispose() => _connection.Dispose();

    private static List<string> ReadActionNames(Message message, object? state)
    {
        var reader = message.GetBodyReader();
        var names = new List<string>();
        var end = reader.ReadArrayStart(DBusType.Struct);
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            names.Add(reader.ReadString());
            _ = reader.ReadString();
            _ = reader.ReadString();
        }

        return names;
    }

    private static List<AtSpiElement> ReadChildren(Message message, object? state)
    {
        var reader = message.GetBodyReader();
        var children = new List<AtSpiElement>();
        var end = reader.ReadArrayStart(DBusType.Struct);
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            children.Add(new AtSpiElement(reader.ReadString(), reader.ReadObjectPathAsString()));
        }

        return children;
    }

    private async Task<AtSpiElement?> FindBelowAsync(AtSpiElement element, string automationId, int depth)
    {
        try
        {
            if (await PropertyAsync(element, "AccessibleId") == automationId)
            {
                return element;
            }

            if (depth >= MaxDepth)
            {
                return null;
            }

            foreach (var child in await ChildrenAsync(element))
            {
                if (await FindBelowAsync(child, automationId, depth + 1) is { } found)
                {
                    return found;
                }
            }
        }
        catch (DBusExceptionBase)
        {
            // The element went away (a closed window or a recycled list item), or its application doesn't answer
            // AccessibleId; the next poll walks the tree again.
        }

        return null;
    }

    private async Task<int?> ProcessIdOfAsync(string busName)
    {
        try
        {
            return (int)await _connection.CallMethodAsync(
                Message("org.freedesktop.DBus", "/org/freedesktop/DBus", "org.freedesktop.DBus", "GetConnectionUnixProcessID", "s", busName),
                (message, _) => message.GetBodyReader().ReadUInt32(),
                null);
        }
        catch (DBusExceptionBase)
        {
            return null;
        }
    }

    private Task<List<AtSpiElement>> ChildrenAsync(AtSpiElement element) =>
        CallAsync(element, AccessibleInterface, "GetChildren", ReadChildren);

    private Task<string> PropertyAsync(AtSpiElement element, string name) =>
        _connection.CallMethodAsync(
            Message(element.BusName, element.Path, PropertiesInterface, "Get", "ss", AccessibleInterface, name),
            (message, _) => message.GetBodyReader().ReadVariantValue().GetString(),
            null);

    private Task<T> CallAsync<T>(AtSpiElement element, string @interface, string member, MessageValueReader<T> read) =>
        _connection.CallMethodAsync(Message(element, @interface, member, signature: null), read, null);

    private MessageBuffer Message(AtSpiElement element, string @interface, string member, string? signature, params object[] arguments) =>
        Message(element.BusName, element.Path, @interface, member, signature, arguments);

    // MessageWriter is a ref struct, so the message is built here, before any await. Arguments are strings or ints.
    private MessageBuffer Message(string destination, string path, string @interface, string member, string? signature, params object[] arguments)
    {
        using var writer = _connection.GetMessageWriter();
        writer.WriteMethodCallHeader(destination, path, @interface, member, signature, MessageFlags.None);
        foreach (var argument in arguments)
        {
            switch (argument)
            {
                case string text:
                    writer.WriteString(text);
                    break;
                case int number:
                    writer.WriteInt32(number);
                    break;
                default:
                    throw new ArgumentException($"Unsupported D-Bus argument type {argument.GetType()}.", nameof(arguments));
            }
        }

        return writer.CreateMessage();
    }
}