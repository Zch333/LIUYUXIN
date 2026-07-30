using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// RCT 分组定义输入 DTO。
/// 用于创建或编辑 RCT 实验组/对照组的配置。
/// </summary>
public class XyRctGroupInput
{
    /// <summary>分组 Id（更新时必填）</summary>
    public long Id { get; set; }

    /// <summary>所属项目 Id，必填</summary>
    [Required]
    public long ProjectId { get; set; }

    /// <summary>
    /// 组别编码，系统内部标识，必填。
    /// 如 "Training"（干预组）、"ActiveControl"（主动对照组）。
    /// </summary>
    [Required, MaxLength(32)]
    public string GroupCode { get; set; }

    /// <summary>
    /// 盲态标签，必填。
    /// 如 "A组"、"B组"，用于遮蔽组的真实功能属性。
    /// </summary>
    [Required, MaxLength(32)]
    public string BlindLabel { get; set; }

    /// <summary>
    /// 随机化分配权重，范围 1-100。
    /// 默认 1，值越大该组在随机化中获得入组的概率越高。
    /// </summary>
    [Range(1, 100)]
    public int Ratio { get; set; } = 1;
}
