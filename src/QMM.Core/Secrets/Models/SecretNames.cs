namespace QMM.Core.Secrets.Models;

/// <summary>
/// The names of the secrets QMM stores through <c>ISecretStore</c>. A name is also the file name under
/// <c>&lt;AppData&gt;/secrets</c>, so it uses only lowercase letters and dashes.
/// </summary>
public static class SecretNames
{
    /// <summary>
    /// The optional GitHub token that raises the API rate limit.
    /// </summary>
    public const string GitHubToken = "github-token";
}
