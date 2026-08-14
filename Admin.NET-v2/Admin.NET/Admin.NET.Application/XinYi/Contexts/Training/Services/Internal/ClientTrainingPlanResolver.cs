using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 今日训练任务解析（命令式外壳，性能 B 方案）。
/// Account / Session 共用，禁止两套 foreach 查库。
/// 查询形态：plans 1 次 + items 批量 1 次 + task 按 Id 1 次（或 fallback 1 次）。
/// </summary>
public sealed class ClientTrainingPlanResolver : ITransient
{
    private readonly SqlSugarRepository<XyTrainingPlan> _trainingPlanRep;
    private readonly SqlSugarRepository<XyTrainingPlanItem> _trainingPlanItemRep;
    private readonly SqlSugarRepository<XyTrainingTask> _taskRep;

    public ClientTrainingPlanResolver(
        SqlSugarRepository<XyTrainingPlan> trainingPlanRep,
        SqlSugarRepository<XyTrainingPlanItem> trainingPlanItemRep,
        SqlSugarRepository<XyTrainingTask> taskRep)
    {
        _trainingPlanRep = trainingPlanRep;
        _trainingPlanItemRep = trainingPlanItemRep;
        _taskRep = taskRep;
    }

    /// <summary>
    /// 解析今日应执行的启用训练任务；无计划/无条目时回退最新启用任务。
    /// </summary>
    public async Task<XyTrainingTask?> ResolveTodayTaskAsync(XyParticipant participant, DateTime today)
    {
        var day = DateOnly.FromDateTime(today.Date);

        // 计划查询口径：项目内启用且未删除，支持项目级（ParticipantId 为空）与个人级计划，并限定生效日期窗口
        var plans = await _trainingPlanRep.AsQueryable().ClearFilter()
            .Where(u => u.IsEnabled && u.ProjectId == participant.ProjectId && u.IsDelete == false)
            .Where(u => u.ParticipantId == participant.Id || u.ParticipantId == null)
            .Where(u => u.StartDate == null || u.StartDate <= today)
            .Where(u => u.EndDate == null || u.EndDate >= today)
            .OrderByDescending(u => u.ParticipantId)
            .OrderByDescending(u => u.CreateTime)
            .ToListAsync();

        // 无任何适用计划时走兜底：最新启用任务，保证学生端始终有可训练内容
        if (plans.Count == 0)
            return await LoadFallbackTaskAsync();

        // 解析优先级：个人计划（ParticipantId 非空）排前，同层取最新创建
        var planIds = plans.Select(u => u.Id).ToList();
        // 单次批量：该批计划下全部启用任务条目（替代 foreach 内 2N 次 Take(1)）
        var itemRows = await _trainingPlanItemRep.AsQueryable().ClearFilter()
            .InnerJoin<XyTrainingTask>((i, t) => i.TaskId == t.Id)
            .Where((i, t) => planIds.Contains(i.PlanId) && t.IsEnabled && t.IsDelete == false)
            .Select((i, t) => new
            {
                i.PlanId,
                i.DayNo,
                i.SortNo,
                TaskId = t.Id
            })
            .ToListAsync();

        var planSnaps = plans
            .Select(p => new XyPlanSnap(
                p.Id,
                p.ParticipantId,
                p.StartDate.HasValue ? DateOnly.FromDateTime(p.StartDate.Value.Date) : null,
                p.CreateTime))
            .ToList();
        var itemSnaps = itemRows
            .Select(r => new XyPlanItemSnap(r.PlanId, r.DayNo, r.SortNo, r.TaskId))
            .ToList();

        // 今日任务由 Domain 纯函数 PickTaskId 决定：按 DayNo 匹配业务日，无匹配回退兜底任务
        var taskId = XyTrainingDayPlan.PickTaskId(planSnaps, itemSnaps, day);
        if (taskId is null or <= 0)
            return await LoadFallbackTaskAsync();

        // 按 Id 精确取任务并校验启用状态：解析结果被禁用/删除时同样回退，保证返回内容可用
        var taskRows = await _taskRep.AsQueryable().ClearFilter()
            .Where(u => u.Id == taskId.Value && u.IsEnabled && u.IsDelete == false)
            .Take(1)
            .ToListAsync();
        return taskRows.Count > 0 ? taskRows[0] : await LoadFallbackTaskAsync();
    }

    private async Task<XyTrainingTask?> LoadFallbackTaskAsync()
    {
        // 兜底口径：全库最新启用任务，性能 B 方案下兜底仅触发一次查询
        var fallback = await _taskRep.AsQueryable().ClearFilter()
            .Where(u => u.IsEnabled && u.IsDelete == false)
            .OrderByDescending(u => u.CreateTime)
            .Take(1)
            .ToListAsync();
        return fallback.Count > 0 ? fallback[0] : null;
    }
}
