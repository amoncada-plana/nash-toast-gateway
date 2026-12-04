using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Plana.Toast.Gateway.Infrastructure.Configuration;

namespace Plana.Toast.Gateway.Infrastructure.Tests.Configuration;

/// <summary>D-35 DPAPI secrets file. DPAPI exists only on Windows; tests are skipped elsewhere.</summary>
[SupportedOSPlatform("windows")]
public sealed class DpapiSecretsFileTests : IDisposable
{
    private const string SecretValue = "very-secret-value";

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"gateway-secrets-{Guid.NewGuid():N}.dpapi");

    public DpapiSecretsFileTests() => Assert.SkipUnless(OperatingSystem.IsWindows(), "DPAPI is Windows-only.");

    [Fact]
    public void Read_RoundTrip_FlattensFlatAndNestedKeys()
    {
        WriteProtected($$"""
            {
              "NConnect:ClientSecret": "{{SecretValue}}",
              "Toast": { "ClientId": "abc", "Retries": 3, "Enabled": true, "Hosts": ["a", "b"], "Empty": null }
            }
            """);

        var data = DpapiSecretsFile.Read(_path);

        Assert.Equal(SecretValue, data["nconnect:clientsecret"]);
        Assert.Equal("abc", data["Toast:ClientId"]);
        Assert.Equal("3", data["Toast:Retries"]);
        Assert.Equal("true", data["Toast:Enabled"]);
        Assert.Equal("b", data["Toast:Hosts:1"]);
        Assert.Null(data["Toast:Empty"]);
    }

    [Fact]
    public void Read_MissingFile_ThrowsFileNotFound()
    {
        var ex = Assert.Throws<FileNotFoundException>(() => DpapiSecretsFile.Read(_path));

        Assert.Equal(_path, ex.FileName);
    }

    [Fact]
    public void Read_TamperedFile_FailsWithoutEchoingContent()
    {
        WriteProtected($$"""{ "Key": "{{SecretValue}}" }""");
        var bytes = File.ReadAllBytes(_path);
        bytes[^1] ^= 0xFF;
        File.WriteAllBytes(_path, bytes);

        var ex = Assert.Throws<InvalidOperationException>(() => DpapiSecretsFile.Read(_path));

        Assert.DoesNotContain(SecretValue, ex.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Read_FileProtectedForAnotherPurpose_Fails()
    {
        // Same machine scope, but without the gateway entropy: must not be readable as gateway secrets.
        File.WriteAllBytes(
            _path,
            ProtectedData.Protect(Encoding.UTF8.GetBytes("""{ "Key": "x" }"""), optionalEntropy: null, DataProtectionScope.LocalMachine));

        Assert.Throws<InvalidOperationException>(() => DpapiSecretsFile.Read(_path));
    }

    [Theory]
    [InlineData(SecretValue)]
    [InlineData("[\"" + SecretValue + "\"]")]
    [InlineData("{ \"Key\": " + SecretValue + " }")]
    public void Read_NotAJsonObject_FailsWithoutEchoingContent(string content)
    {
        WriteProtected(content);

        var ex = Assert.Throws<InvalidOperationException>(() => DpapiSecretsFile.Read(_path));

        Assert.DoesNotContain(SecretValue, ex.ToString(), StringComparison.Ordinal);
        Assert.Null(ex.InnerException);
    }

    public void Dispose()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }

    private void WriteProtected(string json) => File.WriteAllBytes(_path, DpapiSecretsFile.Protect(Encoding.UTF8.GetBytes(json)));
}
