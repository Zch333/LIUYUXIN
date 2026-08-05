namespace Admin.NET.Application;

public class XyComplianceExportJobOutput
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public string DatasetType { get; set; }
    public string ApplyReason { get; set; }
    public XyReviewStatusEnum Status { get; set; }
    public DateTime? ExpireTime { get; set; }
    public string FileUrl { get; set; }
    public DateTime CreateTime { get; set; }

    /// <summary>导出法律处理目的（P0-1 用途隔离）</summary>
    public XyExportPurpose Purpose { get; set; }

    /// <summary>审批人 Id（审批证据链，P1-3）</summary>
    public long? ReviewUserId { get; set; }

    /// <summary>审批时间</summary>
    public DateTime? ReviewTime { get; set; }

    /// <summary>审批意见（通过/拒绝理由）</summary>
    public string ReviewRemark { get; set; }

    /// <summary>
    /// 服务端权威可下载标记（P1-5）：完成态 + 文件就绪 + 未过期。
    /// 前端直接消费，不再自行拼凑判定逻辑（与 AssertExportDownloadable 语义一致）。
    /// </summary>
    public bool CanDownload { get; set; }
}