using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训量表提交汇总记录实体（XyScaleResponse）。
/// 保存每次答卷后的原始总分、非诊断化安全反馈文案。
/// 🧠 业务含义：每次被试提交一份量表答卷，生成一条响应记录。
/// TotalScore 是后端重新计算后的精确总分，Feedback 是符合伦理要求的非诊断化反馈文案。
/// TimePoint 记录了测评时点（T0 基线 / 每周监测 / T1 中测 / T2 后测 / T3 随访 / 反馈），
/// 用于纵向追踪和分析被试的心理状态变化趋势。
/// 📘 语法：[MaxLength(512)] 限制 Feedback 字段长度为 512 字符，确保文案简洁合规。
/// </summary>
[SugarTable("xy_scale_response", "心忆轻训量表提交汇总表")]
[SugarIndex("idx_xy_scale_resp_part_scale_tp", nameof(ParticipantId), OrderByType.Asc, nameof(ScaleId), OrderByType.Asc, nameof(TimePoint), OrderByType.Asc, nameof(SubmittedTime), OrderByType.Asc)]
public class XyScaleResponse : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 答题被试的档案 Id（外键到 XyParticipant）。
    /// </summary>
    [SugarColumn(ColumnDescription = "被试Id")]
    public long ParticipantId { get; set; }

    /// <summary>
    /// 提交的量表 Id（外键到 XyScale）。
    /// </summary>
    [SugarColumn(ColumnDescription = "量表Id")]
    public long ScaleId { get; set; }

    /// <summary>
    /// 提交量表所处的测评时点（如 T0 基线、T1 中测、每周监测）。
    /// 🧠 业务含义：RCT 实验设计通常包含多个测评时点：
    /// T0 = 基线（干预前），T1 = 干预中测，T2 = 干预后测，T3 = 随访。
    /// 不同时点的对比可以评估干预的效果和持续性。
    /// 📘 语法：enum 类型对应数据库 integer 存储。
    /// </summary>
    [SugarColumn(ColumnDescription = "测评时点")]
    public XyScaleTimePointEnum TimePoint { get; set; }

    /// <summary>
    /// 答题的计算总分（在提交时由服务层 RecalculateScaleAnswers 重新计算得出）。
    /// 🧠 业务含义：拒绝信任前端传入的分值，后端根据选项配置重新累加，
    /// 确保分值计算不受前端数据篡改影响。
    /// </summary>
    [SugarColumn(ColumnDescription = "总分")]
    public decimal TotalScore { get; set; }

    /// <summary>
    /// 针对被试情绪状态的脱敏、鼓励或微干预倾向非诊断化反馈文案。
    /// 🧠 业务含义：必须符合"非诊断化红线"要求——不输出"焦虑症""抑郁症"等临床诊断语，
    /// 而是使用"近期状态如有持续不适，可以联系学校心理中心"等软性关怀语言。
    /// </summary>
    [SugarColumn(ColumnDescription = "非诊断化反馈", Length = 512)]
    [MaxLength(512)]
    public string Feedback { get; set; }

    /// <summary>
    /// 正式完成并上报的时间。
    /// </summary>
    [SugarColumn(ColumnDescription = "提交时间")]
    public DateTime SubmittedTime { get; set; } = DateTime.Now;
}
