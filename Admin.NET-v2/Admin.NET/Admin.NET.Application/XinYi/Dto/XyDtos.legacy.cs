#if false
using Admin.NET.Core;
using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

public class XyPageInput : BasePageInput
{
    public long? ProjectId { get; set; }
    public long? SchoolId { get; set; }
    public long? ClassId { get; set; }
    public long? TaskId { get; set; }
    public long? ParticipantId { get; set; }
    public long? ScaleId { get; set; }
    public int? Status { get; set; }
}

public class XyIdInput : BaseIdInput
{
}

public class AddXySchoolInput
{
    [Required(ErrorMessage = "学校名称不能为空"), MaxLength(128)]
    public string Name { get; set; }

    [Required(ErrorMessage = "学校编码不能为空"), MaxLength(64)]
    public string Code { get; set; }

    [MaxLength(64)]
    public string ContactName { get; set; }

    [MaxLength(32)]
    public string ContactPhone { get; set; }

    [MaxLength(256)]
    public string Remark { get; set; }
}

public class UpdateXySchoolInput : AddXySchoolInput
{
    [Required]
    public long Id { get; set; }
}

public class AddXyClassInput
{
    [Required]
    public long SchoolId { get; set; }

    public long? GradeId { get; set; }

    [Required(ErrorMessage = "班级名称不能为空"), MaxLength(64)]
    public string Name { get; set; }

    public long? TeacherUserId { get; set; }
    public long? AdvisorUserId { get; set; }
}

public class UpdateXyClassInput : AddXyClassInput
{
    [Required]
    public long Id { get; set; }
}

public class AddXyProjectInput
{
    [Required, MaxLength(128)]
    public string ProjectName { get; set; }

    [Required, MaxLength(64)]
    public string ProjectCode { get; set; }

    public long? PiUserId { get; set; }
    public long? SchoolId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int SampleTarget { get; set; }
    public string TimePointConfigJson { get; set; }
}

public class UpdateXyProjectInput : AddXyProjectInput
{
    [Required]
    public long Id { get; set; }
}

public class XyProjectOutput
{
    public long Id { get; set; }
    public string ProjectName { get; set; }
    public string ProjectCode { get; set; }
    public long? PiUserId { get; set; }
    public long? SchoolId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int SampleTarget { get; set; }
    public string TimePointConfigJson { get; set; }
    public XyReviewStatusEnum Status { get; set; }
    public int ParticipantCount { get; set; }
    public int MemberCount { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyProjectMemberInput
{
    public long Id { get; set; }

    [Required]
    public long ProjectId { get; set; }

    [Required]
    public long UserId { get; set; }

    [Required, MaxLength(64)]
    public string RoleCode { get; set; }
}

public class XyProjectMemberOutput
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public long UserId { get; set; }
    public string Account { get; set; }
    public string RealName { get; set; }
    public string RoleCode { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyParticipantStatusInput : XyIdInput
{
    [Required]
    public XyParticipantStatusEnum Status { get; set; }

    [MaxLength(512)]
    public string Remark { get; set; }
}

public class CreateXyStudentAccountInput
{
    [Required, MaxLength(32)]
    public string Account { get; set; }

    [Required, MaxLength(32)]
    public string RealName { get; set; }

    [MaxLength(32)]
    public string Password { get; set; }

    [Required]
    public long ProjectId { get; set; }

    [Required]
    public long SchoolId { get; set; }

    [Required]
    public long ClassId { get; set; }

    [MaxLength(64)]
    public string ParticipantNo { get; set; }

    [MaxLength(32)]
    public string GradeName { get; set; }

    [MaxLength(16)]
    public string Gender { get; set; }

    [MaxLength(32)]
    public string AgeRange { get; set; }

    public bool IsMinor { get; set; } = true;
}

public class XyStudentAccountImportInput
{
    [Required]
    public List<XyStudentAccountImportRowInput> Rows { get; set; } = new();
}

public class XyStudentAccountImportRowInput
{
    public int RowNo { get; set; }

    [Required, MaxLength(32)]
    public string Account { get; set; }

    [Required, MaxLength(32)]
    public string RealName { get; set; }

    [MaxLength(32)]
    public string Password { get; set; }

    [Required]
    public long ProjectId { get; set; }

    [Required]
    public long SchoolId { get; set; }

    [Required]
    public long ClassId { get; set; }

    [MaxLength(64)]
    public string ParticipantNo { get; set; }

    [MaxLength(32)]
    public string GradeName { get; set; }

    [MaxLength(16)]
    public string Gender { get; set; }

    [MaxLength(32)]
    public string AgeRange { get; set; }

    public bool IsMinor { get; set; } = true;
}

public class XyAccountLifecycleInput
{
    [Required]
    public List<long> ParticipantIds { get; set; } = new();
}

public class XyAccountProvisionOutput
{
    public int RowNo { get; set; }
    public string Account { get; set; }
    public string RealName { get; set; }
    public long UserId { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public string InitialPassword { get; set; }
    public string Status { get; set; }
}

public class XyAccountImportFailureOutput
{
    public int RowNo { get; set; }
    public string Account { get; set; }
    public string ParticipantNo { get; set; }
    public string ErrorMessage { get; set; }
}

public class XyAccountImportOutput
{
    public long BatchId { get; set; }
    public string BatchNo { get; set; }
    public int TotalCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public List<XyAccountProvisionOutput> SuccessRows { get; set; } = new();
    public List<XyAccountImportFailureOutput> FailedRows { get; set; } = new();
}

public class XyParticipantAccountOutput
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string Account { get; set; }
    public string RealName { get; set; }
    public StatusEnum AccountStatus { get; set; }
    public string ParticipantNo { get; set; }
    public long ProjectId { get; set; }
    public long SchoolId { get; set; }
    public long ClassId { get; set; }
    public string GradeName { get; set; }
    public string Gender { get; set; }
    public string AgeRange { get; set; }
    public bool IsMinor { get; set; }
    public XyConsentStatusEnum ConsentStatus { get; set; }
    public XyConsentStatusEnum GuardianConsentStatus { get; set; }
    public XyRiskLevelEnum RiskLevel { get; set; }
    public XyParticipantStatusEnum Status { get; set; }
}

public class XyParticipantOutput
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string ParticipantNo { get; set; }
    public long ProjectId { get; set; }
    public long SchoolId { get; set; }
    public long ClassId { get; set; }
    public XyConsentStatusEnum ConsentStatus { get; set; }
    public XyRiskLevelEnum RiskLevel { get; set; }
    public XyParticipantStatusEnum Status { get; set; }
}

public class XyClientMeOutput
{
    public long UserId { get; set; }
    public string Account { get; set; }
    public string RealName { get; set; }
    public XyParticipantOutput Participant { get; set; }
}

public class XyTodayOutput
{
    public DateTime TodayDate { get; set; } = DateTime.Today;
    public XyConsentStatusEnum ConsentStatus { get; set; }
    public bool DeviceChecked { get; set; }
    public bool HasT0ScaleTodo { get; set; }
    public bool TodayTrainingFinished { get; set; }
    public string CurrentStage { get; set; }
    /// <summary>状态机 gating 步骤：consent/guardian/device_check/baseline/training/completed/risk_rest/finished</summary>
    public string GatingStep { get; set; }
    public XyTrainingTaskOutput TrainingTask { get; set; }
    public string GentleReminder { get; set; }
}

public class XyTrainingTaskOutput
{
    public long TaskId { get; set; }
    public string TaskName { get; set; }
    public XyTaskTypeEnum TaskType { get; set; }
    public string Version { get; set; }
    public string ParamsJson { get; set; }
    public string DifficultyRuleJson { get; set; }
}

public class XyConsentSignInput
{
    [Required]
    public long TemplateId { get; set; }

    [Required]
    public bool Confirmed { get; set; }

    [MaxLength(128)]
    public string SignatureHash { get; set; }
}

public class XyDeviceCheckInput
{
    [Required]
    public string ResultLevel { get; set; }

    public string Browser { get; set; }
    public string Os { get; set; }
    public string Screen { get; set; }
    public decimal Dpr { get; set; }
    public bool FullscreenSupported { get; set; }
    public bool AudioOk { get; set; }
    public decimal NetworkLatencyMs { get; set; }
    public decimal FpsEstimate { get; set; }
    public string RawJson { get; set; }
}

public class XyStartSessionInput
{
    public long? TaskId { get; set; }

    public XyTaskTypeEnum TaskType { get; set; }
}

public class XyStartSessionOutput
{
    public long SessionId { get; set; }
    public long ParticipantId { get; set; }
    public DateTime StartTime { get; set; }
}

public class XyTrainingSessionUploadInput
{
    [Required]
    public long SessionId { get; set; }

    public long ProjectId { get; set; }
    public long ParticipantId { get; set; }
    public long TaskId { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int TotalTrialsCount { get; set; }
    public int CorrectTrialsCount { get; set; }
    public decimal AverageReactionTime { get; set; }
    public string DeviceCheckSnapshotJson { get; set; }
    public string QualityTelemetryJson { get; set; }
    public List<XyTrainingTrialInput> Trials { get; set; } = new();
}

public class XyTrainingTrialInput
{
    public long? TaskId { get; set; }
    public int TrialIndex { get; set; }
    public string TrialType { get; set; }
    public long? StimulusId { get; set; }
    public string DifficultyLevel { get; set; }
    public string StimulusType { get; set; }
    public string StimulusContent { get; set; }
    public string StimulusPayloadJson { get; set; }
    public double ScheduledShowTime { get; set; }
    public double ActualShowTime { get; set; }
    public double TimingErrorMs { get; set; }
    public double ResponseTime { get; set; }
    public double ReactionTimeMs { get; set; }
    public string KeyPressed { get; set; }
    public bool IsCorrect { get; set; }
    public bool IsTimeout { get; set; }
    public bool IsFocusLost { get; set; }
    public bool IsVisibilityHidden { get; set; }
    public bool IsFullscreenExit { get; set; }
    public bool IsLongFrame { get; set; }
    public bool IsValidTrial { get; set; } = true;
    public string InvalidReason { get; set; }
}

public class XyScaleSubmitInput
{
    [Required]
    public long ScaleId { get; set; }

    public XyScaleTimePointEnum TimePoint { get; set; }
    public List<XyScaleAnswerInput> Answers { get; set; } = new();
}

public class XyScaleAnswerInput
{
    public long QuestionId { get; set; }
    public long? OptionId { get; set; }
    public decimal Score { get; set; }
}

public class XyResearchParticipantOutput
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string ParticipantNo { get; set; }
    public long ProjectId { get; set; }
    public long SchoolId { get; set; }
    public long ClassId { get; set; }
    public string GradeName { get; set; }
    public string Gender { get; set; }
    public string AgeRange { get; set; }
    public bool IsMinor { get; set; }
    public XyConsentStatusEnum ConsentStatus { get; set; }
    public XyConsentStatusEnum GuardianConsentStatus { get; set; }
    public long? RctGroupId { get; set; }
    public string RctGroupCode { get; set; }
    public string RctBlindLabel { get; set; }
    public XyRiskLevelEnum RiskLevel { get; set; }
    public XyParticipantStatusEnum Status { get; set; }
    public bool IsMasked { get; set; }
}

public class XyResearchTrainingSessionOutput
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public long ProjectId { get; set; }
    public long TaskId { get; set; }
    public XyTaskTypeEnum TaskType { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int TotalTrialsCount { get; set; }
    public int CorrectTrialsCount { get; set; }
    public decimal AverageReactionTime { get; set; }
    public string DeviceCheckSnapshotJson { get; set; }
    public string QualityTelemetryJson { get; set; }
    public XySessionStatusEnum Status { get; set; }
    public bool IsMasked { get; set; }
}

public class XyResearchTrialOutput
{
    public long Id { get; set; }
    public long SessionId { get; set; }
    public long ParticipantId { get; set; }
    public long TaskId { get; set; }
    public int TrialIndex { get; set; }
    public string TrialType { get; set; }
    public long? StimulusId { get; set; }
    public string DifficultyLevel { get; set; }
    public string StimulusType { get; set; }
    public string StimulusContent { get; set; }
    public string StimulusPayloadJson { get; set; }
    public double ScheduledShowTime { get; set; }
    public double ActualShowTime { get; set; }
    public double TimingErrorMs { get; set; }
    public double ResponseTime { get; set; }
    public double ReactionTimeMs { get; set; }
    public string KeyPressed { get; set; }
    public bool IsCorrect { get; set; }
    public bool IsTimeout { get; set; }
    public bool IsFocusLost { get; set; }
    public bool IsVisibilityHidden { get; set; }
    public bool IsFullscreenExit { get; set; }
    public bool IsLongFrame { get; set; }
    public bool IsValidTrial { get; set; }
    public string InvalidReason { get; set; }
    public bool IsMasked { get; set; }
}

public class XyResearchScaleResponseOutput
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public long ScaleId { get; set; }
    public XyScaleTimePointEnum TimePoint { get; set; }
    public decimal TotalScore { get; set; }
    public string Feedback { get; set; }
    public DateTime SubmittedTime { get; set; }
    public bool IsMasked { get; set; }
}

public class XyResearchScaleAnswerOutput
{
    public long Id { get; set; }
    public long ResponseId { get; set; }
    public long QuestionId { get; set; }
    public long? OptionId { get; set; }
    public decimal Score { get; set; }
}

public class XyComplianceDataRequestOutput
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public XyDataRequestTypeEnum RequestType { get; set; }
    public string Reason { get; set; }
    public XyReviewStatusEnum Status { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyComplianceExportJobOutput
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public string DatasetType { get; set; }
    public string ApplyReason { get; set; }
    public XyReviewStatusEnum Status { get; set; }
    public DateTime? ExpireTime { get; set; }
    public string FileUrl { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyComplianceDownloadLogOutput
{
    public long Id { get; set; }
    public long ExportJobId { get; set; }
    public long DownloadUserId { get; set; }
    public DateTime DownloadTime { get; set; }
    public string IpAddress { get; set; }
}

public class XyComplianceAuditEventOutput
{
    public long Id { get; set; }
    public long? UserId { get; set; }
    public long? ParticipantId { get; set; }
    public long? ProjectId { get; set; }
    public string Action { get; set; }
    public string Summary { get; set; }
    public string PayloadSummary { get; set; }
    public DateTime EventTime { get; set; }
}

public class XyComplianceConsentRecordOutput
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public long TemplateId { get; set; }
    public string TemplateVersion { get; set; }
    public XyConsentStatusEnum Status { get; set; }
    public DateTime SignedTime { get; set; }
    public string SignatureHash { get; set; }
}

public class XyComplianceGuardianConsentOutput
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public string GuardianName { get; set; }
    public long? FileId { get; set; }
    public XyConsentStatusEnum Status { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyComplianceRiskAuditOutput
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public XyRiskLevelEnum RiskLevel { get; set; }
    public string TriggerReason { get; set; }
    public XyReviewStatusEnum Status { get; set; }
    public DateTime TriggerTime { get; set; }
    public DateTime? ProcessedTime { get; set; }
}

public class XyComplianceDataLockOutput
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public string LockVersion { get; set; }
    public string HashSha256 { get; set; }
    public string LockReason { get; set; }
    public bool IsLocked { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyDataRequestInput
{
    [Required]
    public XyDataRequestTypeEnum RequestType { get; set; }

    [Required, MaxLength(512)]
    public string Reason { get; set; }
}

public class XyRiskHandleInput
{
    [Required]
    public long AlertId { get; set; }

    public int FollowupMethod { get; set; }

    [Required, MaxLength(2000)]
    public string InterviewSummary { get; set; }

    public bool IsReferralTriggered { get; set; }
    public string ReferralTo { get; set; }
    public int RecheckDays { get; set; } = 7;
}

public class XyRctRandomizeInput
{
    [Required]
    public long ProjectId { get; set; }

    [Required, MaxLength(64)]
    public string RandomSeed { get; set; }

    /// <summary>分层变量字段名列表，如 ["gender","ageRange"]；为空则简单随机</summary>
    public List<string> StratifyVariables { get; set; } = new();
}

public class XyRctGroupInput
{
    public long Id { get; set; }

    [Required]
    public long ProjectId { get; set; }

    [Required, MaxLength(32)]
    public string GroupCode { get; set; }

    [Required, MaxLength(32)]
    public string BlindLabel { get; set; }

    [Range(1, 100)]
    public int Ratio { get; set; } = 1;
}

public class XyRctGroupOutput
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public string GroupCode { get; set; }
    public string BlindLabel { get; set; }
    public int Ratio { get; set; }
    public bool IsLocked { get; set; }
    public int AssignedCount { get; set; }
}

public class XyRctRandomizationOutput
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public long GroupId { get; set; }
    public string GroupCode { get; set; }
    public string BlindLabel { get; set; }
    public string RandomSeed { get; set; }
    public string StratifyJson { get; set; }
    public DateTime CreateTime { get; set; }
    public bool IsMasked { get; set; }
}

public class XyRctBalanceGroupOutput
{
    public long GroupId { get; set; }
    public string GroupCode { get; set; }
    public string BlindLabel { get; set; }
    public int Ratio { get; set; }
    public int AssignedCount { get; set; }
    public decimal AssignedRate { get; set; }
}

public class XyRctBalanceReportOutput
{
    public long ProjectId { get; set; }
    public int TotalParticipants { get; set; }
    public int AssignedParticipants { get; set; }
    public int UnassignedParticipants { get; set; }
    public string LastRandomSeed { get; set; }
    public DateTime? LastRandomizedTime { get; set; }
    public List<XyRctBalanceGroupOutput> Groups { get; set; } = new();
}

public class XyDataLockInput
{
    [Required]
    public long ProjectId { get; set; }

    [Required, MaxLength(512)]
    public string LockReason { get; set; }
}

public class XyDataUnlockInput : XyIdInput
{
    [Required, MaxLength(512)]
    public string Remark { get; set; }
}

public class XyExportApplyInput
{
    [Required]
    public long ProjectId { get; set; }

    [Required, MaxLength(64)]
    public string DatasetType { get; set; }

    [Required, MaxLength(512)]
    public string ApplyReason { get; set; }
}

public class XyApproveInput : XyIdInput
{
    public bool Approved { get; set; } = true;

    [MaxLength(512)]
    public string Remark { get; set; }
}

// ============================================================
// 管理端 Output DTO
// ============================================================

public class XyAdminSchoolOutput
{
    public long Id { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    public string ContactName { get; set; }
    public string ContactPhone { get; set; }
    public string Remark { get; set; }
    /// <summary>该学校下班级数量</summary>
    public int ClassCount { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyAdminClassOutput
{
    public long Id { get; set; }
    public long SchoolId { get; set; }
    public long? GradeId { get; set; }
    public string Name { get; set; }
    public long? TeacherUserId { get; set; }
    public string TeacherName { get; set; }
    public long? AdvisorUserId { get; set; }
    public string AdvisorName { get; set; }
    /// <summary>该班级下学生/被试数量</summary>
    public int ParticipantCount { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyAdminTaskOutput
{
    public long Id { get; set; }
    public string Name { get; set; }
    public XyTaskTypeEnum TaskType { get; set; }
    public string Version { get; set; }
    public bool IsEnabled { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyAdminScaleOutput
{
    public long Id { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    public string Version { get; set; }
    public bool IsEnabled { get; set; }
    /// <summary>量表题目数量</summary>
    public int QuestionCount { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyAdminConsentTemplateOutput
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Version { get; set; }
    /// <summary>正文截取摘要，最多 200 字符</summary>
    public string ContentSummary { get; set; }
    public bool IsEnabled { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyAdminGuardianConsentOutput
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    /// <summary>脱敏后的监护人姓名</summary>
    public string GuardianName { get; set; }
    public long? FileId { get; set; }
    public XyConsentStatusEnum Status { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyAdminStimulusOutput
{
    public long Id { get; set; }
    public long TaskId { get; set; }
    public string MaterialType { get; set; }
    public string Content { get; set; }
    public string Valence { get; set; }
    public bool IsEnabled { get; set; }
}

public class XyAdminRiskRuleOutput
{
    public long Id { get; set; }
    public string Name { get; set; }
    public XyRiskLevelEnum RiskLevel { get; set; }
    public bool IsEnabled { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyAdminAuditEventOutput
{
    public long Id { get; set; }
    public long? UserId { get; set; }
    public long? ParticipantId { get; set; }
    public long? ProjectId { get; set; }
    public string Action { get; set; }
    public string Summary { get; set; }
    /// <summary>载荷 JSON 摘要，最多 64 字符</summary>
    public string PayloadSummary { get; set; }
    public DateTime EventTime { get; set; }
}

// ============================================================
// 教师端 Output DTO
// ============================================================

public class XyTeacherRiskListOutput
{
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public XyRiskLevelEnum RiskLevel { get; set; }
    public XyParticipantStatusEnum Status { get; set; }
    /// <summary>非诊断化建议行动</summary>
    public string SuggestedAction { get; set; }
    public int FinishedSessionCount { get; set; }
    /// <summary>最后训练日期</summary>
    public DateTime? LastTrainingDate { get; set; }
}

public class XyTeacherParticipantSummaryOutput
{
    public long Id { get; set; }
    public string ParticipantNo { get; set; }
    public XyRiskLevelEnum RiskLevel { get; set; }
    public XyParticipantStatusEnum Status { get; set; }
    public int FinishedSessions { get; set; }
}

public class XyTeacherAttentionListOutput
{
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public XyRiskLevelEnum RiskLevel { get; set; }
    /// <summary>关注原因：风险等级高、连续未训练等</summary>
    public string AttentionReason { get; set; }
    public int InactiveDays { get; set; }
    public DateTime? LastTrainingDate { get; set; }
}

public class XyTeacherClassTrainingTrendOutput
{
    public long ClassId { get; set; }
    public int TotalParticipants { get; set; }
    public List<XyTeacherDailyTrainingStat> DailyStats { get; set; } = new();
}

public class XyTeacherDailyTrainingStat
{
    public DateTime Date { get; set; }
    public int TrainedCount { get; set; }
    public int TotalCount { get; set; }
    public decimal CompletionRate { get; set; }
}

public class XyTeacherWeeklyReportOutput
{
    public DateTime WeekStart { get; set; }
    public DateTime WeekEnd { get; set; }
    public int TotalParticipants { get; set; }
    public int TrainedParticipants { get; set; }
    public decimal TrainingCompletionRate { get; set; }
    public int RiskHandledCount { get; set; }
    public int ReferralCount { get; set; }
    public int PendingRiskCount { get; set; }
    public string Suggestion { get; set; }
}

public class XyTeacherDashboardOutput
{
    public int SchoolParticipants { get; set; }
    public int ClassParticipants { get; set; }
    public decimal WeeklyActiveRate { get; set; }
    public decimal AverageCompletionRate { get; set; }
    public int AttentionCount { get; set; }
    public int InactiveCount { get; set; }
    public decimal WeeklyScaleCompletionRate { get; set; }
    public int PendingRisk { get; set; }
}

public class XyTeacherReferralOutput
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public long? AlertId { get; set; }
    public string ReferralTo { get; set; }
    public string Remark { get; set; }
    public DateTime CreateTime { get; set; }
}

public class XyTeacherRecheckReminderOutput
{
    public long FollowupId { get; set; }
    public long ParticipantId { get; set; }
    public string ParticipantNo { get; set; }
    public long AlertId { get; set; }
    public XyRiskLevelEnum RiskLevel { get; set; }
    public DateTime RecheckTime { get; set; }
    public bool IsOverdue { get; set; }
    public int OverdueDays { get; set; }
    public string SuggestedAction { get; set; }
}

public class AddXyReferralInput
{
    [Required]
    public long ParticipantId { get; set; }

    public long? AlertId { get; set; }

    [Required, MaxLength(128)]
    public string ReferralTo { get; set; }

    [Required, MaxLength(512)]
    public string Remark { get; set; }
}

// ============================================================
// 学生端 Output DTO
// ============================================================

public class XyClientConsentOutput
{
    public long TemplateId { get; set; }
    public string Title { get; set; }
    public string Version { get; set; }
    public string Content { get; set; }
    public bool IsEnabled { get; set; }
}

public class XyClientScaleTodoOutput
{
    public long ScaleId { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    /// <summary>题目数量，便于前端显示预计时间</summary>
    public int QuestionCount { get; set; }
}

/// <summary>学生端量表详情输出，包含题目和选项</summary>
public class XyClientScaleDetailOutput
{
    public long ScaleId { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    public string Version { get; set; }
    /// <summary>非诊断化引导语</summary>
    public string Instruction { get; set; }
    public List<XyClientScaleQuestionOutput> Questions { get; set; } = new();
}

public class XyClientScaleQuestionOutput
{
    public long QuestionId { get; set; }
    public int SortNo { get; set; }
    public string QuestionText { get; set; }
    public string Dimension { get; set; }
    public List<XyClientScaleOptionOutput> Options { get; set; } = new();
}

public class XyClientScaleOptionOutput
{
    public long OptionId { get; set; }
    public string OptionText { get; set; }
    public decimal Score { get; set; }
    public int SortNo { get; set; }
}

/// <summary>下载日志写入输入</summary>
public class XyLogDownloadInput
{
    [Required]
    public long ExportJobId { get; set; }
}

public class XyResearchDataIntegrityOutput
{
    public long ProjectId { get; set; }
    public int ParticipantCount { get; set; }
    public int ConsentCompletedCount { get; set; }
    public int GuardianRequiredCount { get; set; }
    public int GuardianCompletedCount { get; set; }
    public int RctAssignedCount { get; set; }
    public int TrainingFinishedParticipants { get; set; }
    public int FinishedSessionCount { get; set; }
    public int UploadedSessionCount { get; set; }
    public int TrialCount { get; set; }
    public int ValidTrialCount { get; set; }
    public int ScaleResponseCount { get; set; }
    public int T0CompletedCount { get; set; }
    public int T1CompletedCount { get; set; }
    public int T2CompletedCount { get; set; }
    public int T3CompletedCount { get; set; }
    public int MissingBaselineCount { get; set; }
    public decimal DataCompletenessRate { get; set; }
    public bool IsLockReady { get; set; }
    public List<string> Issues { get; set; } = new();
}
#endif
