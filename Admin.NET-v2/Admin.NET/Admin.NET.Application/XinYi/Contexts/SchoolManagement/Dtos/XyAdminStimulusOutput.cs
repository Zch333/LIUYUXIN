// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
// 
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
// 
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Application;

/// <summary>
/// 管理端刺激材料列表输出 DTO。
/// 刺激材料是训练任务的核心素材，如情绪Stroop任务中的情绪词语/图片。
/// </summary>
public class XyAdminStimulusOutput
{
    public long Id { get; set; }
    /// <summary>关联的训练任务 Id</summary>
    public long TaskId { get; set; }
    /// <summary>材料类型，如"word""image""audio"</summary>
    public string MaterialType { get; set; }
    /// <summary>刺激内容，如词语文本、图片 URL 或文件路径</summary>
    public string Content { get; set; }
    /// <summary>效价分类，如 "positive"（正性）、"negative"（负性）、"neutral"（中性）
    /// 用于情绪工作记忆训练中的情绪刺激控制</summary>
    public string Valence { get; set; }
    /// <summary>是否启用该刺激材料</summary>
    public bool IsEnabled { get; set; }
}