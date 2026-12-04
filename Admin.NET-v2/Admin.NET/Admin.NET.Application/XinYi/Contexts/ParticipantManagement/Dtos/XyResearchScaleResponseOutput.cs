namespace Admin.NET.Application;

/// <summary>
/// 科研端量表答卷输出 DTO。
/// 展示被试在某测评时点的量表完成情况、总分和反馈信息。
/// </summary>
public class XyResearchScaleResponseOutput
{
    public long Id { get; set; }
    /// <summary>被试 Id</summary>
    public long ParticipantId { get; set; }
    /// <summary>被试编号（去标识化）</summary>
    public string ParticipantNo { get; set; }
    /// <summary>量表 Id</summary>
    public long ScaleId { get; set; }
    /// <summary>
    /// 测评时点：如 Baseline（基线 T0）、MidIntervention（干预中期 T1）、
    /// PostIntervention（干预结束 T2）、FollowUp（追踪 T3）。
    /// </summary>
    public XyScaleTimePointEnum TimePoint { get; set; }
    /// <summary>量表总分</summary>
    public decimal TotalScore { get; set; }
    /// <summary>自动生成的评估摘要反馈文案</summary>
    /// <remarks>
    /// 🚫 非诊断化红线：反馈文案不能包含"焦虑症""诊断""你必须治疗"等临床判定语。
    /// 详见 XyScaleDomain.GenerateFeedback 纯函数的文案约束。
    /// </remarks>
    public string Feedback { get; set; }
    /// <summary>提交时间</summary>
    public DateTime SubmittedTime { get; set; }
    /// <summary>是否已脱敏</summary>
    public bool IsMasked { get; set; }

    // ---- 科研内部：心理测量学变化标注（BLUE.MD 10B.4 / 3.12.5 P0；不面向学生）----

    /// <summary>同被试同量表 T0 基线分；无基线或本条即为 T0 时为 null</summary>
    public decimal? BaselineScore { get; set; }
    /// <summary>Jacobson &amp; Truax RCI；无法计算时为 null</summary>
    public double? ReliableChangeIndex { get; set; }
    /// <summary>reliable_decrease | stable | reliable_increase</summary>
    public string ReliableChangeCategory { get; set; }
    /// <summary>科研内部标签（无诊断词）</summary>
    public string ReliableChangeLabel { get; set; }
    /// <summary>按量表方向解释：改善 / 稳定 / 升高</summary>
    public string ReliableChangeDirection { get; set; }
    /// <summary>量表级 Cronbach α（项目全量题项矩阵；与分页无关）</summary>
    public double? CronbachAlpha { get; set; }
    /// <summary>RCI 实际使用的信度（α 或默认 0.85）</summary>
    public double? ReliabilityUsed { get; set; }
    /// <summary>量表在项目范围内的全量样本 SD</summary>
    public double? SampleSd { get; set; }
    /// <summary>MCID 阈值（默认 0.5·SD）</summary>
    public double? McidThreshold { get; set; }
    /// <summary>是否达到 MCID（相对 T0；科研标注）</summary>
    public bool? MeetsMcid { get; set; }
}
