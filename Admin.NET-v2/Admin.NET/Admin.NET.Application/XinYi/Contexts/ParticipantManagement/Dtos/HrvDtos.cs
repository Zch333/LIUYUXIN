using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// HRV 手工录入输入 DTO（科研端使用）。
/// 采用"二选一"设计：推荐优先使用 RrText 原始 RR 间期（由后端纯函数自动计算指标），
/// 四项统计指标（MeanHr/Sdnn/Rmssd/Pnn50）作为应急手段。
/// </summary>
/// <remarks>
/// 📘 sealed record 语法说明：
/// sealed 防止被继承，record 提供基于值的相等性比较（而非引用比较）。
/// 这里用 class 而非 record 是因为此 DTO 需要被绑定验证属性。
/// 
/// 🧪 HRV 录入策略：
/// 方式一（推荐）：粘贴原始 RR 间期序列（毫秒），如 "682,715,698,720,..."，
///   后端 XyHrvDomain.CalculateMetrics 纯函数自动计算 SDNN/RMSSD/pNN50。
/// 方式二（应急）：直接手动输入 SDNN、RMSSD、pNN50 等统计指标，
///   适用于从设备软件复制的只有统计结果没有原始数据的情况。
/// 两种方式都支持，后端会根据是否提供了 RrText 来自动判断。
/// </remarks>
public sealed class XyHrvManualInput
{
    /// <summary>被试 Id，必填</summary>
    [Required]
    public long ParticipantId { get; set; }

    /// <summary>关联的训练会话 Id（可选，训练中采集时关联）</summary>
    public long? SessionId { get; set; }

    /// <summary>
    /// 采集阶段：rest（静息态）/ training（任务态）
    /// 默认静息态。静息态反映基线自主神经活动，任务态反映认知负荷下的生理反应。
    /// </summary>
    [Required, MaxLength(16)]
    public string Phase { get; set; } = "rest";

    /// <summary>
    /// 原始 RR 间期文本，以逗号或空格分隔的毫秒值序列。
    /// 例如 "682,715,698,720,688"。
    /// 如果填写此字段，后端会调用 XyHrvDomain.CalculateMetrics 纯函数
    /// 自动复算 SDNN、RMSSD、pNN50 和 MeanHR 等指标。
    /// 推荐优先使用此方式录入。
    /// </summary>
    public string RrText { get; set; }

    /// <summary>平均心率（bpm），方式二应急录入时使用</summary>
    public decimal? MeanHr { get; set; }
    /// <summary>SDNN 标准差（ms），方式二应急录入时使用</summary>
    public decimal? Sdnn { get; set; }
    /// <summary>RMSSD（ms），方式二应急录入时使用</summary>
    public decimal? Rmssd { get; set; }
    /// <summary>pNN50（百分比），方式二应急录入时使用</summary>
    public decimal? Pnn50 { get; set; }

    /// <summary>采集设备型号，如 "Polar H10"，用于追溯设备类型</summary>
    [MaxLength(64)]
    public string DeviceModel { get; set; }

    /// <summary>备注，如采集时的特殊情况说明</summary>
    [MaxLength(256)]
    public string Note { get; set; }
}