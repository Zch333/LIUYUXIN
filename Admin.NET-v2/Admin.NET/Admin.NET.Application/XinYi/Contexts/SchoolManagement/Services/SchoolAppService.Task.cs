using System.ComponentModel;
using Furion.DatabaseAccessor;
using Furion.FriendlyException;
using Mapster;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// SchoolAppService — 训练任务与计划配置分部。
/// 负责认知训练任务的定义（如 N-back、Stroop、双任务等范式），
/// 以及训练计划的创建与管理。训练计划将任务按时间线编排，分配给被试。
/// </summary>
/// <remarks>
/// 🧪 认知训练范式说明：
/// - N-back：工作记忆更新范式，要求被试判断当前刺激是否与 N 个前的一致
/// - Stroop：抑制控制范式，通过字义与字体颜色的冲突测量执行功能
/// - 双任务：同时训练工作记忆和注意力
/// 每个任务有独立的参数配置（如 N-back 的 N 值、Stroop 的刺激呈现时间等）。
/// </remarks>
public partial class SchoolAppService
{
    /// <summary>
    /// 分页获取训练任务定义列表。
    /// 展示所有已配置的认知训练任务及其类型和版本。
    /// </summary>
    [HttpPost("task/page"), DisplayName("心忆轻训训练任务分页")]
    public async Task<SqlSugarPagedList<XyAdminTaskOutput>> TaskPage(XyPageInput input)
    {
        return await _taskRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyAdminTaskOutput
            {
                Id = u.Id,
                Name = u.Name,
                TaskType = u.TaskType,
                Version = u.Version,
                IsEnabled = u.IsEnabled,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 保存或修改训练任务定义。
    /// 任务的参数配置（如自适应规则的 JSON 配置）存储在 XyTrainingTask 的 ConfigJson 字段中。
    /// </summary>
    /// <param name="input">训练任务输入，Id=0 时新增，Id>0 时更新</param>
    /// <returns>保存后的任务主键 Id</returns>
    [HttpPost("task"), DisplayName("心忆轻训保存训练任务")]
    public async Task<long> SaveTask(XyTrainingTaskInput input)
    {
        // 名称是任务定义的最小锚点：任务类型、参数、难度规则均由数据库配置表驱动，运行时按 JSON 配置执行
        if (string.IsNullOrWhiteSpace(input.Name)) throw Oops.Oh("任务名称不能为空");

        // Id>0 走更新分支：先做存在性校验，再定向更新管理端可维护字段
        if (input.Id > 0)
        {
            var existing = await _taskRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("训练任务不存在");
            // 参数与难度规则以 JSON 落库（ParamsJson/DifficultyRuleJson），运行时由训练引擎按配置表驱动，难度调整免发版
            existing.Name = input.Name;
            existing.TaskType = input.TaskType;
            existing.Version = input.Version;
            existing.ParamsJson = input.ParamsJson;
            existing.DifficultyRuleJson = input.DifficultyRuleJson;
            existing.IsEnabled = input.IsEnabled;
            await _taskRep.AsUpdateable(existing)
                .UpdateColumns(u => new { u.Name, u.TaskType, u.Version, u.ParamsJson, u.DifficultyRuleJson, u.IsEnabled })
                .ExecuteCommandAsync();
            return input.Id;
        }
        // Id=0 走新增分支：七类任务范式（N-back、情绪 Stroop、视空间、数字倒背、情绪日志、主动对照阅读、ABM 点探测）
        // 共用本定义结构，差异由 TaskType 与 ParamsJson/DifficultyRuleJson 表达；插入后回写数据库主键
        var newEntity = await _taskRep.AsInsertable(new XyTrainingTask
        {
            Name = input.Name,
            TaskType = input.TaskType,
            Version = input.Version,
            ParamsJson = input.ParamsJson,
            DifficultyRuleJson = input.DifficultyRuleJson,
            IsEnabled = input.IsEnabled
        }).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 更新训练任务定义（委托给 SaveTask）。
    /// 保留 PUT 入口以匹配 RESTful API 风格。
    /// </summary>
    [HttpPut("task"), DisplayName("心忆轻训更新训练任务")]
    public Task<long> UpdateTask(XyTrainingTaskInput input) => SaveTask(input);

    /// <summary>
    /// 删除训练任务定义。
    /// 已有训练会话、计划条目或刺激材料引用时只允许停用，不允许物理删除。
    /// 这是为了防止历史数据无法追溯。
    /// </summary>
    [HttpDelete("task/{id:long}"), DisplayName("心忆轻训删除训练任务")]
    public async Task DeleteTask(long id)
    {
        var entity = await _taskRep.GetByIdAsync(id) ?? throw Oops.Oh("训练任务不存在");
        
        // 🔒 三层引用保护检查
        if (await _sessionRep.IsAnyAsync(u => u.TaskId == id))
            throw Oops.Oh("训练任务已有训练数据，请停用而不是删除");
        if (await _trainingPlanItemRep.IsAnyAsync(u => u.TaskId == id))
            throw Oops.Oh("训练任务已被训练计划引用，请先调整计划");
        if (await _stimulusRep.IsAnyAsync(u => u.TaskId == id))
            throw Oops.Oh("训练任务已有刺激材料引用，请先处理材料");

        await _taskRep.DeleteAsync(entity);
    }

    /// <summary>
    /// 分页获取训练计划列表。
    /// 训练计划将多个训练任务按时间线编排，形成完整的干预方案。
    /// 支持按项目和被试过滤查询。
    /// </summary>
    [HttpPost("training-plan/page"), DisplayName("心忆轻训训练计划分页")]
    public async Task<SqlSugarPagedList<XyTrainingPlanOutput>> TrainingPlanPage(XyPageInput input)
    {
        return await _trainingPlanRep.AsQueryable()
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(input.ParticipantId.HasValue, u => u.ParticipantId == input.ParticipantId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyTrainingPlanOutput
            {
                Id = u.Id,
                Name = u.Name,
                ProjectId = u.ProjectId,
                ParticipantId = u.ParticipantId,
                StartDate = u.StartDate,
                EndDate = u.EndDate,
                IsEnabled = u.IsEnabled
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 保存或修改研究项目的训练干预计划。
    /// 每个计划包含多个计划条目（TrainingPlanItem），每个条目指定具体的训练任务和日期。
    /// </summary>
    [HttpPost("training-plan"), DisplayName("心忆轻训保存训练计划")]
    public async Task<long> SaveTrainingPlan(XyTrainingPlanInput input)
    {
        if (input.ProjectId <= 0) throw Oops.Oh("项目不能为空");
        if (string.IsNullOrWhiteSpace(input.Name)) throw Oops.Oh("计划名称不能为空");

        if (input.Id > 0)
        {
            var existing = await _trainingPlanRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("训练计划不存在");
            existing.Name = input.Name;
            existing.ProjectId = input.ProjectId;
            existing.ParticipantId = input.ParticipantId;
            existing.StartDate = input.StartDate;
            existing.EndDate = input.EndDate;
            existing.IsEnabled = input.IsEnabled;
            await _trainingPlanRep.AsUpdateable(existing)
                .UpdateColumns(u => new { u.Name, u.ProjectId, u.ParticipantId, u.StartDate, u.EndDate, u.IsEnabled })
                .ExecuteCommandAsync();
            return input.Id;
        }
        var newEntity = await _trainingPlanRep.AsInsertable(new XyTrainingPlan
        {
            Name = input.Name,
            ProjectId = input.ProjectId,
            ParticipantId = input.ParticipantId,
            StartDate = input.StartDate,
            EndDate = input.EndDate,
            IsEnabled = input.IsEnabled
        }).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 更新训练计划（委托给 SaveTrainingPlan）。
    /// </summary>
    [HttpPut("training-plan"), DisplayName("心忆轻训更新训练计划")]
    public Task<long> UpdateTrainingPlan(XyTrainingPlanInput input) => SaveTrainingPlan(input);

    /// <summary>
    /// 删除训练计划。
    /// 计划条目是计划的组成部分，会随计划一并级联删除。
    /// </summary>
    /// <remarks>
    /// 📘 [UnitOfWork] 特性：
    /// Furion 的工作单元特性，确保 DeleteAsync 操作在同一个数据库事务中执行。
    /// 如果删除 Plan 失败，PlanItem 的删除也会回滚，保证数据一致性。
    /// </remarks>
    [HttpDelete("training-plan/{id:long}"), DisplayName("心忆轻训删除训练计划")]
    [UnitOfWork]
    public async Task DeleteTrainingPlan(long id)
    {
        var entity = await _trainingPlanRep.GetByIdAsync(id) ?? throw Oops.Oh("训练计划不存在");
        
        // 级联删除计划下的所有条目
        await _trainingPlanItemRep.DeleteAsync(u => u.PlanId == id);
        await _trainingPlanRep.DeleteAsync(entity);
    }
}
