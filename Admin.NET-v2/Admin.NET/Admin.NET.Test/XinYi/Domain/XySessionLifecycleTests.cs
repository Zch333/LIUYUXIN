using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>Session 生命周期纯函数单测（孤儿 Started 判定）。</summary>
public class XySessionLifecycleTests
{
    [Fact]
    public void ShouldAbandonOrphan_StartedBeyondThreshold_ReturnsTrue()
    {
        var start = new DateTime(2026, 7, 9, 10, 0, 0);
        var now = start.AddHours(2);
        Assert.True(XySessionLifecycle.ShouldAbandonOrphan(XySessionStatusEnum.Started, start, now));
    }

    [Fact]
    public void ShouldAbandonOrphan_StartedWithinThreshold_ReturnsFalse()
    {
        var start = new DateTime(2026, 7, 9, 10, 0, 0);
        var now = start.AddMinutes(30);
        Assert.False(XySessionLifecycle.ShouldAbandonOrphan(XySessionStatusEnum.Started, start, now));
    }

    [Fact]
    public void ShouldAbandonOrphan_Finished_ReturnsFalse()
    {
        var start = new DateTime(2026, 7, 9, 10, 0, 0);
        Assert.False(XySessionLifecycle.ShouldAbandonOrphan(
            XySessionStatusEnum.Finished, start, start.AddHours(5)));
    }

    [Fact]
    public void SelectOrphanSessionIds_FiltersCorrectly()
    {
        var now = new DateTime(2026, 7, 9, 12, 0, 0);
        var sessions = new[]
        {
            new XySessionLifecycle.SessionSnapshot(1, XySessionStatusEnum.Started, now.AddHours(-3)),
            new XySessionLifecycle.SessionSnapshot(2, XySessionStatusEnum.Started, now.AddMinutes(-10)),
            new XySessionLifecycle.SessionSnapshot(3, XySessionStatusEnum.Uploaded, now.AddHours(-5)),
        };
        var ids = XySessionLifecycle.SelectOrphanSessionIds(sessions, now);
        Assert.Equal([1L], ids);
    }

    [Theory]
    [InlineData(XySessionStatusEnum.Started, XySessionLifecycle.TransitionDisposition.Apply)]
    [InlineData(XySessionStatusEnum.Uploaded, XySessionLifecycle.TransitionDisposition.AlreadyApplied)]
    [InlineData(XySessionStatusEnum.Finished, XySessionLifecycle.TransitionDisposition.Reject)]
    [InlineData(XySessionStatusEnum.Interrupted, XySessionLifecycle.TransitionDisposition.Reject)]
    public void DecideUpload_EnforcesForwardOnlyTransition(
        XySessionStatusEnum status,
        XySessionLifecycle.TransitionDisposition expected)
    {
        Assert.Equal(expected, XySessionLifecycle.DecideUpload(status));
    }

    [Theory]
    [InlineData(XySessionStatusEnum.Started, XySessionLifecycle.TransitionDisposition.Reject)]
    [InlineData(XySessionStatusEnum.Uploaded, XySessionLifecycle.TransitionDisposition.Apply)]
    [InlineData(XySessionStatusEnum.Finished, XySessionLifecycle.TransitionDisposition.AlreadyApplied)]
    [InlineData(XySessionStatusEnum.Interrupted, XySessionLifecycle.TransitionDisposition.Reject)]
    public void DecideFinish_EnforcesForwardOnlyTransition(
        XySessionStatusEnum status,
        XySessionLifecycle.TransitionDisposition expected)
    {
        Assert.Equal(expected, XySessionLifecycle.DecideFinish(status));
    }
}
