// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
// 
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
// 
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心理教师或咨询师对风险警报进行的日常面谈、跟进辅导记录实体（XyFollowupRecord）。
/// 🧠 业务含义：当风险预警触发后，教师需要对学生进行关怀跟进（面谈、电话等），
/// 本实体记录每次跟进的内容、方式和计划复查时间，形成完整的风险干预闭环。
/// </summary>
[SugarTable("xy_followup_record", "心忆轻训跟进记录表")]
[SugarIndex("idx_xy_followup_part", nameof(ParticipantId), OrderByType.Asc)]
public class XyFollowupRecord : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的心理预警警报 Id（外键到 XyRiskAlert）。
    /// </summary>
    public long AlertId { get; set; }

    /// <summary>
    /// 被处理被试的档案 Id（外键到 XyParticipant）。
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 沟通或跟进方式，例如 1-当面访谈，2-电话家访，3-线上干预。
    /// </summary>
    [SugarColumn(ColumnDescription = "跟进方式")]
    public int FollowupMethod { get; set; }

    /// <summary>
    /// 详细的面谈心理评估摘要（敏感字段，数据库传输和存储需高级合规管控）。
    /// 🧠 业务含义：访谈摘要包含学生的心理状态描述，属于敏感个人信息，
    /// 存储和传输需遵循数据最小化和加密原则。
    /// </summary>
    [SugarColumn(ColumnDescription = "面谈摘要，敏感字段", ColumnDataType = "text", IsNullable = true)]
    public string InterviewSummary { get; set; }

    /// <summary>
    /// 计划的下次复核或观察回访日期。
    /// 🧠 业务含义：教师可根据情况设置复查周期（默认 7 天），
    /// 系统在复查日期临近或逾期时提醒教师跟进。
    /// </summary>
    [SugarColumn(ColumnDescription = "计划复查时间", IsNullable = true)]
    public DateTime? RecheckTime { get; set; }
}