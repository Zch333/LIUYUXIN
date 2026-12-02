// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Core;

/// <summary>
/// 数据库配置选项
/// </summary>
public sealed class DbConnectionOptions : IConfigurableOptions<DbConnectionOptions>
{
    /// <summary>
    /// 是否显式允许执行建库、建表、增量结构或种子初始化。
    /// 默认关闭，避免应用误连共享环境后改变持久化状态。
    /// </summary>
    public bool AllowDangerousInitialization { get; set; }

    /// <summary>
    /// 启用控制台打印SQL
    /// </summary>
    public bool EnableConsoleSql { get; set; }

    /// <summary>
    /// 超级管理员是否忽略逻辑删除过滤器
    /// </summary>
    public bool SuperAdminIgnoreIDeletedFilter { get; set; }

    /// <summary>
    /// 数据库集合
    /// </summary>
    public List<DbConnectionConfig> ConnectionConfigs { get; set; }

    public void PostConfigure(DbConnectionOptions options, IConfiguration configuration)
    {
        // Furion 按扫描目录加载 Configuration/*.json 时可能晚于环境变量；显式允许环境变量覆盖脱敏模板。
        if (bool.TryParse(Environment.GetEnvironmentVariable("DbConnection__AllowDangerousInitialization"), out var allowInit))
            options.AllowDangerousInitialization = allowInit;
        if (bool.TryParse(Environment.GetEnvironmentVariable("DbConnection__EnableConsoleSql"), out var consoleSql))
            options.EnableConsoleSql = consoleSql;

        if (options.ConnectionConfigs == null) return;
        for (var i = 0; i < options.ConnectionConfigs.Count; i++)
        {
            var dbConfig = options.ConnectionConfigs[i];
            var envConn = Environment.GetEnvironmentVariable($"DbConnection__ConnectionConfigs__{i}__ConnectionString");
            if (!string.IsNullOrWhiteSpace(envConn))
                dbConfig.ConnectionString = envConn;
            var envType = Environment.GetEnvironmentVariable($"DbConnection__ConnectionConfigs__{i}__DbType");
            if (!string.IsNullOrWhiteSpace(envType) && Enum.TryParse<SqlSugar.DbType>(envType, true, out var parsedType))
                dbConfig.DbType = parsedType;
            if (dbConfig.DbSettings != null)
            {
                if (bool.TryParse(Environment.GetEnvironmentVariable($"DbConnection__ConnectionConfigs__{i}__DbSettings__EnableInitDb"), out var initDb))
                    dbConfig.DbSettings.EnableInitDb = initDb;
                if (bool.TryParse(Environment.GetEnvironmentVariable($"DbConnection__ConnectionConfigs__{i}__DbSettings__EnableInitView"), out var initView))
                    dbConfig.DbSettings.EnableInitView = initView;
            }
            if (dbConfig.TableSettings != null &&
                bool.TryParse(Environment.GetEnvironmentVariable($"DbConnection__ConnectionConfigs__{i}__TableSettings__EnableInitTable"), out var initTable))
                dbConfig.TableSettings.EnableInitTable = initTable;
            if (dbConfig.SeedSettings != null &&
                bool.TryParse(Environment.GetEnvironmentVariable($"DbConnection__ConnectionConfigs__{i}__SeedSettings__EnableInitSeed"), out var initSeed))
                dbConfig.SeedSettings.EnableInitSeed = initSeed;

            if (dbConfig.ConfigId == null || string.IsNullOrWhiteSpace(dbConfig.ConfigId.ToString()))
                dbConfig.ConfigId = SqlSugarConst.MainConfigId;
        }
    }
}

/// <summary>
/// 数据库启动安全策略。
/// </summary>
public static class DatabaseInitializationPolicy
{
    /// <summary>
    /// 在建立任何数据库连接前验证连接串和初始化授权。
    /// </summary>
    public static void EnsureSafe(DbConnectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.ConnectionConfigs is not { Count: > 0 })
            throw new InvalidOperationException("未配置数据库连接，应用已拒绝启动。");

        if (options.ConnectionConfigs.Any(config => string.IsNullOrWhiteSpace(config.ConnectionString)))
        {
            throw new InvalidOperationException(
                "数据库连接串未配置。请通过安全配置源或环境变量 DbConnection__ConnectionConfigs__0__ConnectionString 注入，禁止把凭据写入仓库。");
        }

        if (options.AllowDangerousInitialization)
            return;

        var dangerousConfigs = options.ConnectionConfigs
            .Where(RequiresInitializationPermission)
            .Select(config => string.IsNullOrWhiteSpace(config.DbNickName)
                ? config.ConfigId?.ToString() ?? "Main"
                : config.DbNickName)
            .ToArray();

        if (dangerousConfigs.Length > 0)
        {
            throw new InvalidOperationException(
                $"数据库初始化未获显式授权，应用已拒绝启动。连接配置：{string.Join(", ", dangerousConfigs)}。" +
                "仅在隔离环境完成备份与变更审批后，才可临时设置 DbConnection:AllowDangerousInitialization=true。");
        }
    }

    private static bool RequiresInitializationPermission(DbConnectionConfig config) =>
        config.DbSettings is
        {
            EnableInitDb: true
        } or
        {
            EnableInitView: true
        } ||
        config.TableSettings is
        {
            EnableInitTable: true
        } or
        {
            EnableIncreTable: true
        } ||
        config.SeedSettings is
        {
            EnableInitSeed: true
        } or
        {
            EnableIncreSeed: true
        };
}

/// <summary>
/// 数据库连接配置
/// </summary>
public sealed class DbConnectionConfig : ConnectionConfig
{
    /// <summary>
    /// 数据库名称
    /// </summary>
    public string DbNickName { get; set; }

    /// <summary>
    /// 数据库配置
    /// </summary>
    public DbSettings DbSettings { get; set; }

    /// <summary>
    /// 表配置
    /// </summary>
    public TableSettings TableSettings { get; set; }

    /// <summary>
    /// 种子配置
    /// </summary>
    public SeedSettings SeedSettings { get; set; }

    /// <summary>
    /// 隔离方式
    /// </summary>
    public TenantTypeEnum TenantType { get; set; } = TenantTypeEnum.Id;

    /// <summary>
    /// 数据库存储目录（仅SqlServer支持指定目录创建）
    /// </summary>
    public string DatabaseDirectory { get; set; }
}

/// <summary>
/// 数据库配置
/// </summary>
public sealed class DbSettings
{
    /// <summary>
    /// 启用库表初始化
    /// </summary>
    public bool EnableInitDb { get; set; }

    /// <summary>
    /// 启用视图初始化
    /// </summary>
    public bool EnableInitView { get; set; }

    /// <summary>
    /// 启用库表差异日志
    /// </summary>
    public bool EnableDiffLog { get; set; }

    /// <summary>
    /// 启用驼峰转下划线
    /// </summary>
    public bool EnableUnderLine { get; set; }

    /// <summary>
    /// 启用数据库连接串加密策略
    /// </summary>
    public bool EnableConnStringEncrypt { get; set; }
}

/// <summary>
/// 表配置
/// </summary>
public sealed class TableSettings
{
    /// <summary>
    /// 启用表初始化
    /// </summary>
    public bool EnableInitTable { get; set; }

    /// <summary>
    /// 启用表增量更新
    /// </summary>
    public bool EnableIncreTable { get; set; }
}

/// <summary>
/// 种子配置
/// </summary>
public sealed class SeedSettings
{
    /// <summary>
    /// 启用种子初始化
    /// </summary>
    public bool EnableInitSeed { get; set; }

    /// <summary>
    /// 启用种子增量更新
    /// </summary>
    public bool EnableIncreSeed { get; set; }
}
