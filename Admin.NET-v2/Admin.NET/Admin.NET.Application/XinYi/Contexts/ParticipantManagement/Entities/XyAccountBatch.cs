using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 账号导入批次实体（XyAccountBatch）。
/// 追踪每次批量导入学生账号时的整体操作和结果数据。
/// </summary>
/// <remarks>
/// 📦 批量导入场景：
/// 学校管理员或心理老师通过 Excel 表格一次性导入学生账号。
/// 一个批次包含多条学生记录，系统记录本次导入的总数、成功数和失败数。
/// 失败记录通过 XyAccountImportFailureOutput 返回给用户查看具体原因。
/// 
/// 📘 继承 EntityBaseTenantOrgDel：
/// 提供 Id、租户 Id、组织机构 Id、逻辑删除和时间戳等公共字段。
/// </remarks>
[SugarTable("xy_account_batch", "心忆轻训账号批次表")]
[SugarIndex("idx_xy_account_batch_proj", nameof(ProjectId), OrderByType.Asc, nameof(SchoolId), OrderByType.Asc)]
public class XyAccountBatch : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 批次号，系统自动生成，以 "XYB" 开头后跟时间戳和随机数。
    /// 用于在界面追溯和审计中唯一标识一次导入操作。
    /// </summary>
    [SugarColumn(ColumnDescription = "批次号", Length = 64)]
    [Required, MaxLength(64)]
    public string BatchNo { get; set; }

    /// <summary>
    /// 导入目标项目 Id。
    /// 新导入的学生账号会自动关联到该项目下。
    /// </summary>
    [SugarColumn(ColumnDescription = "项目Id")]
    public long ProjectId { get; set; }

    /// <summary>
    /// 导入目标学校 Id。
    /// 所有新导入的学生账号都属于该学校。
    /// </summary>
    [SugarColumn(ColumnDescription = "学校Id")]
    public long SchoolId { get; set; }

    /// <summary>
    /// 该批次请求导入的账号总数（包括可能会失败的记录）。
    /// </summary>
    [SugarColumn(ColumnDescription = "导入总数")]
    public int TotalCount { get; set; }

    /// <summary>
    /// 成功创建并开通的用户数量。
    /// </summary>
    [SugarColumn(ColumnDescription = "成功数")]
    public int SuccessCount { get; set; }

    /// <summary>
    /// 校验失败或冲突未导入的用户数量（如账号已存在、信息不完整等）。
    /// </summary>
    [SugarColumn(ColumnDescription = "失败数")]
    public int FailedCount { get; set; }
}
