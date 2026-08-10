using System.ComponentModel;
using Furion.FriendlyException;
using Mapster;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// SchoolAppService — 刺激材料/对照内容/风险规则/审计查询分部。
/// 负责管理训练刺激材料（如情绪Stroop中的情绪词语）、对照阅读内容、
/// 风险等级判定规则，以及管理员操作审计日志查询。
/// </summary>
public partial class SchoolAppService
{
    /// <summary>
    /// 分页获取刺激材料列表。
    /// 刺激材料是训练任务的核心素材，例如情绪Stroop任务中的正性/负性/中性词语。
    /// </summary>
    [HttpPost("stimulus/page"), DisplayName("心忆轻训刺激材料分页")]
    public async Task<SqlSugarPagedList<XyAdminStimulusOutput>> StimulusPage(XyPageInput input)
    {
        return await _stimulusRep.AsQueryable()
            .WhereIF(input.TaskId.HasValue, u => u.TaskId == input.TaskId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Content.Contains(input.Keyword) || u.MaterialType.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyAdminStimulusOutput
            {
                Id = u.Id,
                TaskId = u.TaskId,
                MaterialType = u.MaterialType,
                Content = u.Content,
                Valence = u.Valence,
                IsEnabled = u.IsEnabled
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 保存或更新刺激材料。
    /// </summary>
    [HttpPost("stimulus"), DisplayName("心忆轻训保存刺激材料")]
    public async Task<long> SaveStimulus(XyStimulusInput input)
    {
        if (input.TaskId <= 0) throw Oops.Oh("训练任务不能为空");
        if (string.IsNullOrWhiteSpace(input.MaterialType) || string.IsNullOrWhiteSpace(input.Content))
            throw Oops.Oh("材料类型和刺激内容不能为空");

        if (input.Id > 0)
        {
            var existing = await _stimulusRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("刺激材料不存在");
            existing.TaskId = input.TaskId;
            existing.MaterialType = input.MaterialType;
            existing.Content = input.Content;
            existing.Valence = input.Valence;
            existing.IsEnabled = input.IsEnabled;
            await _stimulusRep.AsUpdateable(existing)
                .UpdateColumns(u => new { u.TaskId, u.MaterialType, u.Content, u.Valence, u.IsEnabled })
                .ExecuteCommandAsync();
            return input.Id;
        }
        var newEntity = await _stimulusRep.AsInsertable(new XyStimulusMaterial
        {
            TaskId = input.TaskId,
            MaterialType = input.MaterialType,
            Content = input.Content,
            Valence = input.Valence,
            IsEnabled = input.IsEnabled
        }).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 更新刺激材料（委托给 SaveStimulus）。
    /// </summary>
    [HttpPut("stimulus"), DisplayName("心忆轻训更新刺激材料")]
    public Task<long> UpdateStimulus(XyStimulusInput input) => SaveStimulus(input);

    /// <summary>
    /// 删除刺激材料。
    /// 已有 Trial 数据引用时不允许删除（防止历史实验数据无法追溯），只能停用。
    /// </summary>
    [HttpDelete("stimulus/{id:long}"), DisplayName("心忆轻训删除刺激材料")]
    public async Task DeleteStimulus(long id)
    {
        var entity = await _stimulusRep.GetByIdAsync(id) ?? throw Oops.Oh("刺激材料不存在");
        
        // 🔒 保护检查：如果已有实验 Trial 引用了该刺激材料，不允许删除
        if (await _trialRep.IsAnyAsync(u => u.StimulusId == id))
            throw Oops.Oh("刺激材料已有 Trial 数据引用，请停用而不是删除");

        await _stimulusRep.DeleteAsync(entity);
    }

    /// <summary>
    /// 分页获取对照组阅读内容列表。
    /// 对照组阅读内容是 RCT 实验中对照组的替代干预材料，
    /// 通常是中性阅读材料（非情绪性内容），用于控制注意力接触的 placebo 效应。
    /// </summary>
    [HttpPost("content/page"), DisplayName("心忆轻训对照内容分页")]
    public async Task<SqlSugarPagedList<XyControlContentOutput>> ControlContentPage(XyPageInput input)
    {
        return await _controlContentRep.AsQueryable()
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Title.Contains(input.Keyword) || u.Content.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyControlContentOutput
            {
                Id = u.Id,
                ProjectId = u.ProjectId,
                Title = u.Title,
                Content = u.Content,
                IsEnabled = u.IsEnabled,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 保存或更新对照阅读内容。
    /// </summary>
    [HttpPost("content"), DisplayName("心忆轻训保存对照内容")]
    public async Task<long> SaveControlContent(XyControlContentInput input)
    {
        if (input.ProjectId <= 0) throw Oops.Oh("项目不能为空");
        if (string.IsNullOrWhiteSpace(input.Title) || string.IsNullOrWhiteSpace(input.Content))
            throw Oops.Oh("标题和内容不能为空");

        if (input.Id > 0)
        {
            var existing = await _controlContentRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("对照内容不存在");
            existing.ProjectId = input.ProjectId;
            existing.Title = input.Title;
            existing.Content = input.Content;
            existing.IsEnabled = input.IsEnabled;
            await _controlContentRep.AsUpdateable(existing)
                .UpdateColumns(u => new { u.ProjectId, u.Title, u.Content, u.IsEnabled })
                .ExecuteCommandAsync();
            return input.Id;
        }
        var newEntity = await _controlContentRep.AsInsertable(new XyControlContent
        {
            ProjectId = input.ProjectId,
            Title = input.Title,
            Content = input.Content,
            IsEnabled = input.IsEnabled
        }).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 更新对照内容（委托给 SaveControlContent）。
    /// </summary>
    [HttpPut("content"), DisplayName("心忆轻训更新对照内容")]
    public Task<long> UpdateControlContent(XyControlContentInput input) => SaveControlContent(input);

    /// <summary>
    /// 删除对照阅读内容。
    /// </summary>
    [HttpDelete("content/{id:long}"), DisplayName("心忆轻训删除对照内容")]
    public async Task DeleteControlContent(long id)
    {
        var entity = await _controlContentRep.GetByIdAsync(id) ?? throw Oops.Oh("对照内容不存在");
        await _controlContentRep.DeleteAsync(entity);
    }

    /// <summary>
    /// 分页获取风险等级判定规则列表。
    /// 风险规则基于量表评估结果和训练表现动态判定学生危机等级（绿/橙/红）。
    /// </summary>
    [HttpPost("risk-rule/page"), DisplayName("心忆轻训风险规则分页")]
    public async Task<SqlSugarPagedList<XyAdminRiskRuleOutput>> RiskRulePage(XyPageInput input)
    {
        return await _riskRuleRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyAdminRiskRuleOutput
            {
                Id = u.Id,
                Name = u.Name,
                RiskLevel = u.RiskLevel,
                RuleJson = u.RuleJson,
                IsEnabled = u.IsEnabled,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);
    }

    /// <summary>
    /// 保存或更新风险判定规则。
    /// 规则条件以 JSON 格式存储，支持动态调整阈值而无需重新发版部署。
    /// </summary>
    [HttpPost("risk-rule"), DisplayName("心忆轻训保存风险规则")]
    public async Task<long> SaveRiskRule(XyRiskRuleInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name)) throw Oops.Oh("规则名称不能为空");
        
        // 校验 JSON 格式有效性，防止配置错误导致运行时异常
        ValidateJson(input.RuleJson);

        if (input.Id > 0)
        {
            var existing = await _riskRuleRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("风险规则不存在");
            existing.Name = input.Name;
            existing.RiskLevel = input.RiskLevel;
            existing.RuleJson = input.RuleJson;
            existing.IsEnabled = input.IsEnabled;
            await _riskRuleRep.AsUpdateable(existing)
                .UpdateColumns(u => new { u.Name, u.RiskLevel, u.RuleJson, u.IsEnabled })
                .ExecuteCommandAsync();
            return input.Id;
        }
        var newEntity = await _riskRuleRep.AsInsertable(new XyRiskRule
        {
            Name = input.Name,
            RiskLevel = input.RiskLevel,
            RuleJson = input.RuleJson,
            IsEnabled = input.IsEnabled
        }).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 更新风险规则（委托给 SaveRiskRule）。
    /// </summary>
    [HttpPut("risk-rule"), DisplayName("心忆轻训更新风险规则")]
    public Task<long> UpdateRiskRule(XyRiskRuleInput input) => SaveRiskRule(input);

    /// <summary>
    /// 删除风险规则。
    /// 已有预警记录时不允许删除（防止历史预警不可追溯），只能停用。
    /// </summary>
    [HttpDelete("risk-rule/{id:long}"), DisplayName("心忆轻训删除风险规则")]
    public async Task DeleteRiskRule(long id)
    {
        var entity = await _riskRuleRep.GetByIdAsync(id) ?? throw Oops.Oh("风险规则不存在");
        
        // 🔒 保护检查：已有预警引用时不允许删除
        if (await _riskAlertRep.IsAnyAsync(u => u.RuleId == id))
            throw Oops.Oh("风险规则已有预警引用，请停用而不是删除");

        await _riskRuleRep.DeleteAsync(entity);
    }

    /// <summary>
    /// 分页查询管理员操作审计日志。
    /// 支持按项目和关键字过滤，审计日志是合规审查的重要依据。
    /// </summary>
    [HttpPost("audit/page"), DisplayName("心忆轻训审计日志分页")]
    public async Task<SqlSugarPagedList<XyAdminAuditEventOutput>> AuditPage(XyPageInput input)
    {
        var page = await _auditRep.AsQueryable()
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Action.Contains(input.Keyword) || u.Summary.Contains(input.Keyword))
            .OrderByDescending(u => u.EventTime)
            .Select(u => new XyAdminAuditEventOutput
            {
                Id = u.Id,
                UserId = u.UserId,
                ParticipantId = u.ParticipantId,
                ProjectId = u.ProjectId,
                Action = u.Action,
                Summary = u.Summary,
                PayloadSummary = u.PayloadJson,
                EventTime = u.EventTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 对 JSON 载荷字段进行脱敏截断，防止敏感信息在审计日志列表中泄露
        foreach (var item in page.Items)
            item.PayloadSummary = XyDataMasker.JsonSummary(item.PayloadSummary);
        return page;
    }
}
