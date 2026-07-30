using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 非诊断化反馈文案生成器单元测试。
/// 验证训练反馈、测评反馈、情绪日志反馈、报告建议、今日提醒、免责声明、合规校验。
/// 重点：所有面向学生端的文案不得包含诊断化关键词。
/// </summary>
public class XyFeedbackGeneratorTests
{
    // ===== TrainingFeedback =====

    [Fact]
    public void TrainingFeedback_HighCompletion_ReturnsStableMessage()
    {
        var msg = XyFeedbackGenerator.TrainingFeedback(0.9, 500, null);
        Assert.Contains("已完成", msg);
        Assert.Contains("稳定", msg);
    }

    [Fact]
    public void TrainingFeedback_MediumCompletion_ReturnsPaceMessage()
    {
        var msg = XyFeedbackGenerator.TrainingFeedback(0.6, 500, null);
        Assert.Contains("已完成", msg);
        Assert.Contains("节奏", msg);
    }

    [Fact]
    public void TrainingFeedback_LowCompletion_ReturnsRestMessage()
    {
        var msg = XyFeedbackGenerator.TrainingFeedback(0.3, 500, null);
        Assert.Contains("休息", msg);
    }

    [Fact]
    public void TrainingFeedback_ImprovedReactionTime_ReturnsImprovementMessage()
    {
        var msg = XyFeedbackGenerator.TrainingFeedback(0.9, 400, 500);
        Assert.Contains("提升", msg);
    }

    [Fact]
    public void TrainingFeedback_DeclinedReactionTime_ReturnsFluctuationMessage()
    {
        var msg = XyFeedbackGenerator.TrainingFeedback(0.9, 600, 500);
        Assert.Contains("波动", msg);
    }

    [Fact]
    public void TrainingFeedback_NoPreviousData_DoesNotIncludeComparison()
    {
        var msg = XyFeedbackGenerator.TrainingFeedback(0.9, 500, null);
        Assert.DoesNotContain("上次", msg);
    }

    // ===== ScaleFeedback =====

    [Fact]
    public void ScaleFeedback_T0_ReturnsBaselineMessage()
    {
        var msg = XyFeedbackGenerator.ScaleFeedback(XyScaleTimePointEnum.T0);
        Assert.Contains("基线", msg);
    }

    [Fact]
    public void ScaleFeedback_T1_ReturnsMidtermMessage()
    {
        var msg = XyFeedbackGenerator.ScaleFeedback(XyScaleTimePointEnum.T1);
        Assert.Contains("中测", msg);
    }

    [Fact]
    public void ScaleFeedback_T2_ReturnsPostTestMessage()
    {
        var msg = XyFeedbackGenerator.ScaleFeedback(XyScaleTimePointEnum.T2);
        Assert.Contains("后测", msg);
    }

    [Fact]
    public void ScaleFeedback_T3_ReturnsFollowUpMessage()
    {
        var msg = XyFeedbackGenerator.ScaleFeedback(XyScaleTimePointEnum.T3);
        Assert.Contains("随访", msg);
    }

    [Fact]
    public void ScaleFeedback_Weekly_ReturnsWeeklyMessage()
    {
        var msg = XyFeedbackGenerator.ScaleFeedback(XyScaleTimePointEnum.Weekly);
        Assert.Contains("本周", msg);
    }

    // ===== EmotionLogFeedback =====

    [Fact]
    public void EmotionLogFeedback_HighStress_ReturnsRestAndContactMessage()
    {
        var msg = XyFeedbackGenerator.EmotionLogFeedback(8.0);
        Assert.Contains("休息", msg);
        Assert.Contains("心理中心", msg);
    }

    [Fact]
    public void EmotionLogFeedback_MediumStress_ReturnsFluctuationMessage()
    {
        var msg = XyFeedbackGenerator.EmotionLogFeedback(5.0);
        Assert.Contains("波动", msg);
    }

    [Fact]
    public void EmotionLogFeedback_LowStress_ReturnsPositiveMessage()
    {
        var msg = XyFeedbackGenerator.EmotionLogFeedback(2.0);
        Assert.Contains("不错", msg);
    }

    // ===== ReportSuggestion =====

    [Fact]
    public void ReportSuggestion_OrangeRisk_ReturnsContactMessage()
    {
        var msg = XyFeedbackGenerator.ReportSuggestion(0.9, XyRiskLevelEnum.Orange);
        Assert.Contains("心理中心", msg);
    }

    [Fact]
    public void ReportSuggestion_HighCompletion_ReturnsKeepUpMessage()
    {
        var msg = XyFeedbackGenerator.ReportSuggestion(0.9, XyRiskLevelEnum.Green);
        Assert.Contains("保持", msg);
    }

    [Fact]
    public void ReportSuggestion_LowCompletion_ReturnsSuggestTrainMessage()
    {
        var msg = XyFeedbackGenerator.ReportSuggestion(0.3, XyRiskLevelEnum.Green);
        Assert.Contains("训练", msg);
    }

    // ===== TodayReminder =====

    [Fact]
    public void TodayReminder_ConsentStep_ReturnsConsentMessage()
    {
        var msg = XyFeedbackGenerator.TodayReminder("consent");
        Assert.Contains("知情同意", msg);
    }

    [Fact]
    public void TodayReminder_GuardianStep_ReturnsGuardianMessage()
    {
        var msg = XyFeedbackGenerator.TodayReminder("guardian");
        Assert.Contains("家长", msg);
    }

    [Fact]
    public void TodayReminder_RiskRestStep_ReturnsRestMessage()
    {
        var msg = XyFeedbackGenerator.TodayReminder("risk_rest");
        Assert.Contains("休息", msg);
    }

    [Fact]
    public void TodayReminder_TrainingStep_ReturnsPaceMessage()
    {
        var msg = XyFeedbackGenerator.TodayReminder("training");
        Assert.Contains("节奏", msg);
    }

    [Fact]
    public void TodayReminder_CompletedStep_ReturnsDoneMessage()
    {
        var msg = XyFeedbackGenerator.TodayReminder("completed");
        Assert.Contains("已完成", msg);
    }

    [Fact]
    public void TodayReminder_UnknownStep_ReturnsDefaultMessage()
    {
        var msg = XyFeedbackGenerator.TodayReminder("unknown_step");
        Assert.Contains("节奏", msg);
    }

    // ===== Disclaimer =====

    [Fact]
    public void Disclaimer_ContainsNonDiagnosisStatement()
    {
        var msg = XyFeedbackGenerator.Disclaimer();
        Assert.Contains("不构成医学诊断", msg);
    }

    // ===== IsCompliant =====

    [Fact]
    public void IsCompliant_NormalText_ReturnsTrue()
    {
        Assert.True(XyFeedbackGenerator.IsCompliant("本次训练已完成，表现稳定。"));
    }

    [Fact]
    public void IsCompliant_ContainsAnxietyDiagnosis_ReturnsFalse()
    {
        Assert.False(XyFeedbackGenerator.IsCompliant("你患有焦虑症。"));
    }

    [Fact]
    public void IsCompliant_ContainsDiagnosis_ReturnsFalse()
    {
        Assert.False(XyFeedbackGenerator.IsCompliant("系统诊断你有心理疾病。"));
    }

    [Fact]
    public void IsCompliant_ContainsCure_ReturnsFalse()
    {
        Assert.False(XyFeedbackGenerator.IsCompliant("你的焦虑已被治愈。"));
    }

    [Fact]
    public void IsCompliant_ContainsMustTreat_ReturnsFalse()
    {
        Assert.False(XyFeedbackGenerator.IsCompliant("你必须治疗。"));
    }

    [Fact]
    public void IsCompliant_EmptyText_ReturnsTrue()
    {
        Assert.True(XyFeedbackGenerator.IsCompliant(""));
    }

    [Fact]
    public void IsCompliant_NullText_ReturnsTrue()
    {
        Assert.True(XyFeedbackGenerator.IsCompliant(null));
    }

    [Fact]
    public void IsCompliant_DisclaimerAndSafePhrases_ReturnsTrue()
    {
        Assert.True(XyFeedbackGenerator.IsCompliant(XyFeedbackGenerator.Disclaimer()));
        Assert.True(XyFeedbackGenerator.IsCompliant("报告展示训练趋势和温和建议，结果不构成医学诊断。"));
        Assert.True(XyFeedbackGenerator.IsCompliant("支持性反馈不构成医学诊断。"));
        Assert.True(XyFeedbackGenerator.IsCompliant("本平台不提供医疗诊断，所有反馈均为训练反馈和自我观察，不构成医学诊断。"));
        Assert.True(XyFeedbackGenerator.IsCompliant("模板必须说明项目目的、数据范围、退出和删除权利、非医疗诊断声明。"));
    }

    /// <summary>
    /// 学生端静态文案（与 Web 学生向页面硬编码提示对齐）须通过 IsCompliant。
    /// 驱动真实 Domain 入口，防止 UI 免责声明被误判为违规或混入临床词。
    /// </summary>
    [Fact]
    public void StudentFacingStaticCopy_IsCompliant()
    {
        string[] studentFacing =
        [
            "报告展示训练趋势和温和建议，结果不构成医学诊断。",
            "训练结果仅用于训练反馈和研究观察，不构成医学诊断。",
            "反馈仅用于训练观察，不构成医学诊断。",
            "支持性反馈不构成医学诊断。",
            "结果仅用于训练反馈和研究观察，不构成医学诊断。",
            "记录内容仅用于支持性反馈，不构成医学诊断。",
            "该结果仅用于训练反馈和研究观察，不构成医学诊断。",
            "请先完成设备检测，确保训练环境适合。",
            "保持规律训练和休息。",
        ];

        foreach (var msg in studentFacing)
        {
            Assert.True(XyFeedbackGenerator.IsCompliant(msg), $"学生端文案不合规：{msg}");
        }
    }

    /// <summary>
    /// 回归测试：所有反馈生成器方法输出的文案均不含诊断化关键词。
    /// 这是心理安全红线，任何文案变更后必须通过此测试。
    /// </summary>
    [Fact]
    public void AllGeneratedFeedback_IsCompliant()
    {
        var allFeedback = new List<string>
        {
            XyFeedbackGenerator.TrainingFeedback(0.9, 500, null),
            XyFeedbackGenerator.TrainingFeedback(0.5, 500, 600),
            XyFeedbackGenerator.TrainingFeedback(0.3, 500, 400),
            XyFeedbackGenerator.ScaleFeedback(XyScaleTimePointEnum.T0),
            XyFeedbackGenerator.ScaleFeedback(XyScaleTimePointEnum.Weekly),
            XyFeedbackGenerator.ScaleFeedback(XyScaleTimePointEnum.T1),
            XyFeedbackGenerator.ScaleFeedback(XyScaleTimePointEnum.T2),
            XyFeedbackGenerator.ScaleFeedback(XyScaleTimePointEnum.T3),
            XyFeedbackGenerator.ScaleFeedback(XyScaleTimePointEnum.Feedback),
            XyFeedbackGenerator.EmotionLogFeedback(8.0),
            XyFeedbackGenerator.EmotionLogFeedback(5.0),
            XyFeedbackGenerator.EmotionLogFeedback(2.0),
            XyFeedbackGenerator.ReportSuggestion(0.9, XyRiskLevelEnum.Green),
            XyFeedbackGenerator.ReportSuggestion(0.5, XyRiskLevelEnum.Green),
            XyFeedbackGenerator.ReportSuggestion(0.3, XyRiskLevelEnum.Green),
            XyFeedbackGenerator.ReportSuggestion(0.9, XyRiskLevelEnum.Orange),
            XyFeedbackGenerator.ReportSuggestion(0.9, XyRiskLevelEnum.Red),
            XyFeedbackGenerator.TodayReminder("consent"),
            XyFeedbackGenerator.TodayReminder("guardian"),
            XyFeedbackGenerator.TodayReminder("risk_rest"),
            XyFeedbackGenerator.TodayReminder("device_check"),
            XyFeedbackGenerator.TodayReminder("baseline"),
            XyFeedbackGenerator.TodayReminder("training"),
            XyFeedbackGenerator.TodayReminder("completed"),
            XyFeedbackGenerator.TodayReminder("finished"),
            XyFeedbackGenerator.Disclaimer(),
            XyFeedbackGenerator.MetacognitiveRestructuring(0.9, true),
            XyFeedbackGenerator.MetacognitiveRestructuring(0.5, false),
            XyFeedbackGenerator.MetacognitiveRestructuring(0.2, false),
            XyRiskAssessment.SuggestedAction(XyRiskLevelEnum.Green),
            XyRiskAssessment.SuggestedAction(XyRiskLevelEnum.Yellow),
            XyRiskAssessment.SuggestedAction(XyRiskLevelEnum.Orange),
            XyRiskAssessment.SuggestedAction(XyRiskLevelEnum.Red),
        };

        foreach (var msg in allFeedback)
        {
            Assert.True(XyFeedbackGenerator.IsCompliant(msg),
                $"反馈文案包含诊断化关键词：{msg}");
        }
    }
}
