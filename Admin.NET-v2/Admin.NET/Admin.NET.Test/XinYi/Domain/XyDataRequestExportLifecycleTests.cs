using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

public class XyDataRequestExportLifecycleTests
{
    [Theory]
    [InlineData(XyReviewStatusEnum.Processing, XyReviewStatusEnum.Approved, XyReviewStatusEnum.Processing)]
    [InlineData(XyReviewStatusEnum.Processing, XyReviewStatusEnum.Processing, XyReviewStatusEnum.Processing)]
    [InlineData(XyReviewStatusEnum.Processing, XyReviewStatusEnum.Completed, XyReviewStatusEnum.Completed)]
    [InlineData(XyReviewStatusEnum.Processing, XyReviewStatusEnum.Closed, XyReviewStatusEnum.Closed)]
    [InlineData(XyReviewStatusEnum.Rejected, XyReviewStatusEnum.Completed, XyReviewStatusEnum.Rejected)]
    public void ResolveClientStatus_OnlyPromotesProcessingToTerminalExportStatus(
        XyReviewStatusEnum requestStatus,
        XyReviewStatusEnum exportStatus,
        XyReviewStatusEnum expected)
    {
        Assert.Equal(expected, XyDataRequestExportLifecycle.ResolveClientStatus(requestStatus, exportStatus));
    }

    [Fact]
    public void ResolveClientStatus_WithoutExportJob_KeepsRequestStatus()
    {
        Assert.Equal(
            XyReviewStatusEnum.Processing,
            XyDataRequestExportLifecycle.ResolveClientStatus(XyReviewStatusEnum.Processing, null));
    }

    [Fact]
    public void CanDownload_RequiresCompletedReadyAndUnexpired()
    {
        var now = new DateTime(2026, 8, 17, 12, 0, 0);

        Assert.True(XyDataRequestExportLifecycle.CanDownload(
            XyReviewStatusEnum.Completed, XyReviewStatusEnum.Completed, true, now.AddMinutes(1), now));
        Assert.True(XyDataRequestExportLifecycle.CanDownload(
            XyReviewStatusEnum.Completed, XyReviewStatusEnum.Completed, true, null, now));
        Assert.False(XyDataRequestExportLifecycle.CanDownload(
            XyReviewStatusEnum.Processing, XyReviewStatusEnum.Completed, true, now.AddMinutes(1), now));
        Assert.False(XyDataRequestExportLifecycle.CanDownload(
            XyReviewStatusEnum.Rejected, XyReviewStatusEnum.Completed, true, now.AddMinutes(1), now));
        Assert.False(XyDataRequestExportLifecycle.CanDownload(
            XyReviewStatusEnum.Completed, XyReviewStatusEnum.Processing, true, now.AddMinutes(1), now));
        Assert.False(XyDataRequestExportLifecycle.CanDownload(
            XyReviewStatusEnum.Completed, XyReviewStatusEnum.Completed, false, now.AddMinutes(1), now));
        Assert.False(XyDataRequestExportLifecycle.CanDownload(
            XyReviewStatusEnum.Completed, XyReviewStatusEnum.Completed, true, now, now));
    }

    [Theory]
    [InlineData(XyReviewStatusEnum.Completed, XyReviewStatusEnum.Completed)]
    [InlineData(XyReviewStatusEnum.Closed, XyReviewStatusEnum.Closed)]
    public void ResolveTerminalRequestStatus_MapsTerminalStates(
        XyReviewStatusEnum exportStatus,
        XyReviewStatusEnum expected)
    {
        Assert.Equal(expected, XyDataRequestExportLifecycle.ResolveTerminalRequestStatus(exportStatus));
    }

    [Fact]
    public void ResolveTerminalRequestStatus_RejectsNonTerminalState()
    {
        Assert.Throws<InvalidOperationException>(() =>
            XyDataRequestExportLifecycle.ResolveTerminalRequestStatus(XyReviewStatusEnum.Processing));
    }
}
