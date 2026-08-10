// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Admin.NET.Core;
using SqlSugar;
using Xunit;

namespace Admin.NET.Test.Core;

public sealed class DatabaseInitializationPolicyTests
{
    [Fact]
    public void EnsureSafe_MissingConnectionString_RejectsStartup()
    {
        var options = CreateOptions(connectionString: "");

        var exception = Assert.Throws<InvalidOperationException>(() => DatabaseInitializationPolicy.EnsureSafe(options));

        Assert.Contains("连接串未配置", exception.Message);
    }

    [Fact]
    public void EnsureSafe_InitializationWithoutExplicitPermission_RejectsStartup()
    {
        var options = CreateOptions(enableInitTable: true);

        var exception = Assert.Throws<InvalidOperationException>(() => DatabaseInitializationPolicy.EnsureSafe(options));

        Assert.Contains("初始化未获显式授权", exception.Message);
        Assert.DoesNotContain(options.ConnectionConfigs[0].ConnectionString, exception.Message);
    }

    [Fact]
    public void EnsureSafe_InitializationWithExplicitPermission_AllowsStartup()
    {
        var options = CreateOptions(enableInitTable: true);
        options.AllowDangerousInitialization = true;

        DatabaseInitializationPolicy.EnsureSafe(options);
    }

    [Fact]
    public void EnsureSafe_InitializationDisabled_AllowsStartup()
    {
        var options = CreateOptions();

        DatabaseInitializationPolicy.EnsureSafe(options);
    }

    private static DbConnectionOptions CreateOptions(string connectionString = "Host=localhost;Database=test", bool enableInitTable = false) =>
        new()
        {
            ConnectionConfigs =
            [
                new DbConnectionConfig
                {
                    ConfigId = "Main",
                    DbNickName = "测试库",
                    DbType = DbType.PostgreSQL,
                    ConnectionString = connectionString,
                    DbSettings = new DbSettings(),
                    TableSettings = new TableSettings { EnableInitTable = enableInitTable },
                    SeedSettings = new SeedSettings()
                }
            ]
        };
}
