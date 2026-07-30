using Admin.NET.Application;
using Xunit;

namespace Admin.NET.Test.XinYi.Domain;

/// <summary>
/// 学生端数据访问纯函数单测（ADR-01）+ 蓝军越权场景。
/// </summary>
public sealed class XyClientDataAccessTests
{
    [Fact]
    public void ClientQueriesMustClearFilter_IsTrue()
    {
        Assert.True(XyClientDataAccess.ClientQueriesMustClearFilter);
    }

    [Fact]
    public void DecideParticipantOwnership_SameUser_Allowed()
    {
        var d = XyClientDataAccess.DecideParticipantOwnership(1001, 1001);
        Assert.True(d.Allowed);
        Assert.Empty(d.DenyCode);
    }

    [Fact]
    public void DecideParticipantOwnership_OtherUser_Denied()
    {
        var d = XyClientDataAccess.DecideParticipantOwnership(1001, 1002);
        Assert.False(d.Allowed);
        Assert.Equal(XyClientDataAccess.DenyNotOwner, d.DenyCode);
    }

    [Fact]
    public void DecideOwnBehavioralData_MatchingParticipant_Allowed()
    {
        var d = XyClientDataAccess.DecideOwnBehavioralData(10, 200, 200);
        Assert.True(d.Allowed);
    }

    [Fact]
    public void DecideOwnBehavioralData_OtherParticipant_Denied()
    {
        var d = XyClientDataAccess.DecideOwnBehavioralData(10, 200, 201);
        Assert.False(d.Allowed);
        Assert.Equal(XyClientDataAccess.DenyNotOwner, d.DenyCode);
    }

    [Fact]
    public void DecideOwnBehavioralData_OwnerUserMismatch_Denied()
    {
        var d = XyClientDataAccess.DecideOwnBehavioralData(10, 200, 200, dataOwnerUserId: 99);
        Assert.False(d.Allowed);
        Assert.Equal(XyClientDataAccess.DenyNotOwner, d.DenyCode);
    }

    [Fact]
    public void DecideSelectParticipant_None_DeniedNoParticipant()
    {
        var d = XyClientDataAccess.DecideSelectParticipant(10, []);
        Assert.False(d.Allowed);
        Assert.Equal(XyClientDataAccess.DenyNoParticipant, d.DenyCode);
    }

    [Fact]
    public void DecideSelectParticipant_OneOwned_Allowed()
    {
        var d = XyClientDataAccess.DecideSelectParticipant(10,
        [
            (201, 10),
            (202, 11)
        ]);
        Assert.True(d.Allowed);
    }

    [Fact]
    public void DecideSelectParticipant_MultipleOwned_Denied()
    {
        var d = XyClientDataAccess.DecideSelectParticipant(10,
        [
            (201, 10),
            (202, 10)
        ]);
        Assert.False(d.Allowed);
        Assert.Equal(XyClientDataAccess.DenyInvalidIds, d.DenyCode);
    }

    /// <summary>
    /// 蓝军：学生 A 试图 upload/finish 学生 B 的 Session（仅换 ParticipantId）。
    /// </summary>
    [Fact]
    public void BlueTeam_StudentA_CannotOwn_StudentB_Session()
    {
        const long userA = 1300000000201;
        const long participantA = 1320200001001;
        const long participantB = 1320200001002;

        Assert.True(XyClientDataAccess.WouldRejectCrossParticipantSession(userA, participantA, participantB));

        var attack = XyClientDataAccess.DecideOwnBehavioralData(userA, participantA, participantB);
        Assert.False(attack.Allowed);
        Assert.Equal(XyClientDataAccess.DenyNotOwner, attack.DenyCode);
        Assert.Contains("其他被试", attack.DenyMessage);
    }

    /// <summary>
    /// 蓝军：同项目另一被试 Id 混入 finish 载荷仍应拒绝。
    /// </summary>
    [Theory]
    [InlineData(1, 100, 100, false)] // 合法
    [InlineData(1, 100, 101, true)]  // 越权
    [InlineData(1, 100, 0, true)]    // 无效 Id
    [InlineData(0, 100, 100, true)]  // 未登录
    public void BlueTeam_CrossParticipantMatrix(long userId, long myPid, long dataPid, bool expectReject)
    {
        var d = XyClientDataAccess.DecideOwnBehavioralData(userId, myPid, dataPid);
        Assert.Equal(expectReject, !d.Allowed);
    }

    /// <summary>
    /// 蓝军：查询结果混入他人档案时，选择逻辑不得「碰巧取到第一条」。
    /// </summary>
    [Fact]
    public void BlueTeam_SelectParticipant_IgnoresForeignRows_WhenNoneOwned()
    {
        var d = XyClientDataAccess.DecideSelectParticipant(10,
        [
            (999, 11),
            (998, 12)
        ]);
        Assert.False(d.Allowed);
        Assert.Equal(XyClientDataAccess.DenyNoParticipant, d.DenyCode);
    }
}
