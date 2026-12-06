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
public sealed class AtSpiDesktop : IDisposable
{
    private const string RegistryName = "org.a11y.atspi.Registry";
    private const string RootPath = "/org/a11y/atspi/accessible/root";
    private const string AccessibleInterface = "org.a11y.atspi.Accessible";
    private const string ActionInterface = "org.a11y.atspi.Action";
    private const string TextInterface = "org.a11y.atspi.Text";
    private const string EditableTextInterface = "org.a11y.atspi.EditableText";
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";
    private const string ComponentInterface = "org.a11y.atspi.Component";
    private const string DeviceEventControllerPath = "/org/a11y/atspi/registry/deviceeventcontroller";
    private const string DeviceEventControllerInterface = "org.a11y.atspi.DeviceEventController";
    private const int MaxDepth = 64;

    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
    // Buttons and menu items click; list items (library rows, queue entries) select.
    private static readonly string[] ClickActions = ["click", "press", "activate", "select"];

    // AT-SPI state bits (atspi-constants.h): ATSPI_STATE_ENABLED and ATSPI_STATE_SENSITIVE, both in the first word.
    private const uint EnabledState = 1u << 8;
    private const uint SensitiveState = 1u << 24;
    private const uint ShowingState = 1u << 25;

    // AtspiKeySynthType and AtspiCoordType values.
    private const uint KeyPress = 0;
    private const uint KeyRelease = 1;
    private const uint KeyPressRelease = 2;
    private const uint ScreenCoordinates = 0;

    private readonly DBusConnection _connection;

    public AtSpiDesktop(DBusConnection connection)
    {
        _connection = connection;
    }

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
    public async Task<string> ReadTextAsync(string automationId, TimeSpan? timeout = null) =>
        await ReadTextAsync(await FindAsync(automationId, timeout));

    /// <summary>
    /// The texts of every element with <paramref name="automationId" /> that the searched application shows now (an
    /// item template repeats one AutomationId), in tree order.
    /// </summary>
    public async Task<IReadOnlyList<string>> ReadTextsAsync(string automationId)
    {
        var elements = new List<AtSpiElement>();
        foreach (var application in await ChildrenAsync(new AtSpiElement(RegistryName, RootPath)))
        {
            if (ProcessId is { } processId && await ProcessIdOfAsync(application.BusName) != processId)
            {
                continue;
            }

            await WalkAsync(
                application,
                async element =>
                {
                    if (await PropertyAsync(element, "AccessibleId") == automationId)
                    {
                        elements.Add(element);
                    }

                    return false;
                },
                depth: 0);
        }

        var texts = new List<string>();
        foreach (var element in elements)
        {
            texts.Add(await ReadTextAsync(element));
        }

        return texts;
    }

    private async Task<string> ReadTextAsync(AtSpiElement element)
    {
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

    /// <summary>
    /// The first element, in any application on the bus (ignoring <see cref="ProcessId" />), whose AT-SPI role name and
    /// accessible name match, for windows another process shows on QMM's behalf, such as the desktop portal's file
    /// chooser.
    /// </summary>
    /// <param name="roleName">The role name, for example <c>file chooser</c> or <c>push button</c>.</param>
    /// <param name="name">The accessible name, or <see langword="null" /> for any.</param>
    /// <param name="within">Search below this element instead of every application.</param>
    /// <param name="showingOnly">Only elements in the Showing state.</param>
    public async Task<AtSpiElement?> TryFindByRoleAsync(string roleName, string? name = null, AtSpiElement? within = null, bool showingOnly = false)
    {
        var roots = within is null ? await ChildrenAsync(new AtSpiElement(RegistryName, RootPath)) : [within];
        foreach (var root in roots)
        {
            var found = await WalkAsync(
                root,
                async element => await CallAsync(element, AccessibleInterface, "GetRoleName", (message, _) => message.GetBodyReader().ReadString()) == roleName
                    && (name is null || await PropertyAsync(element, "Name") == name)
                    && (!showingOnly || await IsShowingAsync(element)),
                depth: 0);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>
    /// Runs the first action of an element found before (a push button's click).
    /// </summary>
    public Task PressAsync(AtSpiElement element) =>
        _connection.CallMethodAsync(Message(element, ActionInterface, "DoAction", "i", 0), (message, _) => message.GetBodyReader().ReadBool(), null);

    /// <summary>
    /// Replaces the text of an element found before (AT-SPI EditableText).
    /// </summary>
    public Task SetTextAsync(AtSpiElement element, string text) =>
        _connection.CallMethodAsync(Message(element, EditableTextInterface, "SetTextContents", "s", text), (message, _) => message.GetBodyReader().ReadBool(), null);

    /// <summary>
    /// The application root an element belongs to (AT-SPI <c>GetApplication</c>), to search a whole dialog when the
    /// element found is a widget inside it.
    /// </summary>
    public Task<AtSpiElement> ApplicationOfAsync(AtSpiElement element) =>
        CallAsync(element, AccessibleInterface, "GetApplication", (message, _) =>
        {
            var reader = message.GetBodyReader();
            reader.AlignStruct();
            return new AtSpiElement(reader.ReadString(), reader.ReadObjectPathAsString());
        });

    /// <summary>
    /// The accessible names of the elements below <paramref name="within" /> with this role, for failure messages.
    /// </summary>
    public async Task<IReadOnlyList<string>> NamesByRoleAsync(string roleName, AtSpiElement within)
    {
        var names = new List<string>();
        await WalkAsync(
            within,
            async element =>
            {
                if (await CallAsync(element, AccessibleInterface, "GetRoleName", (message, _) => message.GetBodyReader().ReadString()) == roleName)
                {
                    names.Add(await PropertyAsync(element, "Name"));
                }

                return false;
            },
            depth: 0);
        return names;
    }

    /// <summary>
    /// Moves the pointer to the centre of an element (clicking it when <paramref name="click" /> is set) and gives it the
    /// keyboard focus. Under Xvfb, with no window manager, X sends key presses to the window under the pointer.
    /// </summary>
    public async Task FocusAsync(AtSpiElement element, bool click = false)
    {
        var (x, y) = await ClickPointAsync(element);
        await _connection.CallMethodAsync(Message(RegistryName, DeviceEventControllerPath, DeviceEventControllerInterface, "GenerateMouseEvent", "iis", x, y, "abs"));
        await Task.Delay(TimeSpan.FromMilliseconds(300));
        if (click)
        {
            await _connection.CallMethodAsync(Message(RegistryName, DeviceEventControllerPath, DeviceEventControllerInterface, "GenerateMouseEvent", "iis", x, y, "b1c"));
            await Task.Delay(TimeSpan.FromMilliseconds(300));
        }

        try
        {
            await _connection.CallMethodAsync(Message(element, ComponentInterface, "GrabFocus", signature: null), (message, _) => message.GetBodyReader().ReadBool(), null);
        }
        catch (DBusExceptionBase)
        {
            // A window (rather than a control) may not take the focus itself; the pointer is over it, which is enough.
        }
    }

    /// <summary>
    /// Clicks the element's middle (at most 20 pixels down) with the mouse while holding an X key code, for example
    /// Control (37) for Ctrl+click.
    /// </summary>
    public async Task ClickWithKeyHeldAsync(AtSpiElement element, int keyCode)
    {
        var (x, y) = await ClickPointAsync(element);
        await _connection.CallMethodAsync(Message(RegistryName, DeviceEventControllerPath, DeviceEventControllerInterface, "GenerateMouseEvent", "iis", x, y, "abs"));
        await Task.Delay(TimeSpan.FromMilliseconds(300));
        await GenerateKeyAsync(keyCode, KeyPress);
        try
        {
            await _connection.CallMethodAsync(Message(RegistryName, DeviceEventControllerPath, DeviceEventControllerInterface, "GenerateMouseEvent", "iis", x, y, "b1c"));
            await Task.Delay(TimeSpan.FromMilliseconds(300));
        }
        finally
        {
            await GenerateKeyAsync(keyCode, KeyRelease);
        }
    }

    /// <summary>
    /// Presses and releases X key codes through the accessibility bus (XTest), holding every key but the last while
    /// pressing the last, for example Control (37) and L (46). Key codes are the X server's (evdev) codes.
    /// </summary>
    public async Task PressKeysAsync(params int[] keyCodes)
    {
        ArgumentNullException.ThrowIfNull(keyCodes);
        for (var index = 0; index < keyCodes.Length - 1; index++)
        {
            await GenerateKeyAsync(keyCodes[index], KeyPress);
        }

        await GenerateKeyAsync(keyCodes[^1], KeyPressRelease);
        for (var index = keyCodes.Length - 2; index >= 0; index--)
        {
            await GenerateKeyAsync(keyCodes[index], KeyRelease);
        }
    }

    /// <summary>
    /// The AutomationIds the searched application exposes now, for failure messages.
    /// </summary>
    public async Task<IReadOnlyList<string>> AutomationIdsAsync()
    {
        var ids = new List<string>();
        foreach (var application in await ChildrenAsync(new AtSpiElement(RegistryName, RootPath)))
        {
            if (ProcessId is { } processId && await ProcessIdOfAsync(application.BusName) != processId)
            {
                continue;
            }

            await WalkAsync(
                application,
                async element =>
                {
                    if (await PropertyAsync(element, "AccessibleId") is { Length: > 0 } id && !ids.Contains(id))
                    {
                        ids.Add(id);
                    }

                    return false;
                },
                depth: 0);
        }

        return ids;
    }

    public void Dispose() => _connection.Dispose();

    // The element's middle, at most 20 pixels down (a tall element's first line), in screen coordinates.
    private async Task<(int X, int Y)> ClickPointAsync(AtSpiElement element)
    {
        var (x, y, width, height) = await _connection.CallMethodAsync(
            Message(element, ComponentInterface, "GetExtents", "u", ScreenCoordinates),
            (message, _) =>
            {
                var reader = message.GetBodyReader();
                reader.AlignStruct();
                return (reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
            },
            null);
        return (x + (width / 2), y + Math.Min(height / 2, 20));
    }

    private Task GenerateKeyAsync(int keyCode, uint type) =>
        _connection.CallMethodAsync(Message(RegistryName, DeviceEventControllerPath, DeviceEventControllerInterface, "GenerateKeyboardEvent", "isu", keyCode, string.Empty, type));

    private async Task<bool> IsShowingAsync(AtSpiElement element)
    {
        var states = await CallAsync(element, AccessibleInterface, "GetState", (message, _) => message.GetBodyReader().ReadArrayOfUInt32());
        return states.Length > 0 && (states[0] & ShowingState) != 0;
    }

    // Depth-first; the first element that matches, or null. Elements that vanish while walking are skipped.
    private async Task<AtSpiElement?> WalkAsync(AtSpiElement element, Func<AtSpiElement, Task<bool>> matches, int depth)
    {
        try
        {
            if (await matches(element))
            {
                return element;
            }

            if (depth >= MaxDepth)
            {
                return null;
            }

            foreach (var child in await ChildrenAsync(element))
            {
                if (await WalkAsync(child, matches, depth + 1) is { } found)
                {
                    return found;
                }
            }
        }
        catch (DBusExceptionBase)
        {
            // Gone meanwhile.
        }

        return null;
    }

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

    // MessageWriter is a ref struct, so the message is built here, before any await. Arguments are strings, ints or uints.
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
                case uint number:
                    writer.WriteUInt32(number);
                    break;
                default:
                    throw new ArgumentException($"Unsupported D-Bus argument type {argument.GetType()}.", nameof(arguments));
            }
        }

        return writer.CreateMessage();
    }
}