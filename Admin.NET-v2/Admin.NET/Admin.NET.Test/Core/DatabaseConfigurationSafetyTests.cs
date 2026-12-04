// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using System.Text.Json;
using Xunit;

namespace Admin.NET.Test.Core;

public sealed class DatabaseConfigurationSafetyTests
{
    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    [Theory]
    [InlineData("Admin.NET.Application")]
    [InlineData("Admin.NET.Web.Entry")]
    public void ShippedDatabaseConfiguration_IsSafeByDefault(string projectName)
    {
        var solutionDirectory = FindSolutionDirectory();
        var configurationPath = Path.Combine(solutionDirectory, projectName, "Configuration", "Database.json");

        Assert.True(File.Exists(configurationPath), $"数据库配置文件不存在：{configurationPath}");

        using var document = JsonDocument.Parse(File.ReadAllText(configurationPath), JsonOptions);
        var dbConnection = document.RootElement.GetProperty("DbConnection");

        Assert.False(dbConnection.GetProperty("AllowDangerousInitialization").GetBoolean());

        foreach (var connection in dbConnection.GetProperty("ConnectionConfigs").EnumerateArray())
        {
            Assert.True(string.IsNullOrWhiteSpace(connection.GetProperty("ConnectionString").GetString()));

            AssertDisabled(connection.GetProperty("DbSettings"), "EnableInitDb");
            AssertDisabled(connection.GetProperty("DbSettings"), "EnableInitView");
            AssertDisabled(connection.GetProperty("TableSettings"), "EnableInitTable");
            AssertDisabled(connection.GetProperty("TableSettings"), "EnableIncreTable");
            AssertDisabled(connection.GetProperty("SeedSettings"), "EnableInitSeed");
            AssertDisabled(connection.GetProperty("SeedSettings"), "EnableIncreSeed");
        }
    }

    private static string FindSolutionDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Admin.NET.sln")))
                return directory.FullName;
        }

        throw new DirectoryNotFoundException("无法定位包含 Admin.NET.sln 的解决方案目录。");
    }

    private static void AssertDisabled(JsonElement section, string propertyName) =>
        Assert.False(section.GetProperty(propertyName).GetBoolean(), $"{propertyName} 必须默认关闭。");
}
