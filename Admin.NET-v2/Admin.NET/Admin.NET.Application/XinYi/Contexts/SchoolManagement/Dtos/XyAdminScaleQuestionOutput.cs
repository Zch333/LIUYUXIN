namespace Admin.NET.Application;

/// <summary>
/// 管理端量表题目输出 DTO。
/// 在管理后台展示某个量表下的题目列表，含选项数量统计。
/// </summary>
public class XyAdminScaleQuestionOutput
{
    public long Id { get; set; }
    /// <summary>所属量表 Id</summary>
    public long ScaleId { get; set; }
    /// <summary>题号（排序序号），决定了题目在问卷中的展示顺序</summary>
    public int SortNo { get; set; }
    /// <summary>题干文本，如"在过去两周，你有多频繁被以下问题困扰？"</summary>
    public string QuestionText { get; set; }
    /// <summary>所属维度/分量表，如"焦虑维度""抑郁维度""压力维度"</summary>
    public string Dimension { get; set; }
    /// <summary>是否为反向计分题（反向题需在计分时翻转分值）</summary>
    /// <remarks>
    /// 🧪 心理学量表设计：
    /// 反向计分题用于防止被试惯性作答（response bias），
    /// 例如 DASS-21 中的"我感到生活很有意义"就是反向题，
    /// 原始分值越低反而代表抑郁程度越高，计分时需要转换。
    /// </remarks>
    public bool IsReverseScored { get; set; }
    /// <summary>当前题目下的选项数量</summary>
    public int OptionCount { get; set; }
    /// <summary>创建时间</summary>
    public DateTime CreateTime { get; set; }
}
