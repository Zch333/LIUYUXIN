// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
// 
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
// 
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Application;

/// <summary>
/// HRV 记录输出 DTO（科研端使用）。
/// 只展示被试编号（ParticipantNo），不 JOIN 真实姓名，保护隐私。
/// </summary>
public sealed class XyHrvRecordOutput
{
    public long Id { get; set; }
    /// <summary>所属项目 Id</summary>
    public long ProjectId { get; set; }
    /// <summary>被试编号（去标识化展示）</summary>
    public string ParticipantNo { get; set; }
    /// <summary>采集阶段：rest/training</summary>
    public string Phase { get; set; }
    /// <summary>平均心率（bpm）</summary>
    public decimal MeanHr { get; set; }
    /// <summary>SDNN 标准差（ms），反映总体 HRV</summary>
    public decimal Sdnn { get; set; }
    /// <summary>RMSSD（ms），反映副交感神经活性</summary>
    public decimal Rmssd { get; set; }
    /// <summary>pNN50（%）</summary>
    public decimal Pnn50 { get; set; }
    /// <summary>伪迹剔除率（%），过高说明采集质量差</summary>
    public decimal? ArtifactRatio { get; set; }
    /// <summary>有效 RR 间期样本数</summary>
    public int SampleCount { get; set; }
    /// <summary>采集来源：manual_rr/manual_metric/import/bluetooth</summary>
    public string CaptureSource { get; set; }
    /// <summary>采集时间</summary>
    public DateTime CaptureTime { get; set; }
    /// <summary>是否已脱敏（默认 true，符合数据保护要求）</summary>
    public bool IsMasked { get; set; } = true;
}