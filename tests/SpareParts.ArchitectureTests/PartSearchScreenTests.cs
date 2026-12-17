using System.Text.RegularExpressions;
using Xunit;

namespace SpareParts.ArchitectureTests;

/// <summary>Screens must ask the server for matches. Loading every part does not work with tens of thousands of them.</summary>
public sealed class PartSearchScreenTests
{
    [Theory]
    [InlineData("src/SpareParts.Web.React/wwwroot/js/views")]
    [InlineData("src/SpareParts.Web.React/wwwroot/js/components")]
    [InlineData("src/SpareParts.Web.React/wwwroot/js/services")]
    [InlineData("src/SpareParts.Mobile.ReactNative/src/screens")]
    [InlineData("src/SpareParts.Mobile.ReactNative/src/components")]
    [InlineData("src/SpareParts.Mobile.ReactNative/src/services")]
    public void Screens_should_not_load_the_whole_parts_list(string folder)
        => Assert.Empty(FilesWith(folder, "*.js", "[\"'`]/?api/parts(\\?[^\"'`]*)?[\"'`]|getAllPages"));

    /// <summary>PosViewModel is the old sale screen, which nothing opens any more.</summary>
    [Fact]
    public void Desktop_screens_should_not_load_the_whole_parts_list()
        => Assert.Equal(
            ["PosViewModel.cs"],
            FilesWith("src/SpareParts.Desktop.ViewModels", "*.cs", @"\bGetPartsAsync\(")
                .Concat(FilesWith("src/SpareParts.Desktop.Wpf", "*.cs", @"\bGetPartsAsync\(")));

    private static IReadOnlyList<string> FilesWith(string folder, string files, string pattern)
        => Directory.EnumerateFiles(Path.Combine(FindRepositoryRoot(), folder), files, SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Where(path => Regex.IsMatch(File.ReadAllText(path), pattern))
            .Select(path => Path.GetFileName(path))
            .ToList();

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
