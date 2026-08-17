namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训学生端服务（门面）。
/// 按业务能力拆分为多个 partial：Account/Consent/Device/Session/Scale。
/// 本文件仅承载：路由与鉴权特性、协作服务依赖注入字段与构造。
/// 业务逻辑下沉至 Internal/Client*Service；门面仅做 HTTP 委托（BLUE.MD 5.4.1 / P0 方案 3A）。
/// </summary>
[ApiDescriptionSettings("心忆轻训学生端", Name = "XyClient", Order = 101)]
[Route("api/xinyi/client")]
[Authorize]
[XyAuthorize(XyRole.Student)]
public partial class ClientAppService : IDynamicApiController, ITransient
{
    private readonly ClientAccountService _accountService;
    private readonly ClientDataRequestService _dataRequestService;
    private readonly ClientSessionService _sessionService;
    private readonly ClientConsentService _consentService;
    private readonly ClientDeviceService _deviceService;
    private readonly ClientScaleService _scaleService;

    /// <summary>
    /// 初始化学生端门面服务，由依赖注入机制自动装配协作服务组件。
    /// </summary>
    public ClientAppService(
        ClientAccountService accountService,
        ClientDataRequestService dataRequestService,
        ClientSessionService sessionService,
        ClientConsentService consentService,
        ClientDeviceService deviceService,
        ClientScaleService scaleService)
    {
        _accountService = accountService;
        _dataRequestService = dataRequestService;
        _sessionService = sessionService;
        _consentService = consentService;
        _deviceService = deviceService;
        _scaleService = scaleService;
    }
}
