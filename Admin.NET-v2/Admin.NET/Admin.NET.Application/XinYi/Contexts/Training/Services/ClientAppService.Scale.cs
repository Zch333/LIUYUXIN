using System.ComponentModel;
using Furion.DatabaseAccessor;

namespace Admin.NET.Application;

/// <summary>
/// ClientAppService — 量表测评能力分部（HTTP 薄委托）：
/// ScaleTodo / ScaleDetail / SubmitScale。
/// </summary>
public partial class ClientAppService
{
    /// <summary>
    /// 获取当前被试待完成的心理健康与认知功能测评量表列表。
    /// 系统将过滤已完成的测评以避免重复提报。
    /// </summary>
    [HttpGet("scale/todo"), DisplayName("心忆轻训待完成测评")]
    public Task<List<XyClientScaleTodoOutput>> ScaleTodo() => _scaleService.ScaleTodo();

    /// <summary>
    /// 获取指定量表的题目和选项详情，供学生端逐题作答。
    /// </summary>
    [HttpGet("scale/detail/{id:long}"), DisplayName("心忆轻训量表详情")]
    public Task<XyClientScaleDetailOutput> ScaleDetail(long id) => _scaleService.ScaleDetail(id);

    /// <summary>
    /// 被试提交心理测量量表答卷，自动计算量表总得分，并驱动被试流转阶段（如T0基线完成升级至正式训练）。
    /// </summary>
    [HttpPost("scale/submit"), DisplayName("心忆轻训提交测评")]
    [UnitOfWork]
    public Task<long> SubmitScale(XyScaleSubmitInput input) => _scaleService.SubmitScale(input);
}
