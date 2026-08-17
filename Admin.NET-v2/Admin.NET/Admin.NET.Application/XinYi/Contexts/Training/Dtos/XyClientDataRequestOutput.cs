namespace Admin.NET.Application;

/// <summary>
/// 学生端个人数据申请进度输出。
/// 文件路径永不下发；CanDownload 由服务端按完成态、文件就绪和有效期统一裁决。
/// </summary>
public sealed class XyClientDataRequestOutput
{
    public long Id { get; set; }
    public XyDataRequestTypeEnum RequestType { get; set; }
    public string Reason { get; set; }
    public XyReviewStatusEnum Status { get; set; }
    public DateTime CreateTime { get; set; }
    public DateTime? ReviewTime { get; set; }
    public string ReviewRemark { get; set; }
    public XyReviewStatusEnum? ExportStatus { get; set; }
    public DateTime? ExpireTime { get; set; }
    public bool CanDownload { get; set; }
}
