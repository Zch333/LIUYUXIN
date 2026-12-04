using System.ComponentModel;
using Furion.DatabaseAccessor;
using Furion.FriendlyException;
using Mapster;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// SchoolAppService — 心理量表/题目/选项配置分部。
/// 负责管理心理评估量表（如 GAD-7 广泛性焦虑量表、DASS-21 等）的
/// 定义配置、题目编辑、选项分值设定。
/// </summary>
/// <remarks>
/// 🧪 心理量表说明：
/// 量表由"量表定义→题目→选项"三级结构组成。
/// - 量表定义：元信息，如名称、编码、版本
/// - 题目：题干文本、所属维度（如焦虑、抑郁、压力）、是否反向计分
/// - 选项：选项文本及其对应分值，用于计分计算
/// 
/// 计分规则：选项的分值累加得到原始分（考虑反向题翻转），
/// 再由 Domain/XyScaleDomain.cs 的纯函数计算各维度最终得分。
/// </remarks>
// 量表能力分部：量表-题目-选项三层结构全部由数据库配置表驱动，本类仅承担管理端 CRUD 编排，
// 计分规则由 Domain/XyScaleDomain.cs 纯函数按 ScoringRuleJson 配置驱动，管理端不落地任何硬编码计分。
public partial class SchoolAppService
{
    /// <summary>
    /// 分页获取心理筛查量表列表。
    /// 展示各量表的名称、编码、版本和是否启用状态。
    /// 列表中附带题目数量统计（QuestionCount）。
    /// </summary>
    [HttpPost("scale/page"), DisplayName("心忆轻训量表分页")]
    public async Task<SqlSugarPagedList<XyAdminScaleOutput>> ScalePage(XyPageInput input)
    {
        // 主查询：分页取量表定义，关键字命中名称或编码即入选，最新创建排前
        var page = await _scaleRep.AsQueryable()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword) || u.Code.Contains(input.Keyword))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyAdminScaleOutput
            {
                Id = u.Id,
                Name = u.Name,
                Code = u.Code,
                Version = u.Version,
                IsEnabled = u.IsEnabled,
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 空页短路：本页无数据时不再发题数统计查询
        var scaleIds = page.Items.Select(item => item.Id).ToList();
        var questionCounts = scaleIds.Count == 0
            ? new Dictionary<long, int>()
            : (await _scaleQuestionRep.AsQueryable()
                    .Where(item => scaleIds.Contains(item.ScaleId))
                    .GroupBy(item => item.ScaleId)
                    .Select(item => new { ScaleId = item.ScaleId, Count = SqlFunc.AggregateCount(item.Id) })
                    .ToListAsync())
                .ToDictionary(item => item.ScaleId, item => item.Count);

        // 回填题数统计：一次 GroupBy 覆盖全页量表，避免逐量表 N+1 查询，未命中计 0
        foreach (var item in page.Items)
            item.QuestionCount = questionCounts.GetValueOrDefault(item.Id);
        return page;
    }

    /// <summary>
    /// 保存或修改心理筛查量表定义。
    /// 量表的计算维度配置通过 DimensionConfigJson 字段传递 JSON 格式的定义。
    /// </summary>
    /// <param name="input">量表实体，Id=0 时新增，Id>0 时更新</param>
    /// <returns>保存后的量表主键 Id</returns>
    [HttpPost("scale"), DisplayName("心忆轻训保存量表")]
    public async Task<long> SaveScale(XyScaleInput input)
    {
        // 名称与编码是量表定义的最小完备锚点（编码用于科研项目内唯一定位），两者皆不能为空
        if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Code))
            throw Oops.Oh("量表名称和编码不能为空");

        // Id>0 走更新分支：先做存在性校验再定向更新列，避免盲改丢失历史版本信息
        if (input.Id > 0)
        {
            var existing = await _scaleRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("量表不存在");
            // 管理端可维护字段整体覆盖：计分规则 ScoringRuleJson 为配置表驱动 JSON，计分由 Domain 纯函数按配置计算
            existing.Name = input.Name;
            existing.Code = input.Code;
            existing.Version = input.Version;
            existing.ScoringRuleJson = input.ScoringRuleJson;
            existing.IsEnabled = input.IsEnabled;
            await _scaleRep.AsUpdateable(existing)
                .UpdateColumns(u => new { u.Name, u.Code, u.Version, u.ScoringRuleJson, u.IsEnabled })
                .ExecuteCommandAsync();
            XyMetadataCache.InvalidateScales();
            return input.Id;
        }
        // Id=0 走新增分支：插入后回写数据库主键（Int64 无损），供题目层挂载引用
        var newEntity = await _scaleRep.AsInsertable(new XyScale
        {
            Name = input.Name,
            Code = input.Code,
            Version = input.Version,
            ScoringRuleJson = input.ScoringRuleJson,
            IsEnabled = input.IsEnabled
        }).ExecuteReturnEntityAsync();
        XyMetadataCache.InvalidateScales();
        return newEntity.Id;
    }

    /// <summary>
    /// 更新量表定义（委托给 SaveScale）。
    /// </summary>
    // REST 更新入口：与 POST 共用 SaveScale 的「Id=0 新增 / Id>0 更新」语义，避免两套保存逻辑漂移
    [HttpPut("scale"), DisplayName("心忆轻训更新量表")]
    public Task<long> UpdateScale(XyScaleInput input) => SaveScale(input);

    /// <summary>
    /// 删除量表。
    /// 无答卷记录时级联删除题目和选项；已有答卷时拒绝删除以保障科研数据可追溯。
    /// </summary>
    [HttpDelete("scale/{id:long}"), DisplayName("心忆轻训删除量表")]
    [UnitOfWork]
    public async Task DeleteScale(long id)
    {
        // 存在性校验：不存在的量表直接 Fail Fast，杜绝空实体级联删除
        var entity = await _scaleRep.GetByIdAsync(id) ?? throw Oops.Oh("量表不存在");
        
        // 🔒 保护检查：已有答卷数据时不允许删除
        if (await _scaleResponseRep.IsAnyAsync(u => u.ScaleId == id))
            throw Oops.Oh("量表已有答卷数据，请停用而不是删除");

        // 通过答卷保护检查后，先收集题目 Id 键集合，供后续按条件批量清理选项
        // 获取该量表下所有题目 Id，用于批量删除选项
        var questionIds = await _scaleQuestionRep.AsQueryable().Where(u => u.ScaleId == id).Select(u => u.Id).ToListAsync();
        // 有题目才级联清理；无题目时跳过，直接删量表定义本身
        if (questionIds.Count > 0)
        {
            // 📘 批量删除：
            // DeleteAsync(Expression) 是 SqlSugar 的按条件批量删除，
            // 比逐条删除性能更好。
            await _scaleOptionRep.DeleteAsync(u => questionIds.Contains(u.QuestionId));
            await _scaleQuestionRep.DeleteAsync(u => u.ScaleId == id);
        }
        // 题目与选项已清理完毕，最后删除量表定义本身，事务内保证三层结构整体删除
        await _scaleRep.DeleteAsync(entity);
        XyMetadataCache.InvalidateScales();
    }

    /// <summary>
    /// 获取量表题目列表。
    /// 按题号（SortNo）和 Id 排序，附带每个题目的选项数量。
    /// </summary>
    [HttpGet("scale/{scaleId:long}/question/list"), DisplayName("心忆轻训量表题目列表")]
    public async Task<List<XyAdminScaleQuestionOutput>> ScaleQuestionList(long scaleId)
    {
        // 存在性校验：题目列表只对真实存在的量表开放
        if (!await _scaleRep.IsAnyAsync(u => u.Id == scaleId)) throw Oops.Oh("量表不存在");

        // 题目按题号（SortNo）+Id 双键稳定排序，保证出题顺序可复现、不随插入顺序漂移
        var list = await _scaleQuestionRep.AsQueryable()
            .Where(u => u.ScaleId == scaleId)
            .OrderBy(u => new { u.SortNo, u.Id })
            .Select(u => new XyAdminScaleQuestionOutput
            {
                Id = u.Id,
                ScaleId = u.ScaleId,
                SortNo = u.SortNo,
                QuestionText = u.QuestionText,
                Dimension = u.Dimension,
                IsReverseScored = u.IsReverseScored,
                CreateTime = u.CreateTime
            })
            .ToListAsync();

        // 空列表短路：无题目时跳过选项统计查询
        var questionIds = list.Select(item => item.Id).ToList();
        var optionCounts = questionIds.Count == 0
            ? new Dictionary<long, int>()
            : (await _scaleOptionRep.AsQueryable()
                    .Where(item => questionIds.Contains(item.QuestionId))
                    .GroupBy(item => item.QuestionId)
                    .Select(item => new { QuestionId = item.QuestionId, Count = SqlFunc.AggregateCount(item.Id) })
                    .ToListAsync())
                .ToDictionary(item => item.QuestionId, item => item.Count);

        // 回填选项数量：一次 GroupBy 统计避免逐题 N+1 查询，未命中计 0
        foreach (var item in list)
            item.OptionCount = optionCounts.GetValueOrDefault(item.Id);
        return list;
    }

    /// <summary>
    /// 保存量表题目。
    /// 更新时如果已有答题数据（scale_answer），仅允许修改题目属性（排序、文本、维度、反向计分）
    /// 而不允许修改 Id 等关键字段，保护已有数据的引用完整性。
    /// </summary>
    [HttpPost("scale/question"), DisplayName("心忆轻训保存量表题目")]
    public async Task<long> SaveScaleQuestion(XyScaleQuestionInput input)
    {
        // 前置校验：题目必须挂载在真实存在的量表下，题号与题干是题目定义的最小完备要素
        if (!await _scaleRep.IsAnyAsync(u => u.Id == input.ScaleId)) throw Oops.Oh("量表不存在");
        // 题号决定答题展示顺序，必须为正整数；题干是受试者实际阅读的文本，不能为空
        if (input.SortNo <= 0) throw Oops.Oh("题号必须大于0");
        if (string.IsNullOrWhiteSpace(input.QuestionText)) throw Oops.Oh("题干不能为空");

        // Id>0 走更新分支：可改字段范围取决于是否已有答题明细引用
        if (input.Id > 0)
        {
            var existing = await _scaleQuestionRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("量表题目不存在");
            // 引用完整性保护：已有答题明细的题目禁止更换所属量表，否则历史答卷归属被破坏
            var hasAnswers = await _scaleAnswerRep.IsAnyAsync(u => u.QuestionId == input.Id);
            if (!hasAnswers) existing.ScaleId = input.ScaleId;
            existing.SortNo = input.SortNo;
            existing.QuestionText = input.QuestionText;
            existing.Dimension = input.Dimension;
            existing.IsReverseScored = input.IsReverseScored;
            // 有答卷时仅改展示性/计分属性（排序、文本、维度、反向计分），ScaleId 保持原值不动
            var update = _scaleQuestionRep.AsUpdateable(existing);
            if (hasAnswers)
                await update.UpdateColumns(u => new { u.SortNo, u.QuestionText, u.Dimension, u.IsReverseScored }).ExecuteCommandAsync();
            else
                await update.UpdateColumns(u => new { u.ScaleId, u.SortNo, u.QuestionText, u.Dimension, u.IsReverseScored }).ExecuteCommandAsync();
            XyMetadataCache.InvalidateScales();
            return input.Id;
        }

        // Id=0 走新增分支：新题目挂入指定量表，插入后回写主键供选项层挂载
        var newEntity = await _scaleQuestionRep.AsInsertable(new XyScaleQuestion
        {
            ScaleId = input.ScaleId,
            SortNo = input.SortNo,
            QuestionText = input.QuestionText,
            Dimension = input.Dimension,
            IsReverseScored = input.IsReverseScored
        }).ExecuteReturnEntityAsync();
        XyMetadataCache.InvalidateScales();
        return newEntity.Id;
    }

    /// <summary>
    /// 删除量表题目。
    /// 已有答题明细引用时拒绝删除，防止历史答卷数据无法计分。
    /// </summary>
    [HttpDelete("scale/question/{id:long}"), DisplayName("心忆轻训删除量表题目")]
    [UnitOfWork]
    public async Task DeleteScaleQuestion(long id)
    {
        var entity = await _scaleQuestionRep.GetByIdAsync(id) ?? throw Oops.Oh("量表题目不存在");
        
        // 引用保护：已有答题明细的题目禁止物理删除，否则历史答卷无法计分
        if (await _scaleAnswerRep.IsAnyAsync(u => u.QuestionId == id))
            throw Oops.Oh("题目已有答题数据，请停用量表或创建新版本");

        // 通过保护检查后先清理下层选项，再删除题目本身，保持三层结构自洽
        // 级联删除该题目的所有选项配置
        await _scaleOptionRep.DeleteAsync(u => u.QuestionId == id);
        await _scaleQuestionRep.DeleteAsync(entity);
        XyMetadataCache.InvalidateScales();
    }

    /// <summary>
    /// 获取量表题目选项列表。
    /// 每个选项包含文本和对应分值，按排序号和 Id 排序。
    /// </summary>
    [HttpGet("scale/question/{questionId:long}/option/list"), DisplayName("心忆轻训量表选项列表")]
    public async Task<List<XyAdminScaleOptionOutput>> ScaleOptionList(long questionId)
    {
        // 存在性校验：选项列表只对真实存在的题目开放
        if (!await _scaleQuestionRep.IsAnyAsync(u => u.Id == questionId))
            throw Oops.Oh("量表题目不存在");

        // 选项按排序号+Id 稳定排序，保证作答顺序可复现，分值供后续计分累加
        return await _scaleOptionRep.AsQueryable()
            .Where(u => u.QuestionId == questionId)
            .OrderBy(u => new { u.SortNo, u.Id })
            .Select(u => new XyAdminScaleOptionOutput
            {
                Id = u.Id,
                QuestionId = u.QuestionId,
                OptionText = u.OptionText,
                Score = u.Score,
                SortNo = u.SortNo,
                CreateTime = u.CreateTime
            })
            .ToListAsync();
    }

    /// <summary>
    /// 保存量表题目选项。
    /// 每个选项包含文本和分值，分值用于计算量表总分及各维度得分。
    /// </summary>
    [HttpPost("scale/option"), DisplayName("心忆轻训保存量表选项")]
    public async Task<long> SaveScaleOption(XyScaleOptionInput input)
    {
        // 前置校验：选项必须挂载在真实存在的题目下，排序与文本是选项定义的最小完备要素
        if (!await _scaleQuestionRep.IsAnyAsync(u => u.Id == input.QuestionId))
            throw Oops.Oh("量表题目不存在");
        // 选项排序决定作答顺序，必须为正整数；文本是受试者实际看到的选项内容，不能为空
        if (input.SortNo <= 0) throw Oops.Oh("选项排序必须大于0");
        if (string.IsNullOrWhiteSpace(input.OptionText)) throw Oops.Oh("选项文本不能为空");

        // Id>0 走更新分支：可改字段范围取决于是否已有答题明细引用
        if (input.Id > 0)
        {
            var existing = await _scaleOptionRep.GetByIdAsync(input.Id) ?? throw Oops.Oh("量表选项不存在");
            // 引用完整性保护：已有答题明细的选项禁止更换所属题目，否则历史答卷选项归属被破坏
            var hasAnswers = await _scaleAnswerRep.IsAnyAsync(u => u.OptionId == input.Id);
            if (!hasAnswers) existing.QuestionId = input.QuestionId;
            existing.OptionText = input.OptionText;
            existing.Score = input.Score;
            existing.SortNo = input.SortNo;
            // 有答卷时仅改文本/分值/排序，QuestionId 保持原值，防止历史计分失真
            var update = _scaleOptionRep.AsUpdateable(existing);
            if (hasAnswers)
                await update.UpdateColumns(u => new { u.OptionText, u.Score, u.SortNo }).ExecuteCommandAsync();
            else
                await update.UpdateColumns(u => new { u.QuestionId, u.OptionText, u.Score, u.SortNo }).ExecuteCommandAsync();
            XyMetadataCache.InvalidateScales();
            return input.Id;
        }

        // Id=0 走新增分支：选项分值进入计分累加（反向题翻转由 Domain 纯函数完成），插入后回写主键
        var newEntity = await _scaleOptionRep.AsInsertable(new XyScaleOption
        {
            QuestionId = input.QuestionId,
            OptionText = input.OptionText,
            Score = input.Score,
            SortNo = input.SortNo
        }).ExecuteReturnEntityAsync();
        XyMetadataCache.InvalidateScales();
        return newEntity.Id;
    }

    /// <summary>
    /// 删除量表选项。
    /// 已有答题明细引用时拒绝删除，防止历史答卷数据计分偏差。
    /// </summary>
    [HttpDelete("scale/option/{id:long}"), DisplayName("心忆轻训删除量表选项")]
    public async Task DeleteScaleOption(long id)
    {
        var entity = await _scaleOptionRep.GetByIdAsync(id) ?? throw Oops.Oh("量表选项不存在");
        
        // 引用保护：已有答题明细引用的选项禁止删除，防止历史答卷计分偏差
        if (await _scaleAnswerRep.IsAnyAsync(u => u.OptionId == id))
            throw Oops.Oh("选项已有答题数据，请停用量表或创建新版本");

        // 通过保护检查后物理删除该选项
        await _scaleOptionRep.DeleteAsync(entity);
        XyMetadataCache.InvalidateScales();
    }
}
