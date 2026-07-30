namespace Admin.NET.Application;

/// <summary>
/// 情绪日志风险词判定的函数式核心。
/// 心理学原理：每日训练前的情绪日志（当日压力评分 + 自由文本描述）是捕捉青少年心理状态
/// 波动的第一道关口。亚临床焦虑群体中，部分个体可能在文本中流露出自我伤害或绝望的言语，
/// 这些言语需要被及时识别并以恰当方式触发预警机制。
///
/// ⚠ 非诊断化红线：本函数只做机械的关键词匹配（Keyword Matching），不进行任何情感分析语义理解，
/// 不输出任何面向学生的诊断结论。匹配结果仅供内部风险等级计算使用。
/// ✅ 纯函数：仅返回确定性判定结果，不读写数据库，便于审计和单元测试。
/// 副作用（查历史记录、写预警通知、发教师提醒）由 RiskManagement AppService 负责。
/// </summary>
public static class XyEmotionRiskPolicy
{
    /// <summary>
    /// 红色风险词列表。
    /// 这些词涉及自伤/自杀意念（Suicidal Ideation），一旦出现应立即触发最高级别预警。
    /// 词表来源：临床心理学文献中青少年自杀风险评估常用词汇。
    /// ⚠ 出于安全考虑，即使被试只是"开玩笑"或引用，也必须触发预警机制。
    /// </summary>
    private static readonly string[] RedRiskWords =
    {
        "自杀", "自残", "自伤", "轻生", "不想活", "世界再见", "结束生命"
    };

    /// <summary>
    /// 橙色风险词列表。
    /// 这些词反映强烈的负性情绪或绝望感（Hopelessness），
    /// 触及阈值即触发橙色预警，需要教师/心理老师关注。
    /// 心理学研究表明"绝望感"是青少年自杀风险的重要预测因子（Beck Hopelessness Scale）。
    /// </summary>
    private static readonly string[] OrangeRiskWords =
    {
        "绝望", "崩溃", "撑不住", "活不下去", "消失", "想死"
    };

    /// <summary>
    /// 评估情绪日志文本是否命中风险词列表。
    /// 算法：先检查红色词（最严重），再检查橙色词，优先返回最严重的匹配等级。
    /// 使用 text.Contains(word) 做子串匹配（Substring Match），不依赖分词器或 NLP 模型，
    /// 保证低延迟和确定性输出。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="text">情绪日志的文本内容（自由填写字段）</param>
    /// <returns>风险判定结果。未命中任何风险词时返回 <see cref="XyEmotionRiskDecision.None"/></returns>
    public static XyEmotionRiskDecision Evaluate(string text)
    {
        // 空文本直接返回无触发
        if (string.IsNullOrWhiteSpace(text)) return XyEmotionRiskDecision.None;

        // Step 1: 检查红色风险词（最严重，优先返回）
        // LINQ Where + Contains 做子串匹配，Distinct 去重防止同一词命中多次
        // ToList() 立即物化（Materialize），确保后续使用不依赖原始输入
        var redHits = RedRiskWords.Where(text.Contains).Distinct().ToList();
        if (redHits.Count > 0)
            return new XyEmotionRiskDecision(true, XyRiskLevelEnum.Red, redHits);

        // Step 2: 无红色词的条件下检查橙色风险词
        var orangeHits = OrangeRiskWords.Where(text.Contains).Distinct().ToList();
        if (orangeHits.Count > 0)
            return new XyEmotionRiskDecision(true, XyRiskLevelEnum.Orange, orangeHits);

        // Step 3: 无任何风险词命中，返回无触发的默认结果
        return XyEmotionRiskDecision.None;
    }
}

/// <summary>
/// 情绪日志风险词判定结果（不可变值对象）。
/// sealed record：C# 9.0 记录类型。
/// 主构造函数（Primary Constructor）语法：三个参数直接定义属性。
/// 提供静态 None 实例作为默认值，避免调用方重复创建空结果对象。
/// </summary>
/// <param name="IsTriggered">是否触发了风险判定</param>
/// <param name="RiskLevel">命中的风险等级（Green 表示未触发）</param>
/// <param name="MatchedWords">命中的具体风险词列表（用于审计和记录）</param>
public sealed record XyEmotionRiskDecision(bool IsTriggered, XyRiskLevelEnum RiskLevel, IReadOnlyList<string> MatchedWords)
{
    /// <summary>默认未触发结果（单例，复用避免分配）。</summary>
    /// <remarks>
    /// 使用 `Array.Empty&lt;string&gt;()` 而非 `new string[0]` 创建空数组，
    /// 前者是 .NET 的缓存空数组单例，不分配新堆内存。
    /// </remarks>
    public static XyEmotionRiskDecision None { get; } = new(false, XyRiskLevelEnum.Green, Array.Empty<string>());
}
