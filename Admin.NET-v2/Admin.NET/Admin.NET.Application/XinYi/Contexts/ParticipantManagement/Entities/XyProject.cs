using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 研究项目实体（XyProject）。
/// 定义干预研究的边界，包括 RCT 随机对照试验的分组设置、研究周期、
/// 测评时点配置以及项目状态（待审核/已通过/已拒绝）。
/// </summary>
/// <remarks>
/// 🧪 业务含义：
/// 每个研究项目代表一个独立的科研干预方案，例如"2026年青少年工作记忆干预研究"。
/// 项目是被试（Participant）的集合容器，RCT 分组在项目范围内进行，
/// 不同的项目可以有独立的随机方案、知情同意模板和测评时点安排。
/// 
/// 📘 唯一索引：
/// ProjectCode（项目编号）具有数据库唯一索引，用于被试自动编号的前缀，
/// 同时也是对外标识项目的关键词。
/// 
/// 🔐 项目状态流转（XyReviewStatusEnum）：
/// Pending → Approved（通过）/ Rejected（拒绝），由 PI 或管理员审批。
/// 项目状态影响被试是否能入组和开始训练。
/// </remarks>
[SugarTable("xy_project", "心忆轻训研究项目表")]
[SugarIndex("idx_xy_project_code", nameof(ProjectCode), OrderByType.Asc, true)]
public class XyProject : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 项目名称，例如"2026年青少年工作记忆干预研究"。
    /// 在管理端和科研端展示，供用户识别。
    /// </summary>
    [SugarColumn(ColumnDescription = "项目名称", Length = 128)]
    [Required, MaxLength(128)]
    public string ProjectName { get; set; }

    /// <summary>
    /// 项目唯一编号，全局唯一约束。
    /// 该编号用作该项目的被试自动编号前缀（如 "RCT2026-0001"），
    /// 且具有唯一索引防止重复。
    /// </summary>
    [SugarColumn(ColumnDescription = "项目编号", Length = 64)]
    [Required, MaxLength(64)]
    public string ProjectCode { get; set; }

    /// <summary>
    /// 首席科学家/主要研究者（PI）的用户 Id。
    /// PI 对研究方案、数据质量、伦理合规负总责，
    /// 在系统中具有项目的最高管理权限。
    /// </summary>
    [SugarColumn(ColumnDescription = "PI用户Id")]
    public long? PiUserId { get; set; }

    /// <summary>
    /// 关联开展的学校 Id（单中心研究适用）。
    /// 多中心联合研究时可为空，通过学校筛选来界定范围。
    /// </summary>
    [SugarColumn(ColumnDescription = "学校Id")]
    public long? SchoolId { get; set; }

    /// <summary>
    /// 研究项目计划正式启动日期（基线测评开始）。
    /// </summary>
    [SugarColumn(ColumnDescription = "开始日期")]
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// 研究项目计划结束或截止数据采集的日期。
    /// 超过结束日期后，被试可能不再允许提交新的训练数据。
    /// </summary>
    [SugarColumn(ColumnDescription = "结束日期")]
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// 目标被试样本量，即计划招募多少被试。
    /// 用于在实际入组过程中监测招募进度和达成率统计。
    /// </summary>
    [SugarColumn(ColumnDescription = "样本目标")]
    public int SampleTarget { get; set; }

    /// <summary>
    /// 项目测评时点配置 JSON。
    /// 例如 T0（基线）、T1（干预中期）、T2（干预结束）、T3（追踪随访）各时点的
    /// 开放时间段与关联量表配置。由科研端配置，支持动态调整。
    /// </summary>
    /// <remarks>
    /// 📘 ColumnDataType = "text"：
    /// 在数据库中该列使用 text 类型（PostgreSQL），支持存储较长的 JSON 字符串。
    /// IsNullable = true 表示该列可为空。
    /// </remarks>
    [SugarColumn(ColumnDescription = "测评时点配置JSON", ColumnDataType = "text", IsNullable = true)]
    public string TimePointConfigJson { get; set; }

    /// <summary>
    /// 项目的合规或审核状态。
    /// 支持 Pending（待审核）、Approved（已通过）、Rejected（已拒绝）等状态流转。
    /// 新创建的项目默认处于待审核状态，需要 PI 或管理员审批后才能启用。
    /// </summary>
    [SugarColumn(ColumnDescription = "项目状态")]
    public XyReviewStatusEnum Status { get; set; } = XyReviewStatusEnum.Pending;
}

