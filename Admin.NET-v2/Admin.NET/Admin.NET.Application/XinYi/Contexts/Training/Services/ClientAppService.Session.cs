using System.ComponentModel;
using Furion.DatabaseAccessor;

namespace Admin.NET.Application;

/// <summary>
/// ClientAppService — 训练会话能力分部（HTTP 薄委托）：
/// TrainingTask / StartSession / UploadSession / FinishSession。
/// </summary>
public partial class ClientAppService
{
    /// <summary>
    /// 根据主键Id获取训练任务的详细参数与自适应难度控制规则配置。
    /// </summary>
    [HttpGet("training/task/{id:long}"), DisplayName("心忆轻训训练任务配置")]
    public Task<XyTrainingTaskOutput> TrainingTask(long id) => _sessionService.TrainingTask(id);

    /// <summary>
    /// 开始一次新的自适应认知干预训练Session。
    /// 系统将会在后台新建对应的Session流水以追踪实验的启动与终止状况。
    /// </summary>
    [HttpPost("training/session/start"), DisplayName("心忆轻训开始训练Session")]
    public Task<XyStartSessionOutput> StartSession(XyStartSessionInput input) => _sessionService.StartSession(input);

    /// <summary>
    /// 上传当前训练Session的过程及结果数据，包括Trial细粒度数据、环境快照与防作弊指标。
    /// </summary>
    [HttpPost("training/session/upload"), DisplayName("心忆轻训上传训练Session")]
    [UnitOfWork]
    public Task UploadSession(XyTrainingSessionUploadInput input) => _sessionService.UploadSession(input);

    /// <summary>
    /// 确认完成当前认知训练Session，触发激励机制积分结算。
    /// </summary>
    [HttpPost("training/session/finish"), DisplayName("心忆轻训完成训练Session")]
    [UnitOfWork]
    public Task FinishSession(XyIdInput input) => _sessionService.FinishSession(input);
}
