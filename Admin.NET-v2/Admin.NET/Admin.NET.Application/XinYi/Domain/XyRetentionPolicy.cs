namespace Admin.NET.Application;

/// <summary>
/// 流失预警与挽回策略（Functional Core）。
/// 对应申报书 2.3.2 &amp; 3.2.3：
/// - 连续 3~6 天未训练：自动推送温和站内提醒（"你的星球正在黯淡，快来点亮"）；
/// - 连续 ≥7 天未训练：推送轻量节奏鼓励并通知心理教师/心理委员温和跟进。
/// ✅ 纯函数：无 I/O，无副作用，文案严格遵守非诊断化红线。
/// </summary>
public static class XyRetentionPolicy
{
    public const int AutoReminderDays = 3;
    public const int TeacherFollowUpDays = 7;
    public const string AutoReminderTitle = "星光充能提醒";
    public const string TeacherFollowUpTitle = "7天未训练跟进提醒";

    public enum DropoutAction
    {
        None = 0,
        AutoStudentReminder = 1,
        TeacherFollowUp = 2
    }

    public sealed record DropoutDecision(
        DropoutAction Action,
        int InactiveDays,
        string StudentTitle,
        string StudentMessage,
        string? TeacherAlertMessage);

    public static DropoutDecision EvaluateDropout(int inactiveDays)
    {
        if (inactiveDays >= TeacherFollowUpDays)
        {
            return new DropoutDecision(
                DropoutAction.TeacherFollowUp,
                inactiveDays,
                AutoReminderTitle,
                $"你已经 {inactiveDays} 天没有来点亮星球啦。如果最近学业节奏较紧，可以先做 3 分钟轻量练习，按自己的步伐慢慢来。",
                $"班级中有学生已连续 {inactiveDays} 天未完成训练，建议心理教师或心理委员温和了解练习障碍并提供轻量节奏支持。");
        }

        if (inactiveDays >= AutoReminderDays)
        {
            return new DropoutDecision(
                DropoutAction.AutoStudentReminder,
                inactiveDays,
                AutoReminderTitle,
                $"你的星球正在黯淡，快来点亮吧！今天只需 5 分钟轻松练习，就能重新积攒星尘（已连续 {inactiveDays} 天未训练）。",
                null);
        }

        return new DropoutDecision(DropoutAction.None, Math.Max(0, inactiveDays), string.Empty, string.Empty, null);
    }
}
