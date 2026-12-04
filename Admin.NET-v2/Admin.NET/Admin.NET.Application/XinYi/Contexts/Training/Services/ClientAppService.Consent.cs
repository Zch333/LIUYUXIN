using Furion.DatabaseAccessor;
using System.ComponentModel;

namespace Admin.NET.Application;

/// <summary>ClientAppService — 知情同意能力分部（HTTP 薄委托）：当前同意书 / 签署。</summary>
public partial class ClientAppService
{
    /// <summary>
    /// 获取系统当前启用的最新知情同意书文本模版。
    /// </summary>
    [HttpGet("consent/current"), DisplayName("心忆轻训当前知情同意")]
    public Task<XyClientConsentOutput> CurrentConsent() => _consentService.CurrentConsent();

    /// <summary>
    /// 学生在线确认并签署知情同意书。
    /// 签署后状态将流转至待基线状态。
    /// </summary>
    [HttpPost("consent/sign"), DisplayName("心忆轻训签署知情同意")]
    [UnitOfWork]
    public Task SignConsent(XyConsentSignInput input) => _consentService.SignConsent(input);
}
