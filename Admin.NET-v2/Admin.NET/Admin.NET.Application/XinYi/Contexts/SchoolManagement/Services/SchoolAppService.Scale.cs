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

        // 动态统计各量表当前包含的题目数（避免在 SQL 中聚合影响分页排序）
        foreach (var item in page.Items)
            item.QuestionCount = await _scaleQuestionRep.AsQueryable().Where(q => q.ScaleId == item.Id).CountAsync();
        return page;
    }

    /// <summary>
    /// 保存或修改心理筛查量表定义。
    /// 量表的计算维度配置通过 DimensionConfigJson 字段传递 JSON 格式的定义。
    /// </summary>
    /// <param name="input">量表实体，Id=0 时新增，Id>0 时更新</param>
    /// <returns>保存后的量表主键 Id</returns>
    [HttpPost("scale"), DisplayName("心忆轻训保存量表")]
    public async Task<long> SaveScale(XyScale input)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Code))
            throw Oops.Oh("量表名称和编码不能为空");

        if (input.Id > 0)
        {
            // 更新量表属性（名称、编码、维度配置等）
            await _scaleRep.AsUpdateable(input).IgnoreColumns(true).ExecuteCommandAsync();
            return input.Id;
        }
        // 插入新量表
        var newEntity = await _scaleRep.AsInsertable(input).ExecuteReturnEntityAsync();
        return newEntity.Id;
    }

    /// <summary>
    /// 更新量表定义（委托给 SaveScale）。
    /// </summary>
    [HttpPut("scale"), DisplayName("心忆轻训更新量表")]
    public Task<long> UpdateScale(XyScale input) => SaveScale(input);

    /// <summary>
    /// 删除量表。
    /// 无答卷记录时级联删除题目和选项；已有答卷时拒绝删除以保障科研数据可追溯。
    /// </summary>
    [HttpDelete("scale/{id:long}"), DisplayName("心忆轻训删除量表")]
    [UnitOfWork]
    public async Task DeleteScale(long id)
    {
        var entity = await _scaleRep.GetByIdAsync(id) ?? throw Oops.Oh("量表不存在");
        
        // 🔒 保护检查：已有答卷数据时不允许删除
        if (await _scaleResponseRep.IsAnyAsync(u => u.ScaleId == id))
            throw Oops.Oh("量表已有答卷数据，请停用而不是删除");

        // 获取该量表下所有题目 Id，用于批量删除选项
        var questionIds = await _scaleQuestionRep.AsQueryable().Where(u => u.ScaleId == id).Select(u => u.Id).ToListAsync();
        if (questionIds.Count > 0)
        {
            // 📘 批量删除：
            // DeleteAsync(Expression) 是 SqlSugar 的按条件批量删除，
            // 比逐条删除性能更好。
            await _scaleOptionRep.DeleteAsync(u => questionIds.Contains(u.QuestionId));
            await _scaleQuestionRep.DeleteAsync(u => u.ScaleId == id);
        }
        await _scaleRep.DeleteAsync(entity);
    }

    /// <summary>
    /// 获取量表题目列表。
    /// 按题号（SortNo）和 Id 排序，附带每个题目的选项数量。
    /// </summary>
    [HttpGet("scale/{scaleId:long}/question/list"), DisplayName("心忆轻训量表题目列表")]
    public async Task<List<XyAdminScaleQuestionOutput>> ScaleQuestionList(long scaleId)
    {
        if (!await _scaleRep.IsAnyAsync(u => u.Id == scaleId)) throw Oops.Oh("量表不存在");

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

        // 动态统计每个题目下的选项数量
        foreach (var item in list)
            item.OptionCount = await _scaleOptionRep.AsQueryable().Where(u => u.QuestionId == item.Id).CountAsync();
        return list;
    }

    /// <summary>
    /// 保存量表题目。
    /// 更新时如果已有答题数据（scale_answer），仅允许修改题目属性（排序、文本、维度、反向计分）
    /// 而不允许修改 Id 等关键字段，保护已有数据的引用完整性。
    /// </summary>
    [HttpPost("scale/question"), DisplayName("心忆轻训保存量表题目")]
    public async Task<long> SaveScaleQuestion(XyScaleQuestion input)
    {
        if (!await _scaleRep.IsAnyAsync(u => u.Id == input.ScaleId)) throw Oops.Oh("量表不存在");
        if (input.SortNo <= 0) throw Oops.Oh("题号必须大于0");
        if (string.IsNullOrWhiteSpace(input.QuestionText)) throw Oops.Oh("题干不能为空");

        if (input.Id > 0)
        {
            // 如果已有答题数据，限制只更新题目属性（不改 Id 等关键字段）
            if (await _scaleAnswerRep.IsAnyAsync(u => u.QuestionId == input.Id))
            {
                await _scaleQuestionRep.AsUpdateable(input)
                    .UpdateColumns(u => new { u.SortNo, u.QuestionText, u.Dimension, u.IsReverseScored })
                    .ExecuteCommandAsync();
            }
            else
            {
                // 无答题数据时可以全字段更新
                await _scaleQuestionRep.AsUpdateable(input).IgnoreColumns(true).ExecuteCommandAsync();
            }
            return input.Id;
        }

        // 新增题目
        var newEntity = await _scaleQuestionRep.AsInsertable(input).ExecuteReturnEntityAsync();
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
        
        if (await _scaleAnswerRep.IsAnyAsync(u => u.QuestionId == id))
            throw Oops.Oh("题目已有答题数据，请停用量表或创建新版本");

        // 级联删除该题目的所有选项配置
        await _scaleOptionRep.DeleteAsync(u => u.QuestionId == id);
        await _scaleQuestionRep.DeleteAsync(entity);
    }

    /// <summary>
    /// 获取量表题目选项列表。
    /// 每个选项包含文本和对应分值，按排序号和 Id 排序。
    /// </summary>
    [HttpGet("scale/question/{questionId:long}/option/list"), DisplayName("心忆轻训量表选项列表")]
    public async Task<List<XyAdminScaleOptionOutput>> ScaleOptionList(long questionId)
    {
        if (!await _scaleQuestionRep.IsAnyAsync(u => u.Id == questionId))
            throw Oops.Oh("量表题目不存在");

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
    public async Task<long> SaveScaleOption(XyScaleOption input)
    {
        if (!await _scaleQuestionRep.IsAnyAsync(u => u.Id == input.QuestionId))
            throw Oops.Oh("量表题目不存在");
        if (input.SortNo <= 0) throw Oops.Oh("选项排序必须大于0");
        if (string.IsNullOrWhiteSpace(input.OptionText)) throw Oops.Oh("选项文本不能为空");

        if (input.Id > 0)
        {
            // 如有答题数据引用，限制只更新文本、分值和排序
            if (await _scaleAnswerRep.IsAnyAsync(u => u.OptionId == input.Id))
            {
                await _scaleOptionRep.AsUpdateable(input)
                    .UpdateColumns(u => new { u.OptionText, u.Score, u.SortNo })
                    .ExecuteCommandAsync();
            }
            else
            {
                await _scaleOptionRep.AsUpdateable(input).IgnoreColumns(true).ExecuteCommandAsync();
            }
            return input.Id;
        }

        var newEntity = await _scaleOptionRep.AsInsertable(input).ExecuteReturnEntityAsync();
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
        
        if (await _scaleAnswerRep.IsAnyAsync(u => u.OptionId == id))
            throw Oops.Oh("选项已有答题数据，请停用量表或创建新版本");

        await _scaleOptionRep.DeleteAsync(entity);
    }
}
