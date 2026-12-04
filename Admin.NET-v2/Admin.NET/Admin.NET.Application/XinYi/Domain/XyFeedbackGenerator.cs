namespace Admin.NET.Application;

// ============================================================================
// 函数式核心层（Functional Core）
// 非诊断化反馈文案生成器。
// 依据 BLUE.MD 第 11.3 节、第 13.3 节和指令.md 第十七节：
// 所有学生端反馈必须非诊断化（Non-diagnostic Feedback），
// 禁止出现"焦虑症"、"诊断"、"治疗"、"治愈"、"症状"、"患者"等医学诊断性词汇。
//
// 心理学／伦理背景：
// 本研究平台定位是"亚临床群体的认知训练工具"，不是心理治疗/诊断系统。
// 根据《中国心理学会临床与咨询心理学工作伦理守则》和项目伦理审查要求，
// 所有面向未成年被试的输出文案必须采用"温和建议"（Gentle Suggestion）措辞，
// 避免暗示"你有病、需要治疗"，而是强调"你可以在自己节奏下做出积极调整"。
//
// ✅ 纯函数：无副作用，输入相同则输出相同，可单元测试。
// ============================================================================

/// <summary>
/// 非诊断化反馈文案生成器。
/// 所有面向学生端的反馈文案均由此类生成，确保措辞安全合规。
/// 采用"温和引导"（Gentle Guidance）策略：用行为描述替代标签，用建议替代评判。
/// 设计模式：集中化文案管理，避免不同 AppService 各自输出不一致的文案。
/// </summary>
public static class XyFeedbackGenerator
{
    /// <summary>
    /// 禁止出现的诊断化关键词列表。
    /// 这些词涉及临床诊断和医学定性，在任何面向学生的文案中都不得出现。
    /// 用于 <see cref="IsCompliant"/> 校验方法。
    /// 注意：SafeDisclaimerPhrases 中的短语（包含"诊断"二字）在免责声明上下文中可豁免。
    /// </summary>
    public static readonly string[] ForbiddenTerms =
    {
        "焦虑症", "抑郁症", "心理疾病", "诊断", "患有", "必须治疗", "治愈",
        "治疗效果", "临床诊断", "AI心理咨询", "情况很严重", "心理障碍",
        "精神疾病", "病理", "症状", "患者", "病人"
    };

    /// <summary>
    /// 允许出现的否定式免责声明短语。
    /// 这些短语本身包含"诊断"二字，但完整的语义是在明确否认诊断结论，
    /// 属于合法合规的免责声明，在 IsCompliant 校验时会被临时替换掉再做检查。
    /// </summary>
    public static readonly string[] SafeDisclaimerPhrases =
    {
        "不构成医学诊断",
        "不构成诊断",
        "不是医学诊断",
        // 知情同意 / 报告副标题等否定式合法声明（含「诊断」二字但语义为否认临床判定）
        "不提供医疗诊断",
        "非医疗诊断",
        "不输出医疗诊断"
    };

    /// <summary>
    /// 训练完成后的反馈文案。
    /// 根据完成率和反应时变化生成三档温和反馈：
    ///   - 完成率 >= 80%：正面肯定"表现稳定"
    ///   - 完成率 50%~80%：中性鼓励"按自己节奏来"
    ///   - 完成率 &lt; 50%：温和保护"先休息再继续"
    /// 如果提供上一次的反应时数据，还额外比较反应稳定性变化。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="completionRate">完成率（0~1，即完成的 Trial 数 / 总 Trial 数）</param>
    /// <param name="avgReactionTimeMs">平均反应时（毫秒）</param>
    /// <param name="previousAvgReactionTimeMs">上次训练平均反应时（毫秒），可为 null 表示无历史对比</param>
    /// <returns>非诊断化反馈文案</returns>
    public static string TrainingFeedback(double completionRate, double avgReactionTimeMs, double? previousAvgReactionTimeMs)
    {
        // 注意：nullable double 类型（double?），使用 .HasValue 检查是否有值
        var baseMsg = completionRate >= 0.8
            ? "本次训练已完成，表现稳定。"
            : completionRate >= 0.5
                ? "本次训练已完成，按自己的节奏来就好。"
                : "本次训练已结束，可以先休息，再继续。";

        // 仅当有上次数据时才进行反应时纵向对比
        if (previousAvgReactionTimeMs.HasValue && previousAvgReactionTimeMs.Value > 0)
        {
            var change = avgReactionTimeMs - previousAvgReactionTimeMs.Value;
            // 反应时缩减超过 50ms 视为"稳定性提升"
            if (change < -50)
                baseMsg += "你的反应稳定性较上次有所提升。";
            // 反应时增加超过 50ms 视为"波动"，但不使用消极措辞
            else if (change > 50)
                baseMsg += "你的反应稳定性较上次有所波动，建议在状态较好时完成训练。";
        }

        return baseMsg;
    }

    /// <summary>
    /// 测评完成后的非诊断化反馈文案。
    /// 使用 C# 8.0 的 switch 表达式（Switch Expression）替代传统的 switch 语句，
    /// 语法更简洁，且是表达式（有返回值）而非语句。
    /// 注意下划线 `_` 是弃元模式（Discard Pattern），相当于 default 分支。
    /// </summary>
    /// <param name="timePoint">测评时点枚举（T0/Weekly/T1/T2/T3/Feedback）</param>
    /// <returns>非诊断化反馈文案</returns>
    public static string ScaleFeedback(XyScaleTimePointEnum timePoint)
    {
        return timePoint switch
        {
            XyScaleTimePointEnum.T0 => "你已完成基线测评，接下来可以开始训练了。",
            XyScaleTimePointEnum.Weekly => "你已完成本周小测，感谢你的坚持。",
            XyScaleTimePointEnum.T1 => "你已完成中测，训练过半了，继续加油。",
            XyScaleTimePointEnum.T2 => "你已完成后测，感谢这段时间的努力。",
            XyScaleTimePointEnum.T3 => "你已完成随访测评，感谢你的持续参与。",
            XyScaleTimePointEnum.Feedback => "感谢你的训练体验反馈，这会帮助我们改进。",
            _ => "你已完成本次测评。"
        };
    }

    /// <summary>
    /// 情绪日志提交后的反馈文案。
    /// 压力等级分三档（低 0-3 / 中 4-6 / 高 7-10），各档采用不同措辞：
    ///   - 高压力：建议休息或呼吸放松，提及可联系学校心理中心（但不强制）
    ///   - 中压力：建议保持规律训练和休息（关注但不夸大）
    ///   - 低压力：正面肯定
    /// ⚠ 非诊断化红线：即使在高压力档，也只能说"建议先休息"，禁止说"你的焦虑症状很严重"。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="stressLevel">压力评分（0~10，由用户在情绪日志中自评）</param>
    /// <returns>非诊断化反馈文案</returns>
    public static string EmotionLogFeedback(double stressLevel)
    {
        if (stressLevel >= 7)
            return "近期压力感较高，建议先休息或做一次呼吸放松，如持续不适可联系学校心理中心。";
        if (stressLevel >= 4)
            return "近期压力感存在波动，建议保持规律训练和休息。";
        return "近期状态不错，继续保持规律训练。";
    }

    /// <summary>
    /// 个人报告中的温和建议文案。
    /// 结合训练完成率和风险等级生成个性化建议。
    /// 风险等级优先于完成率——高风险时无论完成率如何都建议暂缓。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="weeklyCompletionRate">本周训练完成率（0~1）</param>
    /// <param name="riskLevel">当前风险等级（基于 XyRiskLevelEnum）</param>
    /// <returns>温和建议文案</returns>
    public static string ReportSuggestion(double weeklyCompletionRate, XyRiskLevelEnum riskLevel)
    {
        // 高风险优先：橙色及以上风险时建议联系心理中心，暂缓高负荷训练
        if (riskLevel >= XyRiskLevelEnum.Orange)
            return "如近期持续不适，建议联系学校心理中心。可以先休息，暂缓高负荷训练。";

        // 根据完成率分三档建议（高风险已经拦截，这里只处理绿色/黄色等级）
        if (weeklyCompletionRate >= 0.8)
            return "本周训练完成率很好，继续保持。";
        if (weeklyCompletionRate >= 0.5)
            return "本周训练完成率尚可，建议保持规律节奏。";
        return "本周训练较少，建议在状态较好时完成训练。";
    }

    /// <summary>
    /// 今日任务页面的温和提醒文案。
    /// 根据门控步骤（Gating Step）返回对应的引导文案。
    /// 门控步骤由 <see cref="XyConsentGating.ResolveGatingStep"/> 决定。
    /// switch 表达式覆盖所有定义的门控步骤，`_` 弃元模式作为兜底。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="gatingStep">门控步骤标识字符串</param>
    /// <returns>温和提醒文案</returns>
    public static string TodayReminder(string gatingStep)
    {
        return gatingStep switch
        {
            "consent" => "请先完成知情同意，了解项目内容后再开始训练。",
            "guardian" => "需要家长或监护人完成授权后才能开始训练。",
            "risk_rest" => "建议先休息或联系学校心理中心，暂缓高负荷训练。",
            "device_check" => "请先完成设备检测，确保训练环境适合。",
            "baseline" => "请先完成基线测评，之后就可以开始训练了。",
            "training" => "按自己的节奏完成今天的小任务即可。",
            "completed" => "今天的训练已完成，辛苦了！",
            "finished" => "你已完成全部训练计划，感谢你的参与。",
            _ => "按自己的节奏完成今天的小任务即可。"
        };
    }

    /// <summary>
    /// 免责声明文案，附加在个人报告和各类反馈末尾。
    /// 这是伦理审查的必要内容，必须明确声明结果不构成医学诊断。
    /// </summary>
    /// <returns>免责声明字符串</returns>
    public static string Disclaimer()
    {
        return "该结果仅用于训练反馈和研究观察，不构成医学诊断。";
    }

    /// <summary>
    /// 校验文案是否包含禁止的诊断化关键词。
    /// 算法：
    ///   1. 先移除 SafeDisclaimerPhrases 中的免责声明段落（合法例外）
    ///   2. 再在剩余文本中检查 ForbiddenTerms 是否出现
    /// 这样可以避免"不构成诊断"这类合法免责被误判为违规。
    /// ✅ 纯函数：适合在单元测试中批量验证文案合规性。
    /// </summary>
    /// <param name="text">待校验文案</param>
    /// <returns>true 表示文案合规（无禁止词），false 表示包含违规措辞</returns>
    public static bool IsCompliant(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return true;

        // Step 1: 临时移除免责声明段落（不修改原字符串）
        var normalizedText = text;
        foreach (var phrase in SafeDisclaimerPhrases)
            normalizedText = normalizedText.Replace(phrase, string.Empty, StringComparison.Ordinal);
        // StringComparison.Ordinal：序数比较（逐字节），性能最优，不涉及文化规则

        // Step 2: 检查剩余文本是否包含禁止词（Any 是 LINQ 扩展方法）
        return !ForbiddenTerms.Any(term => normalizedText.Contains(term));
    }

    /// <summary>
    /// 元认知重构反馈（S-REF/MCT，BLUE.MD 10B.2 补丁 A）。
    /// 心理学背景：基于 Wells 的自我调节执行功能模型（Self-Regulatory Executive Function Model, S-REF），
    /// 以及元认知治疗（Metacognitive Therapy, MCT）的理念。
    /// 传统的"焦虑症状改善"反馈隐含着"你有病、在治疗"的框架，
    /// 而元认知重构强调：训练的核心是帮助个体"识别并主动切换注意、放下无效担忧"的能力，
    /// 而非"焦虑降低/症状改善"——这本身就是非诊断化框架的延伸。
    ///
    /// 文案措辞聚焦于三个递进层次：
    ///   1. 高抗干扰（>=80%）：肯定"识别并放下干扰"的能力
    ///   2. 中等抗干扰（50%~80%）：强调"练习本身即进步"
    ///   3. 低抗干扰（&lt;50%）：保护性措辞，认可"开始尝试"本身就是有效一步
    /// ⚠ 输出必然通过 IsCompliant 非诊断化校验（不含 ForbiddenTerms）。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="distractorResistRate">对情绪性干扰的抗干扰正确率（0~1），越高表示越能主动放下反刍干扰</param>
    /// <param name="attentionSwitchStable">注意切换稳定性是否较上次更稳定</param>
    /// <returns>元认知重构文案（非诊断化）</returns>
    public static string MetacognitiveRestructuring(double distractorResistRate, bool attentionSwitchStable)
    {
        // 核心文案按抗干扰率分三档
        var core = distractorResistRate >= 0.8
            ? "这次你成功识别并放下了不少无意义的干扰，说明你完全有能力主动把注意力从担忧上收回来。"
            : distractorResistRate >= 0.5
                ? "这次你在有干扰的情况下坚持完成了任务，练习「识别干扰、再把注意力放回任务」本身就是进步。"
                : "有干扰时坚持完成并不容易，能开始练习「注意到担忧、再把注意力放回任务」，就已经是有效的一步。";

        // 尾部文案按稳定性对比分两档
        var tail = attentionSwitchStable
            ? "你识别并切换注意的能力比上次更稳定了。"
            : "按自己的节奏继续练习，注意切换会越来越自然。";
        return core + tail;
    }
}
