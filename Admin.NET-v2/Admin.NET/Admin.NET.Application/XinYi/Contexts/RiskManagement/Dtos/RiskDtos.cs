using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 教师端处理风险预警的输入 DTO。
/// 包含随访方式、面谈摘要、转介触发和复查周期。
/// 🧠 业务含义：教师对学生触发的风险预警进行关怀跟进，
/// 记录访谈摘要，并可选择启动外部转介流程或安排定期复查。
/// </summary>
public class XyRiskHandleInput
{
    /// <summary>风险预警记录 Id。[Required] 确保必填</summary>
    [Required]
    public long AlertId { get; set; }

    /// <summary>跟进方式（如 1-当面访谈，2-电话家访，3-线上干预）</summary>
    public int FollowupMethod { get; set; }

    /// <summary>面谈摘要（敏感字段，需合规管控）。[Required] 确保必填</summary>
    [Required, MaxLength(2000)]
    public string InterviewSummary { get; set; }

    /// <summary>是否触发转介（勾选后将自动创建转介记录）</summary>
    public bool IsReferralTriggered { get; set; }
    /// <summary>转介去向（当 IsReferralTriggered 为 true 时必须填写）</summary>
    public string ReferralTo { get; set; }
    /// <summary>复查周期天数（默认 7 天，最大 90 天）</summary>
    public int RecheckDays { get; set; } = 7;
}
