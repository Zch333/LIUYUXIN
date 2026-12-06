using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;

namespace Admin.NET.Application;

/// <summary>
/// ClientAppService — 账户与今日待办能力分部（HTTP 薄委托）：
/// Me / Today / TodayPlan / GrowthSummary / MyReport / ClientRanking / DataRequest / Notification。
/// </summary>
public partial class ClientAppService
{
    /// <summary>
    /// 获取当前登录学生的基本账户和被试档案详情。
    /// </summary>
    [HttpGet("me"), DisplayName("心忆轻训当前学生信息")]
    public Task<XyClientMeOutput> Me() => _accountService.Me();

    /// <summary>
    /// 获取今日任务待办状态（知情签署、设备测试、今日训练进度、危机分级提醒）。
    /// </summary>
    [HttpGet("today"), DisplayName("心忆轻训今日任务")]
    public Task<XyTodayOutput> Today() => _accountService.Today();

    /// <summary>
    /// 获取今日训练计划（直接委托至今日任务状态查询接口）。
    /// </summary>
    [HttpGet("training/today-plan"), DisplayName("心忆轻训今日训练计划")]
    public Task<XyTodayOutput> TodayPlan() => _accountService.TodayPlan();

    /// <summary>
    /// 获取当前被试的个人成长摘要与训练累积统计数据（积分、完成Session、周完成率等）。
    /// </summary>
    [HttpGet("growth/summary"), DisplayName("心忆轻训成长摘要")]
    public Task<object> GrowthSummary() => _accountService.GrowthSummary();

    /// <summary>
    /// 获取最新的个人训练或心理报告信息。
    /// </summary>
    [HttpGet("report/my"), DisplayName("心忆轻训个人报告")]
    public Task<object> MyReport() => _accountService.MyReport();

    /// <summary>
    /// 获取学生端可见的匿名排行榜。仅限定在当前被试的班级/项目范围内，不复用运营端权限。
    /// </summary>
    [HttpGet("ranking"), DisplayName("心忆轻训学生匿名排行榜")]
    public Task<List<object>> ClientRanking() => _accountService.ClientRanking();

    /// <summary>
    /// 提交个人数据导出或销毁的合规申请（遵循数据主权与合规控制）。
    /// </summary>
    [HttpPost("data-request"), DisplayName("心忆轻训提交个人数据申请")]
    public Task<long> SubmitDataRequest(XyDataRequestInput input) => _accountService.SubmitDataRequest(input);

    /// <summary>
    /// 查询当前学生本人的个人数据申请历史、审批结果和导出文件就绪状态。
    /// </summary>
    [HttpGet("data-request/list"), DisplayName("心忆轻训个人数据申请列表")]
    public Task<List<XyClientDataRequestOutput>> DataRequestList() => _dataRequestService.List();

    /// <summary>
    /// 下载当前学生本人已完成且未过期的个人数据副本。
    /// </summary>
    [HttpGet("data-request/download/{id:long}"), DisplayName("心忆轻训下载个人数据副本")]
    public Task<FileResult> DownloadDataRequest(long id) => _dataRequestService.Download(id);

    /// <summary>
    /// 获取当前学生的消息通知列表（含未读数量）。
    /// </summary>
    [HttpGet("notification/list"), DisplayName("心忆轻训学生消息列表")]
    public Task<XyNotificationPageOutput> NotificationList([FromQuery] XyPageInput input) => _accountService.NotificationList(input);

    /// <summary>
    /// 标记指定消息为已读。
    /// </summary>
    [HttpPost("notification/read"), DisplayName("心忆轻训标记消息已读")]
    public Task ReadNotification([FromBody] XyIdInput input) => _accountService.ReadNotification(input);

    /// <summary>
    /// 将当前学生账号下所有未读消息一次性标记为已读。
    /// </summary>
    [HttpPost("notification/read-all"), DisplayName("心忆轻训全部消息已读")]
    public Task ReadAllNotifications() => _accountService.ReadAllNotifications();

    /// <summary>
    /// 获取星尘兑换商品目录、余额与历史兑换记录。
    /// </summary>
    [HttpGet("stardust/rewards"), DisplayName("心忆轻训星尘兑换目录")]
    public Task<object> StardustRewards() => _accountService.StardustRewards();

    /// <summary>
    /// 使用星尘兑换星球皮肤、头像框或实体文创。
    /// </summary>
    [HttpPost("stardust/redeem"), DisplayName("心忆轻训星尘兑换")]
    public Task<object> RedeemStardust([FromBody] XyStardustRedeemInput input) => _accountService.RedeemStardust(input);

    /// <summary>
    /// 获取当前学生的《个人信息处理报告》。
    /// </summary>
    [HttpGet("privacy-report"), DisplayName("心忆轻训个人信息处理报告")]
    public Task<XyClientPrivacyReportOutput> PrivacyReport() => _accountService.PrivacyReport();
}
