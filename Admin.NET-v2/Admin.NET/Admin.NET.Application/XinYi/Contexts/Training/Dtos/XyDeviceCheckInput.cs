using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 学生端设备检测结果上报输入 DTO。
/// 🧠 业务含义：工作记忆训练对浏览器环境有严格要求（键盘响应、全屏、稳定帧率），
/// 在开始训练前必须完成设备检测，确保实验条件达标。
/// </summary>
public sealed record XyDeviceCheckInput
{
    /// <summary>检测结果等级（"Passed" 或 "Failed"）。Required 确保非空</summary>
    [Required]
    public string ResultLevel { get; set; }

    /// <summary>浏览器名称/版本，如 "Chrome 120"</summary>
    public string Browser { get; set; }
    /// <summary>操作系统名称/版本</summary>
    public string Os { get; set; }
    /// <summary>屏幕分辨率，如 "1920x1080"</summary>
    public string Screen { get; set; }
    /// <summary>设备像素比（devicePixelRatio），高清屏检测</summary>
    public decimal Dpr { get; set; }
    /// <summary>是否支持全屏 API</summary>
    public bool FullscreenSupported { get; set; }
    /// <summary>音频设备是否正常</summary>
    public bool AudioOk { get; set; }
    /// <summary>网络延迟毫秒数</summary>
    public decimal NetworkLatencyMs { get; set; }
    /// <summary>估算的浏览器渲染帧率（FPS）</summary>
    public decimal FpsEstimate { get; set; }
    /// <summary>前端采集的完整原始检测数据 JSON</summary>
    public string RawJson { get; set; }
}