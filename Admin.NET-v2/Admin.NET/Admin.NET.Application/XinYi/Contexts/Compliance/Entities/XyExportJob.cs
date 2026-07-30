using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 后台科研大数据批量导出任务实体。
/// 为符合知情同意和GCP伦理安全规范，任何项目导出必须生成此记录，由合规审批人授权后执行。
/// </summary>
[SugarTable("xy_export_job", "心忆轻训导出任务表")]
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
    public DateTime? ExpireTime { get; set; }

    /// <summary>
    /// 导出任务生成后的受控文件地址。首期落本地静态目录，后续可替换为私有 OSS 对象 Key。
    /// </summary>
    [SugarColumn(ColumnDescription = "导出文件地址", Length = 512, IsNullable = true)]
    public string FileUrl { get; set; }
}