using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 后台科研大数据批量导出任务实体。
/// 为符合知情同意和GCP伦理安全规范，任何项目导出必须生成此记录，由合规审批人授权后执行。
/// </summary>
[SugarTable("xy_export_job", "心忆轻训导出任务表")]
[SugarIndex("idx_xy_export_job_status_lease", nameof(Status), OrderByType.Asc, nameof(LeaseUntil), OrderByType.Asc)]
[SugarIndex("idx_xy_export_job_proj_status", nameof(ProjectId), OrderByType.Asc, nameof(Status), OrderByType.Asc)]
[SugarIndex("idx_xy_export_job_data_req", nameof(DataRequestId), OrderByType.Asc, nameof(Status), OrderByType.Asc)]
public class XyExportJob : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 导出目标科研项目Id
    /// </summary>
    public long ProjectId { get; set; }

    /// <summary>
    /// 导出数据集分类，如 "ParticipantInfo" (被试档案), "TrainingTrialDetails" (毫秒答题明细数据)
    /// </summary>
    [SugarColumn(ColumnDescription = "数据集类型", Length = 64)]
    public string DatasetType { get; set; }

    /// <summary>
    /// 导出法律处理目的（审阅报告 P0-1：用途隔离）。
    /// ResearchDeidentified=科研去标识化导出；SubjectAccessRequest=数据主体个人数据副本。
    /// 创建后不可变，科研通道强制仅允许 ResearchDeidentified。
    /// </summary>
    [SugarColumn(ColumnDescription = "导出用途")]
    public XyExportPurpose Purpose { get; set; } = XyExportPurpose.ResearchDeidentified;

    /// <summary>
    /// 导出任务来源（审阅报告 P0-1）：ResearchApplication=科研申请；DataRequest=数据主体请求内部创建。
    /// 创建后不可变。SubjectAccessRequest 任务必须 Origin=DataRequest 且 DataRequestId/SubjectParticipantId 非空。
    /// </summary>
    [SugarColumn(ColumnDescription = "导出任务来源")]
    public XyExportOrigin Origin { get; set; } = XyExportOrigin.ResearchApplication;

    /// <summary>
    /// 来源为数据主体请求时的 xy_data_request 主键（审批证据链关联）。
    /// </summary>
    [SugarColumn(ColumnDescription = "数据申请Id", IsNullable = true)]
    public long? DataRequestId { get; set; }

    /// <summary>
    /// 数据主体访问请求的目标被试 Id（仅 SubjectAccessRequest 任务有值）。
    /// 取代 DatasetType 字符串前缀中的内嵌 Id。
    /// </summary>
    [SugarColumn(ColumnDescription = "数据主体被试Id", IsNullable = true)]
    public long? SubjectParticipantId { get; set; }

    /// <summary>
    /// 申请导出人员填写的合理使用说明和科研项目目的
    /// </summary>
    [SugarColumn(ColumnDescription = "申请原因", Length = 512)]
    public string ApplyReason { get; set; }

    /// <summary>
    /// 导出任务审核状态：待审核、通过、拒绝、生成中、已生成
    /// </summary>
    public XyReviewStatusEnum Status { get; set; } = XyReviewStatusEnum.Pending;

    /// <summary>
    /// 导出的数据下载包对研究人员临时开放的可下载失效时间
    /// </summary>
    [SugarColumn(ColumnDescription = "下载链接失效时间", IsNullable = true)]
    public DateTime? ExpireTime { get; set; }

    /// <summary>
    /// 导出任务生成后的受控文件地址。首期落本地静态目录，后续可替换为私有 OSS 对象 Key。
    /// </summary>
    [SugarColumn(ColumnDescription = "导出文件地址", Length = 512, IsNullable = true)]
    public string FileUrl { get; set; }

    /// <summary>
    /// 审批人 Id（审阅报告 P1-3：审批证据链，回答"谁在何时审批了什么"）。
    /// </summary>
    [SugarColumn(ColumnDescription = "审批人Id", IsNullable = true)]
    public long? ReviewUserId { get; set; }

    /// <summary>
    /// 审批时间。与 Status 的 Pending→Approved/Rejected 转换同事务写入。
    /// </summary>
    [SugarColumn(ColumnDescription = "审批时间", IsNullable = true)]
    public DateTime? ReviewTime { get; set; }

    /// <summary>
    /// 审批意见（通过/拒绝理由）。
    /// </summary>
    [SugarColumn(ColumnDescription = "审批意见", Length = 512, IsNullable = true)]
    public string ReviewRemark { get; set; }

    /// <summary>
    /// 当前持有任务执行权的 Worker 实例标识（机器名:进程Id）。
    /// 审阅报告 P1-6：配合 LeaseUntil 实现崩溃任务的超时回收。
    /// </summary>
    [SugarColumn(ColumnDescription = "执行Worker标识", Length = 128, IsNullable = true)]
    public string WorkerId { get; set; }

    /// <summary>
    /// 执行租约到期时间。Processing 状态超过该时间即视为 Worker 崩溃，
    /// 其他实例可按"Approved OR (Processing AND LeaseUntil&lt;now)"条件原子重领（P1-6）。
    /// </summary>
    [SugarColumn(ColumnDescription = "执行租约到期时间", IsNullable = true)]
    public DateTime? LeaseUntil { get; set; }

    /// <summary>
    /// 已尝试执行次数。达到上限后进入死信（Closed），不再无限重试（P1-6）。
    /// </summary>
    [SugarColumn(ColumnDescription = "已尝试执行次数")]
    public int AttemptCount { get; set; }

    /// <summary>
    /// 最近一次执行失败的脱敏原因（完整堆栈仅在应用日志，不入库）。
    /// </summary>
    [SugarColumn(ColumnDescription = "最近失败原因", Length = 512, IsNullable = true)]
    public string LastError { get; set; }
}