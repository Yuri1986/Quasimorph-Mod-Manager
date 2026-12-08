using QMM.Core.Authors.Services;

namespace QMM.Tests.Unit.Authors.WhenParsingSteamProfile;

/// <summary>
/// The persona name comes from the profile summary's <c>steamID</c> element; anything else is no name.
/// </summary>
public class ForProfileXml
{
    private readonly SteamProfileParser _parser = new();

    [Test]
    public async Task AProfile_GivesItsSteamIdElement()
    {
        const string xml = """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <profile>
              <steamID64>76561197960287930</steamID64>
              <steamID><![CDATA[ Rabscuttle ]]></steamID>
              <onlineState>offline</onlineState>
            </profile>
            """;

        await Assert.That(_parser.PersonaName(xml)).IsEqualTo("Rabscuttle");
    }

    [Test]
    [Arguments("<response><error><![CDATA[The specified profile could not be found.]]></error></response>")]
    [Arguments("<profile><steamID64>76561197960287930</steamID64><steamID>  </steamID></profile>")]
    [Arguments("<profile><steamID64>76561197960287930</steamID64></profile>")]
    [Arguments("<!DOCTYPE html><html><body>Too many requests</body></html>")]
    [Arguments("not xml at all")]
    [Arguments("")]
    public async Task AnythingElse_GivesNoName(string xml)
    {
        await Assert.That(_parser.PersonaName(xml)).IsNull();
    }

    [Test]
    public async Task ADocumentTypeDefinition_IsRefused()
    {
        const string xml = """
            <?xml version="1.0"?>
            <!DOCTYPE profile [ <!ENTITY name "Injected"> ]>
            <profile><steamID>&name;</steamID></profile>
            """;

        await Assert.That(_parser.PersonaName(xml)).IsNull();
    }
}