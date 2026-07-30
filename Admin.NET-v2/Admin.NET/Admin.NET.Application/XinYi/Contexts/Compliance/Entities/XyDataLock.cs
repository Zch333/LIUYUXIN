using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 科研数据锁库记录。
/// </summary>
[SugarTable("xy_data_lock", "心忆轻训数据锁库表")]
[SugarIndex("idx_xy_data_lock_project_version", nameof(ProjectId), OrderByType.Asc, nameof(LockVersion), OrderByType.Asc, true)]
public class XyDataLock : EntityBaseTenantOrgDel
{
    public long ProjectId { get; set; }

    [SugarColumn(ColumnDescription = "锁库版本", Length = 64)]
    public string LockVersion { get; set; }

    [SugarColumn(ColumnDescription = "SHA256摘要", Length = 128)]
    public string HashSha256 { get; set; }

    [SugarColumn(ColumnDescription = "锁库原因", Length = 512)]
    public string LockReason { get; set; }

    public bool IsLocked { get; set; } = true;
}
