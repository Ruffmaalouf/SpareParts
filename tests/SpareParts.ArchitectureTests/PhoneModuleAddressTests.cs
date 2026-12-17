using System.Text.RegularExpressions;
using Xunit;

namespace SpareParts.ArchitectureTests;

/// <summary>
/// The phone's general screen opens a module's address as it is. A module that reads several addresses
/// ("/api/a + /api/b") needs its own screen, or it only shows "not found".
/// </summary>
public sealed class PhoneModuleAddressTests
{
    private const string Phone = "src/SpareParts.Mobile.ReactNative/src";

    [Fact]
    public void Modules_with_several_addresses_should_have_their_own_screen()
    {
        var registry = Read($"{Phone}/screens/screen-registry.js");
        var moduleScreen = Read($"{Phone}/screens/module-screen.js");

        var withoutScreen = Regex.Matches(
                Read($"{Phone}/core/app-config.js"),
                "\\{ key: \"(?<key>[^\"]+)\"[^\\n]*endpoint: \"[^\"]* \\+ [^\"]*\"(?<rest>[^\\n]*)")
            .Where(match => !match.Groups["rest"].Value.Contains("commandOnly: true"))
            .Select(match => match.Groups["key"].Value)
            .Where(key => registry.Contains($"createModuleScreen(moduleByKey(\"{key}\"))"))
            .Where(key => !moduleScreen.Contains($"module.key === \"{key}\""))
            .ToList();

        Assert.Empty(withoutScreen);
    }

    private static string Read(string path) => File.ReadAllText(Path.Combine(FindRepositoryRoot(), path));

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CLAUDE.md")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
