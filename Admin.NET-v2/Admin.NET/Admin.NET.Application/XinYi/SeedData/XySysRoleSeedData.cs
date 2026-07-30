namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训系统角色种子数据（Seed Data）。
// 种子数据在 EF Core / SqlSugar 的数据库迁移/初始化时自动插入到 SysRole 表。
// 
// 🧠 业务含义：本平台定义了 12 个角色，覆盖学生、教师、科研、管理、合规、运营
// 六大业务域。角色编码（Code）是系统中权限判断的唯一标识符。
// 每个角色都有对应的数据范围（DataScope）：
//   - Self：仅本人数据（学生）
//   - Define：授权范围（教师/科研人员/管理员等）
//   - All：全局数据（系统管理员）
//
// 角色 Id 使用 13201010001xx 格式，预留 13201010001 作为心忆轻训模块的角色前缀，
// 避免与 Admin.NET 框架自带的角色 Id 冲突。
// ============================================================================

/// <summary>
/// 心忆轻训角色种子数据提供器。
/// 实现 ISqlSugarEntitySeedData&lt;SysRole&gt; 接口，在数据库初始化时自动填充角色表。
/// 📘 语法：ISqlSugarEntitySeedData 是 SqlSugar 框架的种子数据接口，
/// HasData() 方法返回初始数据集合，框架自动判断是插入（新增）还是跳过（已存在）。
/// </summary>
public class XySysRoleSeedData : ISqlSugarEntitySeedData<SysRole>
{
    /// <summary>种子数据统一创建时间（所有角色在同一时刻创建），用于审计一致性</summary>
    private static readonly DateTime SeedTime = DateTime.Parse("2026-06-24 00:00:00");

    public IEnumerable<SysRole> HasData()
    {
        return new[]
        {
            // DataScope 必须为 All：框架 Self 按 CreateUserId 过滤，学生读不到管理员/种子开户的被试与配置表。
            // 学生数据隔离改由 ClientGateService（UserId/ParticipantId）与 [XyAuthorize(Student)] 显式保证。
            new SysRole { Id = 1320101000101, Name = "心忆学生", Code = "xinyi_student",
                DataScope = DataScopeEnum.All, CreateTime = SeedTime,
                Remark = "学生端；隔离靠业务键 UserId/ParticipantId，非 CreateUserId Self", TenantId = SqlSugarConst.DefaultTenantId },

            new SysRole { Id = 1320101000102, Name = "心忆教师", Code = "xinyi_teacher",
                DataScope = DataScopeEnum.Define, CreateTime = SeedTime,
                Remark = "授权学校和班级数据", TenantId = SqlSugarConst.DefaultTenantId },

            new SysRole { Id = 1320101000103, Name = "心忆班主任", Code = "xinyi_class_advisor",
                DataScope = DataScopeEnum.Define, CreateTime = SeedTime,
                Remark = "授权班级参与度与关注名单", TenantId = SqlSugarConst.DefaultTenantId },

            new SysRole { Id = 1320101000104, Name = "心忆心理委员", Code = "xinyi_psychological_commissioner",
                DataScope = DataScopeEnum.Define, CreateTime = SeedTime,
                Remark = "轻运营提醒角色", TenantId = SqlSugarConst.DefaultTenantId },

            new SysRole { Id = 1320101000105, Name = "心忆项目负责人", Code = "xinyi_project_owner",
                DataScope = DataScopeEnum.Define, CreateTime = SeedTime,
                Remark = "授权项目管理", TenantId = SqlSugarConst.DefaultTenantId },

            new SysRole { Id = 1320101000106, Name = "心忆 PI", Code = "xinyi_pi",
                DataScope = DataScopeEnum.Define, CreateTime = SeedTime,
                Remark = "科研审批与项目查看", TenantId = SqlSugarConst.DefaultTenantId },

            new SysRole { Id = 1320101000107, Name = "心忆数据分析员", Code = "xinyi_data_analyst",
                DataScope = DataScopeEnum.Define, CreateTime = SeedTime,
                Remark = "默认脱敏数据分析", TenantId = SqlSugarConst.DefaultTenantId },

            new SysRole { Id = 1320101000108, Name = "心忆学校管理员", Code = "xinyi_school_admin",
                DataScope = DataScopeEnum.Define, CreateTime = SeedTime,
                Remark = "学校、班级、账号配置", TenantId = SqlSugarConst.DefaultTenantId },

            new SysRole { Id = 1320101000109, Name = "心忆系统管理员", Code = "xinyi_system_admin",
                DataScope = DataScopeEnum.All, CreateTime = SeedTime,
                Remark = "心忆轻训全局配置", TenantId = SqlSugarConst.DefaultTenantId },

            new SysRole { Id = 1320101000110, Name = "心忆演示访客", Code = "xinyi_demo_viewer",
                DataScope = DataScopeEnum.Self, CreateTime = SeedTime,
                Remark = "仅脱敏演示数据", TenantId = SqlSugarConst.DefaultTenantId },

            new SysRole { Id = 1320101000111, Name = "心忆合规专员", Code = "xinyi_compliance_officer",
                DataScope = DataScopeEnum.Define, CreateTime = SeedTime,
                Remark = "合规审批与审计", TenantId = SqlSugarConst.DefaultTenantId },

            new SysRole { Id = 1320101000112, Name = "心忆运营经理", Code = "xinyi_operation_manager",
                DataScope = DataScopeEnum.Define, CreateTime = SeedTime,
                Remark = "运营看板与增长留存分析", TenantId = SqlSugarConst.DefaultTenantId },
        };
    }
}
