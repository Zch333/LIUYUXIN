using System.ComponentModel;
using Furion.FriendlyException;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// ResearchAppService — 科研导出能力分部：申请 / 分页 / 下载审计 / 受控下载。
/// </summary>
public partial class ResearchAppService
{
    /// <summary>
    /// 申请将项目下的数据集（如 12周RCT实验原始明细）进行导出。
    /// 系统在后台异步创建导出工作任务（Status = Pending），需由数据安全委员会在后台审核合规性。
    /// </summary>
    /// <param name="input">包含项目Id及导出理由</param>
    /// <returns>新导出的工作包任务状态与预计就绪时间</returns>
    [HttpPost("export/apply"), DisplayName("心忆轻训科研导出申请")]
    [XyAuthorize(XyRole.Research)]
    public async Task<object> ExportApply(XyExportApplyInput input)
    {
        await EnsureResearchProjectAccess(input.ProjectId);
        var activeLock = await _lockRep.AsQueryable()
            .Where(u => u.ProjectId == input.ProjectId && u.IsLocked)
            .OrderByDescending(u => u.CreateTime)
            .FirstAsync();
        if (activeLock == null) throw Oops.Oh("科研导出必须先完成数据锁库");

        var newEntity = await _exportRep.AsInsertable(new XyExportJob
        {
            ProjectId = input.ProjectId,
            DatasetType = input.DatasetType,
            ApplyReason = $"LockVersion={activeLock.LockVersion}; {input.ApplyReason}",
            Status = XyReviewStatusEnum.Pending
        }).ExecuteReturnEntityAsync();

        var id = newEntity.Id;
        await WriteAudit("ResearchExportApply", input.ProjectId, $"科研导出申请：DatasetType={input.DatasetType}, LockVersion={activeLock.LockVersion}");
        return new { jobId = id, jobStatus = "Pending", etaSeconds = 30 };
    }

    /// <summary>
    /// 科研端查看本人授权项目下的导出任务状态与生成结果。
    /// </summary>
    [HttpPost("export/page"), DisplayName("心忆轻训科研导出任务分页")]
    [XyAuthorize(XyRole.Research)]
    public async Task<SqlSugarPagedList<XyComplianceExportJobOutput>> ExportPage(XyPageInput input)
    {
        var projectIds = await GetAuthorizedProjectIds();

        var page = await _exportRep.AsQueryable()
            .WhereIF(projectIds != null, u => projectIds.Contains(u.ProjectId))
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyComplianceExportJobOutput
            {
                Id = u.Id,
                ProjectId = u.ProjectId,
                DatasetType = u.DatasetType,
                ApplyReason = u.ApplyReason,
                Status = u.Status,
                ExpireTime = u.ExpireTime,
                FileUrl = string.IsNullOrWhiteSpace(u.FileUrl) ? null : "ready",
                CreateTime = u.CreateTime
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        await WriteAudit("ResearchExportRead", input.ProjectId, string.Format("科研导出任务读取：Page={0}, PageSize={1}", input.Page, input.PageSize));
        return page;
    }

    /// <summary>
    /// 兼容保留旧路由，但禁止客户端直接写权威下载审计。
    /// 权威记录只允许由真实下载路径在文件验签解密成功后追加。
    /// </summary>
    [HttpPost("export/download-log"), DisplayName("心忆轻训科研导出下载审计（已停用）")]
    [XyAuthorize(XyRole.Research)]
    public Task RejectStandaloneDownloadLog()
        => throw Oops.Oh("下载审计由实际文件下载自动记录，请直接使用导出下载功能");

    /// <summary>
    /// 科研端受控下载导出文件。文件不走 wwwroot 静态目录，必须经过权限、状态和过期校验。
    /// 下载审计（谁/何时/何 IP 下载了哪份文件）在验签解密成功后写入，是唯一权威下载证据。
    /// </summary>
    [HttpGet("export/download/{id:long}"), DisplayName("心忆轻训科研导出下载")]
    [XyAuthorize(XyRole.Research)]
    public async Task<FileResult> DownloadExport(long id)
    {

        var exportJob = await _exportRep.GetByIdAsync(id) ?? throw Oops.Oh("导出任务不存在");
        await EnsureResearchProjectAccess(exportJob.ProjectId);
        AssertExportDownloadable(exportJob);

        var download = await ReadExportForDownload(exportJob);

        await _downloadLogRep.InsertAsync(new XyExportDownloadLog
        {
            ExportJobId = id,
            DownloadUserId = _accessGuard.UserId,
            DownloadTime = DateTime.Now,
            // 审阅报告 P1-5：只读 ForwardedHeaders 中间件处理后的 RemoteIpAddress，不信原始 XFF 头
            IpAddress = App.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? string.Empty
        });

        await WriteAudit("ExportDownload", exportJob.ProjectId, string.Format("科研端下载导出文件：ExportJobId={0}", id));

        return new FileContentResult(download.Content, download.ContentType) { FileDownloadName = download.FileName };
    }

    /// <summary>
    /// 下载前状态守卫：审批、生成、过期三类失败都直接阻断。
    /// </summary>
    private static void AssertExportDownloadable(XyExportJob exportJob)
    {
        if (exportJob.Status != XyReviewStatusEnum.Completed || string.IsNullOrWhiteSpace(exportJob.FileUrl))
            throw Oops.Oh("导出任务尚未生成完成，不能下载");
        if (exportJob.ExpireTime.HasValue && exportJob.ExpireTime.Value < DateTime.Now)
            throw Oops.Oh("导出文件已过期，请重新申请");
    }

    private static async Task<XyExportDownloadFile> ReadExportForDownload(XyExportJob exportJob)
    {
        try
        {
            // XYENC2 必须用写入时的同一 AAD 验签；XYENC1 遗留文件由解密层忽略 AAD
            return await XyExportFileStore.ReadForDownloadAsync(
                exportJob.FileUrl, CancellationToken.None, XyExportJobWorker.BuildAssociatedData(exportJob));
        }
        catch (FileNotFoundException)
        {
            throw Oops.Oh("导出文件不存在或已清理，请重新申请");
        }
        catch (Exception)
        {
            throw Oops.Oh("导出文件不可读取，请联系管理员复核");
        }
    }
}
