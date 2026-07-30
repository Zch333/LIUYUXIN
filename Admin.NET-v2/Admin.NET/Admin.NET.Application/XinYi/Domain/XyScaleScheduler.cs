using System.Text.Json;

namespace Admin.NET.Application;

// ============================================================================
// 量表时点调度器（Functional Core）—— 保留项 #10
// 纯函数：无数据库/HTTP/时间副作用；today / trainingWeek 由应用层注入。
// 时点默认阈值对齐 BLUE.MD 测评矩阵：T1=第6周、T2=第12周、T3=结束后4周(第16周)。
// ============================================================================

/// <summary>
/// 量表时点调度配置（不可变值对象）。
/// 可由项目 <c>TimePointConfigJson</c> 覆盖；缺省采用 BLUE.MD 默认周次。
/// </summary>
/// <param name="WeeklyIntervalDays">周测最小间隔天数（默认 7）</param>
/// <param name="T0_5Week">CEQ 期望等效时点触发周（默认第 1 周）</param>
/// <param name="T1Week">中测 T1 触发周（默认第 6 周）</param>
/// <param name="T2Week">后测 T2 触发周（默认第 12 周）</param>
/// <param name="T3Week">随访 T3 触发周（默认第 16 周 = T2 后 +4 周）</param>
public sealed record XyScaleScheduleConfig(
    int WeeklyIntervalDays = 7,
    int T0_5Week = 1,
    int T1Week = 6,
    int T2Week = 12,
    int T3Week = 16)
{
    /// <summary>BLUE.MD 默认时点矩阵。</summary>
    public static XyScaleScheduleConfig Default { get; } = new();

    /// <summary>
    /// 从项目 <c>TimePointConfigJson</c> 解析调度配置；空/非法 JSON 回落默认。
    /// 支持键（大小写均认）：weeklyIntervalDays、t0_5Week / T0_5Week、t1Week、t2Week、t3Week。
    /// ✅ 纯函数，无副作用。
    /// </summary>
    public static XyScaleScheduleConfig ParseFromJson(string timePointConfigJson)
    {
        if (string.IsNullOrWhiteSpace(timePointConfigJson))
            return Default;

        try
        {
            using var doc = JsonDocument.Parse(timePointConfigJson);
            var root = doc.RootElement;
            var weekly = ReadPositiveInt(root, "weeklyIntervalDays")
                ?? ReadPositiveInt(root, "WeeklyIntervalDays")
                ?? Default.WeeklyIntervalDays;
            var t05 = ReadPositiveInt(root, "t0_5Week")
                ?? ReadPositiveInt(root, "T0_5Week")
                ?? Default.T0_5Week;
            var t1 = ReadPositiveInt(root, "t1Week")
                ?? ReadPositiveInt(root, "T1Week")
                ?? Default.T1Week;
            var t2 = ReadPositiveInt(root, "t2Week")
                ?? ReadPositiveInt(root, "T2Week")
                ?? Default.T2Week;
            var t3 = ReadPositiveInt(root, "t3Week")
                ?? ReadPositiveInt(root, "T3Week")
                ?? Default.T3Week;
            return new XyScaleScheduleConfig(weekly, t05, t1, t2, t3);
        }
        catch (JsonException)
        {
            return Default;
        }
    }

    private static int? ReadPositiveInt(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var el)) return null;
        var value = el.ValueKind switch
        {
            JsonValueKind.Number when el.TryGetInt32(out var n) => n,
            JsonValueKind.String when int.TryParse(el.GetString(), out var n) => n,
            _ => (int?)null
        };
        return value is > 0 ? value : null;
    }
}

/// <summary>
/// 量表时点调度器——判定当前应推送的测评时点。
/// </summary>
/// <remarks>
/// 优先级（高→低）：
/// 1. T0 基线（PendingBaseline 或从未完成）
/// 2. 阶段时点：T0_5 → T1 → T2 → Feedback → T3（周数阈值且未完成）
/// 3. Weekly 周测（距上次 ≥ WeeklyIntervalDays；从未做过则在 T0 完成后立即可做）
/// 4. 无待办 → null
///
/// Weekly 为可重复时点，不因「曾经提交过」永久关闭，仅由 lastWeeklyDate 控制。
/// </remarks>
public static class XyScaleScheduler
{
    /// <summary>
    /// 由训练起始日计算当前训练周数（第 1 周 = 起始日所在 0~6 天）。
    /// 起始日未知或晚于 today 时返回 0。
    /// </summary>
    public static int ComputeTrainingWeek(DateOnly today, DateOnly? trainingStartDate)
    {
        if (trainingStartDate is null) return 0;
        var days = today.DayNumber - trainingStartDate.Value.DayNumber;
        if (days < 0) return 0;
        return (days / 7) + 1;
    }

    /// <summary>
    /// 解析当前应显示的最高优先级待办时点；无待办返回 null。
    /// </summary>
    /// <param name="status">被试生命周期状态</param>
    /// <param name="today">业务日（应用层注入，避免 Domain 读时钟）</param>
    /// <param name="completedTimePoints">该量表已完成的时点集合（Weekly 可重复，仍可出现在集合中）</param>
    /// <param name="lastWeeklyDate">该量表最近一次 Weekly 提交日；null 表示从未做过周测</param>
    /// <param name="trainingWeek">当前训练周数（由 <see cref="ComputeTrainingWeek"/> 或配置计算）</param>
    /// <param name="config">时点阈值；null 用默认</param>
    public static XyScaleTimePointEnum? ResolvePendingTimePoint(
        XyParticipantStatusEnum status,
        DateOnly today,
        IReadOnlySet<XyScaleTimePointEnum> completedTimePoints,
        DateOnly? lastWeeklyDate,
        int trainingWeek,
        XyScaleScheduleConfig? config = null)
    {
        var cfg = config ?? XyScaleScheduleConfig.Default;
        var completed = completedTimePoints ?? new HashSet<XyScaleTimePointEnum>();

        // 基线阶段：仅允许 T0
        if (status is XyParticipantStatusEnum.PendingBaseline
            or XyParticipantStatusEnum.PendingLogin
            or XyParticipantStatusEnum.PendingConsent)
        {
            return completed.Contains(XyScaleTimePointEnum.T0) ? null : XyScaleTimePointEnum.T0;
        }

        // 非训练进行态（已完成/退出/冻结等）：不再推送新时点
        if (status is not (XyParticipantStatusEnum.Training or XyParticipantStatusEnum.Paused
            or XyParticipantStatusEnum.Lost))
        {
            // 仍欠 T0 时允许补测（数据完整性）
            return completed.Contains(XyScaleTimePointEnum.T0) ? null : XyScaleTimePointEnum.T0;
        }

        if (!completed.Contains(XyScaleTimePointEnum.T0))
            return XyScaleTimePointEnum.T0;

        // 阶段时点：按 BLUE.MD 周次门槛，先到先得
        if (trainingWeek >= cfg.T0_5Week && !completed.Contains(XyScaleTimePointEnum.T0_5))
            return XyScaleTimePointEnum.T0_5;

        if (trainingWeek >= cfg.T1Week && !completed.Contains(XyScaleTimePointEnum.T1))
            return XyScaleTimePointEnum.T1;

        if (trainingWeek >= cfg.T2Week && !completed.Contains(XyScaleTimePointEnum.T2))
            return XyScaleTimePointEnum.T2;

        // 体验反馈：后测完成后推送一次（不阻塞 T3）
        if (completed.Contains(XyScaleTimePointEnum.T2) && !completed.Contains(XyScaleTimePointEnum.Feedback))
            return XyScaleTimePointEnum.Feedback;

        if (trainingWeek >= cfg.T3Week && !completed.Contains(XyScaleTimePointEnum.T3))
            return XyScaleTimePointEnum.T3;

        // 周测：可重复；从未做过或间隔已满
        if (IsWeeklyDue(today, lastWeeklyDate, cfg.WeeklyIntervalDays))
            return XyScaleTimePointEnum.Weekly;

        return null;
    }

    /// <summary>
    /// 判断周测是否到期。从未做过 → 到期；距上次 ≥ intervalDays → 到期。
    /// </summary>
    public static bool IsWeeklyDue(DateOnly today, DateOnly? lastWeeklyDate, int intervalDays = 7)
    {
        var interval = intervalDays < 1 ? 7 : intervalDays;
        if (lastWeeklyDate is null) return true;
        return (today.DayNumber - lastWeeklyDate.Value.DayNumber) >= interval;
    }
}
