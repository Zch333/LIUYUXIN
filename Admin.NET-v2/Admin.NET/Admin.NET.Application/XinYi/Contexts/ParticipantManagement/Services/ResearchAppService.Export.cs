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
    /// 科研端下载导出文件前落审计，确保"谁在何时下载哪个数据包"可追溯。
    /// </summary>
    [HttpPost("export/download-log"), DisplayName("心忆轻训科研导出下载审计")]
    [XyAuthorize(XyRole.Research)]
    public async Task LogExportDownload(XyLogDownloadInput input)
    {
        var exportJob = await _exportRep.GetByIdAsync(input.ExportJobId) ?? throw Oops.Oh("导出任务不存在");
        await EnsureResearchProjectAccess(exportJob.ProjectId);
        AssertExportDownloadable(exportJob);

        await _downloadLogRep.InsertAsync(new XyExportDownloadLog
        {
            ExportJobId = input.ExportJobId,
            DownloadUserId = _accessGuard.UserId,
            DownloadTime = DateTime.Now,
            IpAddress = string.Empty
        });

        await WriteAudit("ExportDownload", exportJob.ProjectId, string.Format("科研端记录导出下载：ExportJobId={0}", input.ExportJobId));
    }

    /// <summary>
    /// 科研端受控下载导出文件。文件不走 wwwroot 静态目录，必须经过权限、状态和过期校验。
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
            IpAddress = string.Empty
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
