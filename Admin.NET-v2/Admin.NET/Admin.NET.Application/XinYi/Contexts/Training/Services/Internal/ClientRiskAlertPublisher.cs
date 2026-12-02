using Admin.NET.Core.Service;
using Furion.DependencyInjection;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训学生端风险预警双通道推送权威服务（Single Source of Truth）。
/// 统一封装量表测评与训练情绪触发后的教师收件人解析、脱敏文案组装、
/// 站内通知落库与系统消息实时推送，消除 ClientScaleService 与 ClientSessionService 的重复实现。
/// </summary>
public class ClientRiskAlertPublisher : ITransient
{
    private readonly UserManager _userManager;
    private readonly SqlSugarRepository<XyClass> _classRep;
    private readonly SqlSugarRepository<XyNotification> _notificationRep;
    private readonly SysMessageService _messageService;

    public ClientRiskAlertPublisher(
        UserManager userManager,
        SqlSugarRepository<XyClass> classRep,
        SqlSugarRepository<XyNotification> notificationRep,
        SysMessageService messageService)
    {
        _userManager = userManager;
        _classRep = classRep;
        _notificationRep = notificationRep;
        _messageService = messageService;
    }

    /// <summary>
    /// 向被试所在班级的心理教师与班主任双通道发送脱敏风险预警通知。
    /// </summary>
    public async Task PublishAsync(XyParticipant participant, XyRiskAlert alert)
    {
        // 收件人收敛：仅班主任/导师，无人可通知时静默跳过
        var xyClass = await _classRep.GetByIdAsync(participant.ClassId);
        var teacherUserIds = new[] { xyClass?.TeacherUserId, xyClass?.AdvisorUserId }
            .Where(u => u.HasValue && u.Value > 0)
            .Select(u => u!.Value)
            .Distinct()
            .ToList();
        if (teacherUserIds.Count == 0) return;

        // 脱敏红线：红色风险用强提醒标题；通知内容只用脱敏编号，不出现学生实名
        var title = alert.RiskLevel >= XyRiskLevelEnum.Red ? "心忆轻训红色风险预警" : "心忆轻训风险预警";
        var content = $"被试 {XyDataMasker.MaskCode(participant.ParticipantNo)} 触发{alert.RiskLevel}预警，请及时进入教师端处理。";

        await _notificationRep.InsertRangeAsync(teacherUserIds.Select(userId => new XyNotification
        {
            UserId = userId,
            Title = title,
            Content = content,
            IsRead = false
        }).ToList());

        // 双通道送达：站内通知落库 + 系统消息推送，保证教师在驾驶舱与消息中心均可见
        await _messageService.SendUsers(new MessageInput
        {
            UserIds = teacherUserIds,
            Title = title,
            MessageType = alert.RiskLevel >= XyRiskLevelEnum.Red ? MessageTypeEnum.Error : MessageTypeEnum.Warning,
            Message = content,
            SendUserId = _userManager.UserId.ToString(),
            SendUserName = "心忆轻训",
            SendTime = DateTime.Now
        });
    }
}
