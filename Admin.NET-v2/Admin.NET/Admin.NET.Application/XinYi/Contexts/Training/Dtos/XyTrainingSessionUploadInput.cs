using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 学生端上传训练 Session 数据的输入 DTO。
/// 包含 Session 汇总统计、设备快照、质量遥测和 Trial 级明细数据。
/// 🧠 业务含义：Upload 是 Trial 数据从客户端到服务端的批量传输端点。
/// 前端在训练过程中或完成后，将所有 Trial 数据打包上传。
/// 后端验签（IntegritySignature）确保数据在传输途中未被篡改。
/// 📘 语法：List&lt;T&gt; 初始化 = new() 使用 C# 9 目标类型 new 表达式。
/// </summary>
public class XyTrainingSessionUploadInput
{
    /// <summary>训练 Session Id。[Required] 确保必填</summary>
    [Required]
    public long SessionId { get; set; }

    /// <summary>科研项目 Id</summary>
    public long ProjectId { get; set; }
    /// <summary>被试档案 Id</summary>
    public long ParticipantId { get; set; }
    /// <summary>训练任务 Id</summary>
    public long TaskId { get; set; }
    /// <summary>训练开始时间（前端本地时间，兼容离线场景）</summary>
    public DateTime? StartTime { get; set; }
    /// <summary>训练结束时间</summary>
    public DateTime? EndTime { get; set; }
    /// <summary>Trial 总数</summary>
    public int TotalTrialsCount { get; set; }
    /// <summary>正确 Trial 数</summary>
    public int CorrectTrialsCount { get; set; }
    /// <summary>平均反应时（毫秒）</summary>
    public decimal AverageReactionTime { get; set; }
    /// <summary>设备检测环境快照 JSON</summary>
    public string DeviceCheckSnapshotJson { get; set; }
    /// <summary>质量遥测数据 JSON（切屏、丢帧等）</summary>
    public string QualityTelemetryJson { get; set; }

    /// <summary>
    /// Trial 上报 HMAC-SHA256 完整性签名（十六进制小写）。
    /// 正式训练必须提供；缺签、令牌失效或签名不匹配均由 UploadSession Fail Fast 拒收并审计。
    /// 断点补传必须复用首次生成并缓存的原始签名。
    /// </summary>
    public string IntegritySignature { get; set; }

    /// <summary>Trial 级明细数据列表</summary>
    public List<XyTrainingTrialInput> Trials { get; set; } = new();
}
