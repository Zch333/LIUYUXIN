// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
// 
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
// 
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训量表答题明细数据实体（XyScaleAnswer）。
/// 保留被试对每个题目做出的具体选项和当时的最终计分。
/// 🧠 业务含义：每道题的作答记录允许后续的数据审计和重新计分。
/// 即使将来量表选项分值调整，也能基于原始记录的 OptionId 追溯当时的实际得分。
/// </summary>
[SugarTable("xy_scale_answer", "心忆轻训量表答案明细表")]
[SugarIndex("idx_xy_scale_answer_resp", nameof(ResponseId), OrderByType.Asc)]
public class XyScaleAnswer : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的量表测评响应主记录 Id（外键到 XyScaleResponse）。
    /// </summary>
    [SugarColumn(ColumnDescription = "响应Id")]
    public long ResponseId { get; set; }

    /// <summary>
    /// 答卷对应的题目 Id（外键到 XyScaleQuestion）。
    /// </summary>
    [SugarColumn(ColumnDescription = "题目Id")]
    public long QuestionId { get; set; }

    /// <summary>
    /// 选择的选项 Id（部分手写或开放题可为空）。
    /// </summary>
    [SugarColumn(ColumnDescription = "选项Id")]
    public long? OptionId { get; set; }

    /// <summary>
    /// 该题最终的得分情况（由后端根据选项配置重新计算得出，拒绝信任前端传入值）。
    /// </summary>
    [SugarColumn(ColumnDescription = "得分")]
    public decimal Score { get; set; }
}