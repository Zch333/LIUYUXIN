using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 被试状态流转领域函数单元测试。
/// 验证合法/非法状态转换、知情同意签署后状态推进、基线完成后状态推进。
/// </summary>
public class XyParticipantStateMachineTests
{
    [Fact]
    public void CanTransition_PendingLogin_To_PendingConsent_IsValid()
    {
        Assert.True(XyParticipantStateMachine.CanTransition(
            XyParticipantStatusEnum.PendingLogin, XyParticipantStatusEnum.PendingConsent));
    }

    [Fact]
    public void CanTransition_PendingLogin_To_Training_IsInvalid()
    {
        Assert.False(XyParticipantStateMachine.CanTransition(
            XyParticipantStatusEnum.PendingLogin, XyParticipantStatusEnum.Training));
    }

    [Fact]
    public void CanTransition_PendingConsent_To_PendingBaseline_IsValid()
    {
        Assert.True(XyParticipantStateMachine.CanTransition(
            XyParticipantStatusEnum.PendingConsent, XyParticipantStatusEnum.PendingBaseline));
    }

    [Fact]
    public void CanTransition_PendingConsent_To_Withdrawn_IsValid()
    {
        Assert.True(XyParticipantStateMachine.CanTransition(
            XyParticipantStatusEnum.PendingConsent, XyParticipantStatusEnum.Withdrawn));
    }

    [Fact]
    public void CanTransition_Training_To_Paused_IsValid()
    {
        Assert.True(XyParticipantStateMachine.CanTransition(
            XyParticipantStatusEnum.Training, XyParticipantStatusEnum.Paused));
    }

    [Fact]
    public void CanTransition_Training_To_Completed_IsValid()
    {
        Assert.True(XyParticipantStateMachine.CanTransition(
            XyParticipantStatusEnum.Training, XyParticipantStatusEnum.Completed));
    }

    [Fact]
    public void CanTransition_Completed_To_Training_IsInvalid()
    {
        Assert.False(XyParticipantStateMachine.CanTransition(
            XyParticipantStatusEnum.Completed, XyParticipantStatusEnum.Training));
    }

    [Fact]
    public void CanTransition_Withdrawn_To_Training_IsInvalid()
    {
        Assert.False(XyParticipantStateMachine.CanTransition(
            XyParticipantStatusEnum.Withdrawn, XyParticipantStatusEnum.Training));
    }

    [Fact]
    public void CanTransition_Frozen_To_PendingLogin_IsValid()
    {
        Assert.True(XyParticipantStateMachine.CanTransition(
            XyParticipantStatusEnum.Frozen, XyParticipantStatusEnum.PendingLogin));
    }

    [Fact]
    public void Transition_ValidTransition_ReturnsTarget()
    {
        var result = XyParticipantStateMachine.Transition(
            XyParticipantStatusEnum.PendingConsent, XyParticipantStatusEnum.PendingBaseline);
        Assert.Equal(XyParticipantStatusEnum.PendingBaseline, result);
    }

    [Fact]
    public void Transition_InvalidTransition_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            XyParticipantStateMachine.Transition(
                XyParticipantStatusEnum.PendingLogin, XyParticipantStatusEnum.Training));
    }

    [Fact]
    public void OnConsentSigned_PendingConsent_ReturnsPendingBaseline()
    {
        var result = XyParticipantStateMachine.OnConsentSigned(XyParticipantStatusEnum.PendingConsent);
        Assert.Equal(XyParticipantStatusEnum.PendingBaseline, result);
    }

    [Fact]
    public void OnConsentSigned_Training_ReturnsTraining()
    {
        var result = XyParticipantStateMachine.OnConsentSigned(XyParticipantStatusEnum.Training);
        Assert.Equal(XyParticipantStatusEnum.Training, result);
    }

    [Fact]
    public void OnBaselineCompleted_PendingBaseline_ReturnsTraining()
    {
        var result = XyParticipantStateMachine.OnBaselineCompleted(XyParticipantStatusEnum.PendingBaseline);
        Assert.Equal(XyParticipantStatusEnum.Training, result);
    }

    [Fact]
    public void OnBaselineCompleted_Training_ReturnsTraining()
    {
        var result = XyParticipantStateMachine.OnBaselineCompleted(XyParticipantStatusEnum.Training);
        Assert.Equal(XyParticipantStatusEnum.Training, result);
    }
}

/// <summary>
/// 知情同意门控领域函数单元测试。
/// 验证未成年人/成年人门控逻辑、八态门控步骤解析。
/// </summary>
public class XyConsentGatingTests
{
    [Fact]
    public void IsConsentPassed_AdultSigned_ReturnsTrue()
    {
        Assert.True(XyConsentGating.IsConsentPassed(
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Unsigned, isMinor: false));
    }

    [Fact]
    public void IsConsentPassed_AdultNotSigned_ReturnsFalse()
    {
        Assert.False(XyConsentGating.IsConsentPassed(
            XyConsentStatusEnum.Unsigned, XyConsentStatusEnum.Unsigned, isMinor: false));
    }

    [Fact]
    public void IsConsentPassed_MinorSigned_GuardianSigned_ReturnsTrue()
    {
        Assert.True(XyConsentGating.IsConsentPassed(
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Signed, isMinor: true));
    }

    [Fact]
    public void IsConsentPassed_MinorSigned_GuardianNotSigned_ReturnsFalse()
    {
        Assert.False(XyConsentGating.IsConsentPassed(
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Unsigned, isMinor: true));
    }

    [Fact]
    public void IsConsentPassed_OfflineGuardianConfirmed_ReturnsTrue()
    {
        Assert.True(XyConsentGating.IsConsentPassed(
            XyConsentStatusEnum.OfflineGuardianConfirmed, XyConsentStatusEnum.OfflineGuardianConfirmed, isMinor: true));
    }

    [Fact]
    public void ResolveGatingStep_Completed_ReturnsFinished()
    {
        var step = XyConsentGating.ResolveGatingStep(
            XyParticipantStatusEnum.Completed,
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Signed,
            isMinor: false, XyRiskLevelEnum.Green,
            deviceChecked: true, hasT0ScaleTodo: false, todayTrainingFinished: true);
        Assert.Equal("finished", step);
    }

    [Fact]
    public void ResolveGatingStep_Withdrawn_ReturnsFinished()
    {
        var step = XyConsentGating.ResolveGatingStep(
            XyParticipantStatusEnum.Withdrawn,
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Signed,
            isMinor: false, XyRiskLevelEnum.Green,
            deviceChecked: true, hasT0ScaleTodo: false, todayTrainingFinished: false);
        Assert.Equal("finished", step);
    }

    [Fact]
    public void ResolveGatingStep_NotSigned_ReturnsConsent()
    {
        var step = XyConsentGating.ResolveGatingStep(
            XyParticipantStatusEnum.PendingConsent,
            XyConsentStatusEnum.Unsigned, XyConsentStatusEnum.Unsigned,
            isMinor: false, XyRiskLevelEnum.Green,
            deviceChecked: false, hasT0ScaleTodo: true, todayTrainingFinished: false);
        Assert.Equal("consent", step);
    }

    [Fact]
    public void ResolveGatingStep_MinorGuardianNotSigned_ReturnsGuardian()
    {
        var step = XyConsentGating.ResolveGatingStep(
            XyParticipantStatusEnum.PendingConsent,
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Unsigned,
            isMinor: true, XyRiskLevelEnum.Green,
            deviceChecked: false, hasT0ScaleTodo: true, todayTrainingFinished: false);
        Assert.Equal("guardian", step);
    }

    [Fact]
    public void ResolveGatingStep_OrangeRisk_ReturnsRiskRest()
    {
        var step = XyConsentGating.ResolveGatingStep(
            XyParticipantStatusEnum.Training,
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Signed,
            isMinor: false, XyRiskLevelEnum.Orange,
            deviceChecked: true, hasT0ScaleTodo: false, todayTrainingFinished: false);
        Assert.Equal("risk_rest", step);
    }

    [Fact]
    public void ResolveGatingStep_RedRisk_ReturnsRiskRest()
    {
        var step = XyConsentGating.ResolveGatingStep(
            XyParticipantStatusEnum.Training,
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Signed,
            isMinor: false, XyRiskLevelEnum.Red,
            deviceChecked: true, hasT0ScaleTodo: false, todayTrainingFinished: false);
        Assert.Equal("risk_rest", step);
    }

    [Fact]
    public void ResolveGatingStep_DeviceNotChecked_ReturnsDeviceCheck()
    {
        var step = XyConsentGating.ResolveGatingStep(
            XyParticipantStatusEnum.Training,
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Signed,
            isMinor: false, XyRiskLevelEnum.Green,
            deviceChecked: false, hasT0ScaleTodo: false, todayTrainingFinished: false);
        Assert.Equal("device_check", step);
    }

    [Fact]
    public void ResolveGatingStep_HasT0Todo_ReturnsBaseline()
    {
        var step = XyConsentGating.ResolveGatingStep(
            XyParticipantStatusEnum.PendingBaseline,
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Signed,
            isMinor: false, XyRiskLevelEnum.Green,
            deviceChecked: true, hasT0ScaleTodo: true, todayTrainingFinished: false);
        Assert.Equal("baseline", step);
    }

    [Fact]
    public void ResolveGatingStep_TrainingNotFinished_ReturnsTraining()
    {
        var step = XyConsentGating.ResolveGatingStep(
            XyParticipantStatusEnum.Training,
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Signed,
            isMinor: false, XyRiskLevelEnum.Green,
            deviceChecked: true, hasT0ScaleTodo: false, todayTrainingFinished: false);
        Assert.Equal("training", step);
    }

    [Fact]
    public void ResolveGatingStep_TrainingFinished_ReturnsCompleted()
    {
        var step = XyConsentGating.ResolveGatingStep(
            XyParticipantStatusEnum.Training,
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Signed,
            isMinor: false, XyRiskLevelEnum.Green,
            deviceChecked: true, hasT0ScaleTodo: false, todayTrainingFinished: true);
        Assert.Equal("completed", step);
    }

    [Fact]
    public void ResolveGatingStep_YellowRisk_DoesNotReturnRiskRest()
    {
        var step = XyConsentGating.ResolveGatingStep(
            XyParticipantStatusEnum.Training,
            XyConsentStatusEnum.Signed, XyConsentStatusEnum.Signed,
            isMinor: false, XyRiskLevelEnum.Yellow,
            deviceChecked: true, hasT0ScaleTodo: false, todayTrainingFinished: false);
        Assert.Equal("training", step);
    }
}

/// <summary>
/// Trial 有效性判定领域函数单元测试。
/// 验证超时、反应时过快/过慢、切屏、失焦、退出全屏、长帧等质控规则。
/// </summary>
public class XyTrialValidityTests
{
    [Fact]
    public void Evaluate_NormalTrial_ReturnsValid()
    {
        var (isValid, reason) = XyTrialValidity.Evaluate(
            reactionTimeMs: 500, isTimeout: false, isFocusLost: false,
            isVisibilityHidden: false, isFullscreenExit: false, isLongFrame: false);
        Assert.True(isValid);
        Assert.Equal(string.Empty, reason);
    }

    [Fact]
    public void Evaluate_Timeout_ReturnsInvalid()
    {
        var (isValid, reason) = XyTrialValidity.Evaluate(
            reactionTimeMs: 0, isTimeout: true, isFocusLost: false,
            isVisibilityHidden: false, isFullscreenExit: false, isLongFrame: false);
        Assert.False(isValid);
        Assert.Equal("TimeoutNoResponse", reason);
    }

    [Fact]
    public void Evaluate_TooFast_ReturnsInvalid()
    {
        var (isValid, reason) = XyTrialValidity.Evaluate(
            reactionTimeMs: 50, isTimeout: false, isFocusLost: false,
            isVisibilityHidden: false, isFullscreenExit: false, isLongFrame: false);
        Assert.False(isValid);
        Assert.Equal("ReactionTimeTooFast", reason);
    }

    [Fact]
    public void Evaluate_TooSlow_ReturnsInvalid()
    {
        var (isValid, reason) = XyTrialValidity.Evaluate(
            reactionTimeMs: 3500, isTimeout: false, isFocusLost: false,
            isVisibilityHidden: false, isFullscreenExit: false, isLongFrame: false);
        Assert.False(isValid);
        Assert.Equal("ReactionTimeTooSlow", reason);
    }

    [Fact]
    public void Evaluate_VisibilityHidden_ReturnsInvalid()
    {
        var (isValid, reason) = XyTrialValidity.Evaluate(
            reactionTimeMs: 500, isTimeout: false, isFocusLost: false,
            isVisibilityHidden: true, isFullscreenExit: false, isLongFrame: false);
        Assert.False(isValid);
        Assert.Equal("VisibilityHidden", reason);
    }

    [Fact]
    public void Evaluate_FullscreenExit_ReturnsInvalid()
    {
        var (isValid, reason) = XyTrialValidity.Evaluate(
            reactionTimeMs: 500, isTimeout: false, isFocusLost: false,
            isVisibilityHidden: false, isFullscreenExit: true, isLongFrame: false);
        Assert.False(isValid);
        Assert.Equal("FullscreenExit", reason);
    }

    [Fact]
    public void Evaluate_FocusLost_ReturnsInvalid()
    {
        var (isValid, reason) = XyTrialValidity.Evaluate(
            reactionTimeMs: 500, isTimeout: false, isFocusLost: true,
            isVisibilityHidden: false, isFullscreenExit: false, isLongFrame: false);
        Assert.False(isValid);
        Assert.Equal("FocusLost", reason);
    }

    [Fact]
    public void Evaluate_LongFrame_ReturnsInvalid()
    {
        var (isValid, reason) = XyTrialValidity.Evaluate(
            reactionTimeMs: 500, isTimeout: false, isFocusLost: false,
            isVisibilityHidden: false, isFullscreenExit: false, isLongFrame: true);
        Assert.False(isValid);
        Assert.Equal("LongFrame", reason);
    }

    [Fact]
    public void Evaluate_BoundaryMinReactionTime_ReturnsValid()
    {
        var (isValid, _) = XyTrialValidity.Evaluate(
            reactionTimeMs: XyTrialValidity.MinValidReactionTimeMs, isTimeout: false,
            isFocusLost: false, isVisibilityHidden: false, isFullscreenExit: false, isLongFrame: false);
        Assert.True(isValid);
    }

    [Fact]
    public void Evaluate_BoundaryMaxReactionTime_ReturnsValid()
    {
        var (isValid, _) = XyTrialValidity.Evaluate(
            reactionTimeMs: XyTrialValidity.MaxValidReactionTimeMs, isTimeout: false,
            isFocusLost: false, isVisibilityHidden: false, isFullscreenExit: false, isLongFrame: false);
        Assert.True(isValid);
    }

    [Fact]
    public void DetectSuspiciousPattern_ConsecutiveIdentical_ReturnsSuspicious()
    {
        var rts = new List<double> { 500, 500, 500, 500, 500 };
        var (isSuspicious, reason) = XyTrialValidity.DetectSuspiciousPattern(rts);
        Assert.True(isSuspicious);
        Assert.Equal("ConsecutiveIdenticalReactionTime", reason);
    }

    [Fact]
    public void DetectSuspiciousPattern_TooManyFast_ReturnsSuspicious()
    {
        var rts = new List<double> { 50, 80, 90, 500, 600, 70, 85, 95, 100, 110 };
        var (isSuspicious, reason) = XyTrialValidity.DetectSuspiciousPattern(rts);
        Assert.True(isSuspicious);
        Assert.Equal("TooManyFastTrials", reason);
    }

    [Fact]
    public void DetectSuspiciousPattern_Normal_ReturnsNotSuspicious()
    {
        var rts = new List<double> { 450, 520, 480, 510, 530, 490, 500, 515 };
        var (isSuspicious, reason) = XyTrialValidity.DetectSuspiciousPattern(rts);
        Assert.False(isSuspicious);
        Assert.Equal(string.Empty, reason);
    }

    [Fact]
    public void DetectSuspiciousPattern_TooFewTrials_ReturnsNotSuspicious()
    {
        var rts = new List<double> { 500, 500 };
        var (isSuspicious, _) = XyTrialValidity.DetectSuspiciousPattern(rts);
        Assert.False(isSuspicious);
    }
}

/// <summary>
/// 风险等级评估领域函数单元测试。
/// 验证阈值分级、连续上升趋势升级、情绪日志风险词升级、建议文案。
/// </summary>
public class XyRiskAssessmentTests
{
    [Fact]
    public void AssessByScore_BelowYellow_ReturnsGreen()
    {
        Assert.Equal(XyRiskLevelEnum.Green,
            XyRiskAssessment.AssessByScore(5m, 10m, 15m, 20m));
    }

    [Fact]
    public void AssessByScore_AtYellow_ReturnsYellow()
    {
        Assert.Equal(XyRiskLevelEnum.Yellow,
            XyRiskAssessment.AssessByScore(10m, 10m, 15m, 20m));
    }

    [Fact]
    public void AssessByScore_AtOrange_ReturnsOrange()
    {
        Assert.Equal(XyRiskLevelEnum.Orange,
            XyRiskAssessment.AssessByScore(15m, 10m, 15m, 20m));
    }

    [Fact]
    public void AssessByScore_AtRed_ReturnsRed()
    {
        Assert.Equal(XyRiskLevelEnum.Red,
            XyRiskAssessment.AssessByScore(20m, 10m, 15m, 20m));
    }

    [Fact]
    public void AssessByScore_AboveRed_ReturnsRed()
    {
        Assert.Equal(XyRiskLevelEnum.Red,
            XyRiskAssessment.AssessByScore(25m, 10m, 15m, 20m));
    }

    [Fact]
    public void AdjustForUpwardTrend_ThreeIncreasing_ReturnsUpgraded()
    {
        var scores = new List<decimal> { 10m, 12m, 15m };
        var result = XyRiskAssessment.AdjustForUpwardTrend(scores, XyRiskLevelEnum.Green);
        Assert.Equal(XyRiskLevelEnum.Yellow, result);
    }

    [Fact]
    public void AdjustForUpwardTrend_NotIncreasing_ReturnsSame()
    {
        var scores = new List<decimal> { 10m, 8m, 15m };
        var result = XyRiskAssessment.AdjustForUpwardTrend(scores, XyRiskLevelEnum.Green);
        Assert.Equal(XyRiskLevelEnum.Green, result);
    }

    [Fact]
    public void AdjustForUpwardTrend_TooFewScores_ReturnsSame()
    {
        var scores = new List<decimal> { 10m, 12m };
        var result = XyRiskAssessment.AdjustForUpwardTrend(scores, XyRiskLevelEnum.Green);
        Assert.Equal(XyRiskLevelEnum.Green, result);
    }

    [Fact]
    public void AdjustForUpwardTrend_AlreadyRed_ReturnsRed()
    {
        var scores = new List<decimal> { 10m, 12m, 15m };
        var result = XyRiskAssessment.AdjustForUpwardTrend(scores, XyRiskLevelEnum.Red);
        Assert.Equal(XyRiskLevelEnum.Red, result);
    }

    [Fact]
    public void AdjustForEmotionLog_HasKeyword_BelowYellow_ReturnsYellow()
    {
        var result = XyRiskAssessment.AdjustForEmotionLog(true, XyRiskLevelEnum.Green);
        Assert.Equal(XyRiskLevelEnum.Yellow, result);
    }

    [Fact]
    public void AdjustForEmotionLog_HasKeyword_AlreadyYellow_ReturnsYellow()
    {
        var result = XyRiskAssessment.AdjustForEmotionLog(true, XyRiskLevelEnum.Yellow);
        Assert.Equal(XyRiskLevelEnum.Yellow, result);
    }

    [Fact]
    public void AdjustForEmotionLog_NoKeyword_ReturnsSame()
    {
        var result = XyRiskAssessment.AdjustForEmotionLog(false, XyRiskLevelEnum.Green);
        Assert.Equal(XyRiskLevelEnum.Green, result);
    }

    [Fact]
    public void SuggestedAction_Green_ReturnsNormalMessage()
    {
        var msg = XyRiskAssessment.SuggestedAction(XyRiskLevelEnum.Green);
        Assert.Contains("正常关注", msg);
    }

    [Fact]
    public void SuggestedAction_Red_ReturnsCrisisMessage()
    {
        var msg = XyRiskAssessment.SuggestedAction(XyRiskLevelEnum.Red);
        Assert.Contains("危机流程", msg);
    }
}

/// <summary>
/// 通用哈希计算领域函数单元测试。
/// 验证 SHA256 哈希确定性和随机种子可复现性。
/// </summary>
public class XyHashTests
{
    [Fact]
    public void Sha256_SameInput_ReturnsSameHash()
    {
        var hash1 = XyHash.Sha256("test-input");
        var hash2 = XyHash.Sha256("test-input");
        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void Sha256_DifferentInput_ReturnsDifferentHash()
    {
        var hash1 = XyHash.Sha256("input-a");
        var hash2 = XyHash.Sha256("input-b");
        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void Sha256_ReturnsLowerCaseHex()
    {
        var hash = XyHash.Sha256("test");
        Assert.Equal(hash, hash.ToLowerInvariant());
        Assert.Equal(64, hash.Length);
    }

    [Fact]
    public void Sha256_KnownValue_ReturnsExpectedHash()
    {
        var hash = XyHash.Sha256("abc");
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", hash);
    }

    [Fact]
    public void DeterministicSeed_SameSeed_ReturnsSameInt()
    {
        var seed1 = XyHash.DeterministicSeed("random-seed-123");
        var seed2 = XyHash.DeterministicSeed("random-seed-123");
        Assert.Equal(seed1, seed2);
    }

    [Fact]
    public void DeterministicSeed_DifferentSeed_ReturnsDifferentInt()
    {
        var seed1 = XyHash.DeterministicSeed("seed-a");
        var seed2 = XyHash.DeterministicSeed("seed-b");
        Assert.NotEqual(seed1, seed2);
    }
}

/// <summary>
/// 数据锁库领域守卫单元测试。
/// 验证锁库后写入被禁止、未锁库时写入允许。
/// </summary>
public class XyDataLockGuardTests
{
    [Fact]
    public void IsWriteForbidden_HasActiveLock_ReturnsTrue()
    {
        Assert.True(XyDataLockGuard.IsWriteForbidden(true));
    }

    [Fact]
    public void IsWriteForbidden_NoActiveLock_ReturnsFalse()
    {
        Assert.False(XyDataLockGuard.IsWriteForbidden(false));
    }

    [Fact]
    public void DecideWriteAccess_NoActiveLock_AllowsWithoutAudit()
    {
        var decision = XyDataLockGuard.DecideWriteAccess(
            hasActiveLock: false,
            blockedDataDescription: "学生端训练数据不可修改",
            errorMessage: "项目已锁库");

        Assert.False(decision.IsWriteForbidden);
        Assert.Equal(string.Empty, decision.AuditAction);
        Assert.Equal(string.Empty, decision.AuditSummary);
        Assert.Equal(string.Empty, decision.ErrorMessage);
    }

    [Fact]
    public void DecideWriteAccess_HasActiveLock_ReturnsAuditAndError()
    {
        var decision = XyDataLockGuard.DecideWriteAccess(
            hasActiveLock: true,
            blockedDataDescription: "学生端训练 Session / Trial / 测评原始数据不可修改",
            errorMessage: "项目已锁库，原始训练和测评数据不可修改");

        Assert.True(decision.IsWriteForbidden);
        Assert.Equal(XyDataLockGuard.WriteBlockedAuditAction, decision.AuditAction);
        Assert.Equal("锁库后写入被拦截：学生端训练 Session / Trial / 测评原始数据不可修改", decision.AuditSummary);
        Assert.Equal("项目已锁库，原始训练和测评数据不可修改", decision.ErrorMessage);
    }

    [Fact]
    public void DecideWriteAccess_HasActiveLockWithBlankText_UsesSafeDefaults()
    {
        var decision = XyDataLockGuard.DecideWriteAccess(true, " ", " ");

        Assert.True(decision.IsWriteForbidden);
        Assert.Equal("锁库后写入被拦截：原始科研数据不可修改", decision.AuditSummary);
        Assert.Equal("项目已锁库，原始科研数据不可修改", decision.ErrorMessage);
    }
}

/// <summary>
/// 星尘积分策略领域函数单元测试。
/// 验证每日训练奖励、漏训衰减、每日上限和连续训练天数。
/// </summary>
public class XyStardustPolicyTests
{
    [Fact]
    public void DecideTrainingCompletionReward_FirstTraining_ReturnsBaseRewardWithoutDecay()
    {
        var decision = XyStardustPolicy.DecideTrainingCompletionReward(
            new DateOnly(2026, 6, 30),
            Array.Empty<DateOnly>(),
            pointsAwardedToday: 0,
            baseRewardPoints: 10,
            dailyLimit: 10,
            decayPerMissedDay: 2,
            maxDecayPoints: 10);

        Assert.Equal(10, decision.RewardPoints);
        Assert.Equal(0, decision.DecayPoints);
        Assert.Equal(0, decision.MissedDays);
        Assert.Equal(1, decision.StreakDays);
        Assert.Equal(10, decision.NetPoints);
    }

    [Fact]
    public void DecideTrainingCompletionReward_ConsecutiveDay_ReturnsRewardAndNoDecay()
    {
        var decision = XyStardustPolicy.DecideTrainingCompletionReward(
            new DateOnly(2026, 6, 30),
            new[] { new DateOnly(2026, 6, 28), new DateOnly(2026, 6, 29) },
            pointsAwardedToday: 0,
            baseRewardPoints: 10,
            dailyLimit: 10,
            decayPerMissedDay: 2,
            maxDecayPoints: 10);

        Assert.Equal(10, decision.RewardPoints);
        Assert.Equal(0, decision.DecayPoints);
        Assert.Equal(0, decision.MissedDays);
        Assert.Equal(3, decision.StreakDays);
    }

    [Fact]
    public void DecideTrainingCompletionReward_MissedDays_AppliesDecay()
    {
        var decision = XyStardustPolicy.DecideTrainingCompletionReward(
            new DateOnly(2026, 6, 30),
            new[] { new DateOnly(2026, 6, 26) },
            pointsAwardedToday: 0,
            baseRewardPoints: 10,
            dailyLimit: 10,
            decayPerMissedDay: 2,
            maxDecayPoints: 10);

        Assert.Equal(10, decision.RewardPoints);
        Assert.Equal(-6, decision.DecayPoints);
        Assert.Equal(3, decision.MissedDays);
        Assert.Equal(1, decision.StreakDays);
        Assert.Equal(4, decision.NetPoints);
    }

    [Fact]
    public void DecideTrainingCompletionReward_DecayIsCapped()
    {
        var decision = XyStardustPolicy.DecideTrainingCompletionReward(
            new DateOnly(2026, 6, 30),
            new[] { new DateOnly(2026, 6, 1) },
            pointsAwardedToday: 0,
            baseRewardPoints: 10,
            dailyLimit: 10,
            decayPerMissedDay: 2,
            maxDecayPoints: 10);

        Assert.Equal(-10, decision.DecayPoints);
        Assert.Equal(28, decision.MissedDays);
        Assert.Equal(0, decision.NetPoints);
    }

    [Fact]
    public void DecideTrainingCompletionReward_DailyLimitReached_ReturnsNoRewardOrDecay()
    {
        var decision = XyStardustPolicy.DecideTrainingCompletionReward(
            new DateOnly(2026, 6, 30),
            new[] { new DateOnly(2026, 6, 20) },
            pointsAwardedToday: 10,
            baseRewardPoints: 10,
            dailyLimit: 10,
            decayPerMissedDay: 2,
            maxDecayPoints: 10);

        Assert.Equal(0, decision.RewardPoints);
        Assert.Equal(0, decision.DecayPoints);
        Assert.Equal("今日训练星尘已达上限", decision.Summary);
    }

    [Fact]
    public void DecideTrainingCompletionReward_SecondRewardInSameDay_DoesNotRepeatDecay()
    {
        var decision = XyStardustPolicy.DecideTrainingCompletionReward(
            new DateOnly(2026, 6, 30),
            new[] { new DateOnly(2026, 6, 20) },
            pointsAwardedToday: 10,
            baseRewardPoints: 10,
            dailyLimit: 20,
            decayPerMissedDay: 2,
            maxDecayPoints: 10);

        Assert.Equal(10, decision.RewardPoints);
        Assert.Equal(0, decision.DecayPoints);
        Assert.Equal(9, decision.MissedDays);
    }

    [Fact]
    public void CountCurrentStreak_TodayFinished_ReturnsTrailingDays()
    {
        var streak = XyStardustPolicy.CountCurrentStreak(
            new[]
            {
                new DateOnly(2026, 6, 27),
                new DateOnly(2026, 6, 28),
                new DateOnly(2026, 6, 29),
                new DateOnly(2026, 6, 30),
            },
            new DateOnly(2026, 6, 30));

        Assert.Equal(4, streak);
    }

    [Fact]
    public void CountCurrentStreak_YesterdayFinished_KeepsCurrentStreak()
    {
        var streak = XyStardustPolicy.CountCurrentStreak(
            new[]
            {
                new DateOnly(2026, 6, 28),
                new DateOnly(2026, 6, 29),
            },
            new DateOnly(2026, 6, 30));

        Assert.Equal(2, streak);
    }
}

/// <summary>
/// RCT 分层随机领域函数单元测试。
/// 验证分桶逻辑、加权槽展开。
/// </summary>
public class XyStratifyTests
{
    [Fact]
    public void GroupByStrata_NoVariables_ReturnsSingleBucket()
    {
        var participants = new[] { new { Id = 1 }, new { Id = 2 }, new { Id = 3 } };
        var buckets = XyStratify.GroupByStrata(participants, Array.Empty<string>(), (_, _) => "");
        Assert.Single(buckets);
        Assert.Equal(3, buckets["{}"].Count);
    }

    [Fact]
    public void GroupByStrata_WithGender_SplitsCorrectly()
    {
        var participants = new[]
        {
            new { Id = 1, Gender = "M" },
            new { Id = 2, Gender = "F" },
            new { Id = 3, Gender = "M" },
        };
        var buckets = XyStratify.GroupByStrata(
            participants, new[] { "gender" }, (p, v) => v == "gender" ? p.Gender : "");
        Assert.Equal(2, buckets.Count);
        Assert.Equal(2, buckets["{\"gender\":\"M\"}"].Count);
        Assert.Single(buckets["{\"gender\":\"F\"}"]);
    }

    [Fact]
    public void GroupByStrata_MultipleVariables_CreatesCorrectKeys()
    {
        var participants = new[]
        {
            new { Id = 1, Gender = "M", Grade = "G7" },
            new { Id = 2, Gender = "F", Grade = "G7" },
            new { Id = 3, Gender = "M", Grade = "G8" },
        };
        var buckets = XyStratify.GroupByStrata(
            participants, new[] { "gender", "grade" },
            (p, v) => v == "gender" ? p.Gender : v == "grade" ? p.Grade : "");
        Assert.Equal(3, buckets.Count);
        Assert.Single(buckets["{\"gender\":\"M\",\"grade\":\"G7\"}"]);
        Assert.Single(buckets["{\"gender\":\"F\",\"grade\":\"G7\"}"]);
        Assert.Single(buckets["{\"gender\":\"M\",\"grade\":\"G8\"}"]);
    }

    [Fact]
    public void AllocatePermutedBlocks_FullBlocks_RespectRatioExactly()
    {
        // 比例 A:B = 1:2，9 人恰好 3 个完整区组 → 严格 3:6
        var allocation = XyStratify.AllocatePermutedBlocks(9, new[] { "A", "B", "B" }, new Random(42));
        Assert.Equal(9, allocation.Count);
        Assert.Equal(3, allocation.Count(g => g == "A"));
        Assert.Equal(6, allocation.Count(g => g == "B"));
        // 每个区组内部也严格满足比例
        for (var b = 0; b < 3; b++)
            Assert.Equal(1, allocation.Skip(b * 3).Take(3).Count(g => g == "A"));
    }

    [Fact]
    public void AllocatePermutedBlocks_SameSeed_IsReproducible()
    {
        var slots = new[] { 1, 2 };
        Assert.Equal(
            XyStratify.AllocatePermutedBlocks(25, slots, new Random(7)),
            XyStratify.AllocatePermutedBlocks(25, slots, new Random(7)));
    }

    [Fact]
    public void AllocatePermutedBlocks_SingletonStrata_DoNotAlwaysPickFirstGroup()
    {
        // 回归：旧实现按下标取模，所有单人分层桶都固定落入首组 A，造成系统性组间失衡。
        var firstGroupHits = Enumerable.Range(0, 200)
            .Count(seed => XyStratify.AllocatePermutedBlocks(1, new[] { "A", "B" }, new Random(seed))[0] == "A");
        Assert.InRange(firstGroupHits, 60, 140);
    }

    [Fact]
    public void AllocatePermutedBlocks_EdgeCases()
    {
        Assert.Empty(XyStratify.AllocatePermutedBlocks(0, Array.Empty<string>(), new Random(1)));
        Assert.Throws<ArgumentException>(() => XyStratify.AllocatePermutedBlocks(1, Array.Empty<string>(), new Random(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => XyStratify.AllocatePermutedBlocks(-1, new[] { "A" }, new Random(1)));
    }

    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(-5, -5, 1, 1)]
    [InlineData(3, 50, 3, 50)]
    [InlineData(2, 10_000_000, 2, XyPageInput.MaxPageSize)]
    public void XyPageInput_ClampsPageAndPageSize(int page, int pageSize, int expectedPage, int expectedSize)
    {
        var input = new XyPageInput { Page = page, PageSize = pageSize };
        Assert.Equal(expectedPage, input.Page);
        Assert.Equal(expectedSize, input.PageSize);
    }

    [Fact]
    public void WeightedSlots_Ratios123_ReturnsCorrectSlots()
    {
        var slots = XyStratify.WeightedSlots(new[] { 1, 2, 3 });
        Assert.Equal(6, slots.Count);
        Assert.Equal(1, slots.Count(s => s == 0));
        Assert.Equal(2, slots.Count(s => s == 1));
        Assert.Equal(3, slots.Count(s => s == 2));
        Assert.Contains(0, slots);
        Assert.Contains(1, slots);
        Assert.Contains(2, slots);
    }

    [Fact]
    public void WeightedSlots_Empty_ReturnsEmpty()
    {
        var slots = XyStratify.WeightedSlots(Array.Empty<int>());
        Assert.Empty(slots);
    }
}

/// <summary>
/// 风险规则策略引擎单元测试。
/// 验证旧格式解析、新格式解析、条件匹配逻辑。
/// </summary>
public class XyRiskRuleEngineTests
{
    [Fact]
    public void ParseRuleJson_OldFormat_MinScore_ReturnsSingleCondition()
    {
        var conditions = XyRiskRuleEngine.ParseRuleJson("{\"minScore\":15}");
        Assert.Single(conditions);
        Assert.Equal("TotalScore", conditions[0].Field);
        Assert.Equal(">=", conditions[0].Op);
        Assert.Equal(15m, conditions[0].Value);
    }

    [Fact]
    public void ParseRuleJson_NewFormat_Array_ReturnsMultipleConditions()
    {
        var conditions = XyRiskRuleEngine.ParseRuleJson(
            "[{\"field\":\"TotalScore\",\"op\":\">=\",\"value\":15},{\"field\":\"Q9\",\"op\":\">=\",\"value\":2}]");
        Assert.Equal(2, conditions.Count);
        Assert.Equal("TotalScore", conditions[0].Field);
        Assert.Equal("Q9", conditions[1].Field);
    }

    [Fact]
    public void ParseRuleJson_Empty_ReturnsEmptyList()
    {
        var conditions = XyRiskRuleEngine.ParseRuleJson("");
        Assert.Empty(conditions);
    }

    [Fact]
    public void ParseRuleJson_Invalid_ReturnsEmptyList()
    {
        var conditions = XyRiskRuleEngine.ParseRuleJson("not-json");
        Assert.Empty(conditions);
    }

    [Fact]
    public void IsHit_AllConditionsMet_ReturnsTrue()
    {
        var conditions = new List<XyRiskRuleEngine.RiskCondition>
        {
            new("TotalScore", ">=", 15m),
        };
        Assert.True(XyRiskRuleEngine.IsHit(conditions, 20m, new Dictionary<string, decimal>()));
    }

    [Fact]
    public void IsHit_ConditionNotMet_ReturnsFalse()
    {
        var conditions = new List<XyRiskRuleEngine.RiskCondition>
        {
            new("TotalScore", ">=", 15m),
        };
        Assert.False(XyRiskRuleEngine.IsHit(conditions, 10m, new Dictionary<string, decimal>()));
    }

    [Fact]
    public void IsHit_QuestionScoreCondition_ReturnsTrue()
    {
        var conditions = new List<XyRiskRuleEngine.RiskCondition>
        {
            new("Q9", ">=", 2m),
        };
        var scores = new Dictionary<string, decimal> { ["Q9"] = 3m };
        Assert.True(XyRiskRuleEngine.IsHit(conditions, 10m, scores));
    }

    [Fact]
    public void IsHit_MultipleConditions_AllMet_ReturnsTrue()
    {
        var conditions = new List<XyRiskRuleEngine.RiskCondition>
        {
            new("TotalScore", ">=", 15m),
            new("Q9", ">=", 2m),
        };
        var scores = new Dictionary<string, decimal> { ["Q9"] = 3m };
        Assert.True(XyRiskRuleEngine.IsHit(conditions, 20m, scores));
    }

    [Fact]
    public void IsHit_MultipleConditions_OneNotMet_ReturnsFalse()
    {
        var conditions = new List<XyRiskRuleEngine.RiskCondition>
        {
            new("TotalScore", ">=", 15m),
            new("Q9", ">=", 2m),
        };
        var scores = new Dictionary<string, decimal> { ["Q9"] = 1m };
        Assert.False(XyRiskRuleEngine.IsHit(conditions, 20m, scores));
    }

    [Fact]
    public void IsHit_EmptyConditions_ReturnsFalse()
    {
        Assert.False(XyRiskRuleEngine.IsHit(new List<XyRiskRuleEngine.RiskCondition>(), 20m, null));
    }

    [Fact]
    public void IsHit_LessThanOrEqual_ReturnsTrue()
    {
        var conditions = new List<XyRiskRuleEngine.RiskCondition>
        {
            new("TotalScore", "<=", 10m),
        };
        Assert.True(XyRiskRuleEngine.IsHit(conditions, 5m, new Dictionary<string, decimal>()));
    }

    [Fact]
    public void IsHit_Equal_ReturnsTrue()
    {
        var conditions = new List<XyRiskRuleEngine.RiskCondition>
        {
            new("TotalScore", "==", 10m),
        };
        Assert.True(XyRiskRuleEngine.IsHit(conditions, 10m, new Dictionary<string, decimal>()));
    }
}
