using System.ComponentModel;

namespace Admin.NET.Application;

/// <summary>ClientAppService — 设备检测能力分部（HTTP 薄委托）：检测配置 / 提交检测结果。</summary>
public partial class ClientAppService
{
    /// <summary>
    /// 获取前端设备及按键响应时延的环境检测阈值配置。
    /// </summary>
    [HttpGet("device/check-config"), DisplayName("心忆轻训设备检测配置")]
    public Task<object> DeviceCheckConfig() => _deviceService.DeviceCheckConfig();

    /// <summary>
    /// 提交当前被试训练设备的环境校验结果（写入审计日志）。
    /// </summary>
    [HttpPost("device/check-result"), DisplayName("心忆轻训提交设备检测")]
    public Task DeviceCheckResult(XyDeviceCheckInput input) => _deviceService.DeviceCheckResult(input);
}
