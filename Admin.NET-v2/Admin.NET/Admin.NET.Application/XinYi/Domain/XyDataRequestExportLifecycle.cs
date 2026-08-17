namespace Admin.NET.Application;

/// <summary>
/// 个人数据导出申请与异步导出任务之间的状态映射（Functional Core）。
/// 数据申请负责审批证据链，导出任务负责文件生成；本类型统一两者在学生端的展示和终态回写规则。
/// </summary>
public static class XyDataRequestExportLifecycle
{
    /// <summary>
    /// 学生端展示状态：申请仍在 Processing 时，导出任务的 Completed/Closed 才能覆盖为终态；
    /// Pending/Rejected 等审批结论不可被异常导出记录反向覆盖。
    /// </summary>
    public static XyReviewStatusEnum ResolveClientStatus(
        XyReviewStatusEnum requestStatus,
        XyReviewStatusEnum? exportStatus)
    {
        if (requestStatus != XyReviewStatusEnum.Processing || !exportStatus.HasValue)
            return requestStatus;

        return exportStatus.Value switch
        {
            XyReviewStatusEnum.Completed => XyReviewStatusEnum.Completed,
            XyReviewStatusEnum.Closed => XyReviewStatusEnum.Closed,
            _ => requestStatus
        };
    }

    /// <summary>完成态 + 文件就绪 + 未过期才允许下载。</summary>
    public static bool CanDownload(
        XyReviewStatusEnum requestStatus,
        XyReviewStatusEnum? exportStatus,
        bool fileReady,
        DateTime? expireTime,
        DateTime now)
        => requestStatus == XyReviewStatusEnum.Completed
            && exportStatus == XyReviewStatusEnum.Completed
            && fileReady
            && (!expireTime.HasValue || expireTime.Value > now);

    /// <summary>将导出任务终态映射为数据申请终态；非终态输入 Fail Fast。</summary>
    public static XyReviewStatusEnum ResolveTerminalRequestStatus(XyReviewStatusEnum exportStatus)
        => exportStatus switch
        {
            XyReviewStatusEnum.Completed => XyReviewStatusEnum.Completed,
            XyReviewStatusEnum.Closed => XyReviewStatusEnum.Closed,
            _ => throw new InvalidOperationException($"Export status {exportStatus} is not terminal.")
        };
}
