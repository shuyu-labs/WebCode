using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace WebCodeCli.Tests;

public sealed class PublishOutputConfigurationTests
{
    [Fact]
    public void PublishOutput_DoesNotIncludeDevelopmentSettingsFile()
    {
        var repoRoot = ResolveRepoRoot();
        var projectPath = Path.Combine(repoRoot, "WebCodeCli", "WebCodeCli.csproj");

        // 静态校验发布配置：不在单元测试里执行 dotnet publish。
        // 嵌套 publish 既慢又会锁定被测项目输出、遗留构建进程，
        // 且先 WaitForExit 再读重定向流会在管道写满时死锁，曾导致测试宿主崩溃并挂起整段 CI。
        var project = XDocument.Load(projectPath);
        var developmentSettingsItems = project
            .Descendants("Content")
            .Where(element => string.Equals(
                (string?)element.Attribute("Update"),
                "appsettings.Development.json",
                StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.NotEmpty(developmentSettingsItems);
        Assert.All(developmentSettingsItems, item =>
            Assert.Equal("Never", item.Element("CopyToPublishDirectory")?.Value.Trim()));

        var appsettingsPath = Path.Combine(repoRoot, "WebCodeCli", "appsettings.json");
        Assert.True(File.Exists(appsettingsPath));

        using var document = JsonDocument.Parse(File.ReadAllText(appsettingsPath));
        Assert.True(document.RootElement.TryGetProperty("DBConnection", out var dbConnection));
        Assert.Equal("Sqlite", dbConnection.GetProperty("DbType").GetString());
        Assert.Equal("Data Source=WebCodeCli.db", dbConnection.GetProperty("ConnectionStrings").GetString());

        Assert.False(document.RootElement.TryGetProperty("FeishuReplyTts", out _));
    }

    private static string ResolveRepoRoot()
    {
        var currentDirectory = new DirectoryInfo(AppContext.BaseDirectory);
        while (currentDirectory != null)
        {
            if (File.Exists(Path.Combine(currentDirectory.FullName, "Directory.Build.props")) &&
                File.Exists(Path.Combine(currentDirectory.FullName, "WebCodeCli", "WebCodeCli.csproj")))
            {
                return currentDirectory.FullName;
            }

            currentDirectory = currentDirectory.Parent;
        }

        throw new InvalidOperationException("Could not resolve the repository root from the current test base directory.");
    }
}
