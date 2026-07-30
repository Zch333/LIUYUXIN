using System.Text.Json;
using Admin.NET.Core.Service;
using Furion.FriendlyException;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 学生端设备检测协作服务。无 HTTP 路由；由 ClientAppService 门面委托。
/// </summary>
public sealed class ClientDeviceService : ITransient
{
    private readonly ClientGateService _gate;
    private readonly UserManager _userManager;
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;

    public ClientDeviceService(
        ClientGateService gate,
        UserManager userManager,
        SqlSugarRepository<XyAuditEvent> auditRep)
    {
        _gate = gate;
        _userManager = userManager;
        _auditRep = auditRep;
    }

    /// <summary>
    /// 获取前端设备及按键响应时延的环境检测阈值配置。
    /// </summary>
    public async Task<object> DeviceCheckConfig()
    {
        return new
        {
            // 声明实验研究所需的必备物理按键
            requiredKeys = new[] { "Space", "KeyJ", "KeyK", "ArrowUp", "ArrowDown", "Digit1", "Digit2", "Digit3", "Digit4" },
            minWidth = 1280,
            minHeight = 720,
            recommendBrowsers = new[] { "Chrome", "Edge", "Firefox", "Safari" }
        };
    }

    /// <summary>
    /// 提交当前被试训练设备的环境校验结果（写入审计日志）。
    /// </summary>
    public async Task DeviceCheckResult(XyDeviceCheckInput input)
    {
        var participant = await _gate.RequireStudentAccess();
        if (!string.Equals(input.ResultLevel, "Passed", StringComparison.OrdinalIgnoreCase))
            throw Oops.Oh("设备检测未通过，请调整浏览器、屏幕、键盘或网络后重试");

        // 记录设备检测结果到审计事件表
        await _auditRep.InsertAsync(new XyAuditEvent
        {
            UserId = _userManager.UserId,
            ParticipantId = participant.Id,
            ProjectId = participant.ProjectId,
            Action = "DeviceCheck",
            Summary = $"设备检测结果：{input.ResultLevel}",
            PayloadJson = JsonSerializer.Serialize(input)
        });
    }
}
