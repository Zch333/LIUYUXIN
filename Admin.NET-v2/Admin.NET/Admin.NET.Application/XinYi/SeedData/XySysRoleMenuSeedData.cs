namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训角色菜单种子数据。
/// </summary>
public class XySysRoleMenuSeedData : ISqlSugarEntitySeedData<SysRoleMenu>
{
    private const long Root = 1320100000101;
    private const long StudentDir = 1320100010101;
    private const long TrainingDir = 1320100020101;
    private const long TeacherDir = 1320100030101;
    private const long ResearchDir = 1320100040101;
    private const long AdminDir = 1320100050101;
    private const long OperationDir = 1320100060101;
    private const long ComplianceDir = 1320100070101;

    private static readonly long[] StudentMenus =
    {
        Root, StudentDir,
        1320100010201, 1320100010301, 1320100010401, 1320100010501, 1320100010601,
        1320100010701, 1320100010801, 1320100010901, 1320100011001, 1320100011101,
        TrainingDir, 1320100020201, 1320100020301, 1320100020401, 1320100020501, 1320100020601, 1320100020701, 1320100020801
    };

    private static readonly long[] TeacherMenus =
    {
        Root, TeacherDir,
        1320100030201, 1320100030301, 1320100030401, 1320100030501, 1320100030601, 1320100030701, 1320100030801
    };

    private static readonly long[] ResearchMenus =
    {
        Root, ResearchDir,
        1320100040201, 1320100040301, 1320100040401, 1320100040501, 1320100040601,
        1320100040701, 1320100040801, 1320100040901, 1320100041001, 1320100041101
    };

    private static readonly long[] AdminMenus =
    {
        Root, AdminDir,
        1320100050201, 1320100050301, 1320100050401, 1320100050501, 1320100050601,
        1320100050701, 1320100050801, 1320100050901, 1320100051001, 1320100051101,
        1320100051201, 1320100051301
    };

    private static readonly long[] OperationMenus =
    {
        Root, OperationDir,
        1320100060201, 1320100060301, 1320100060401, 1320100060501, 1320100060601
    };

    private static readonly long[] ComplianceMenus =
    {
        Root, ComplianceDir,
        1320100070201, 1320100070301, 1320100070401, 1320100070501, 1320100070601
    };

    public IEnumerable<SysRoleMenu> HasData()
    {
        var roleMenus = new List<SysRoleMenu>();
        var menus = new SysMenuSeedData().HasData().ToList();

        AddRoleMenus(roleMenus, menus, 1320101000101, StudentMenus, "xinyi:client");
        AddRoleMenus(roleMenus, menus, 1320101000102, TeacherMenus, "xinyi:teacher");
        AddRoleMenus(roleMenus, menus, 1320101000103, TeacherMenus, "xinyi:teacher");
        AddRoleMenus(roleMenus, menus, 1320101000104, TeacherMenus, "xinyi:teacher");
        AddRoleMenus(roleMenus, menus, 1320101000105, ResearchMenus, "xinyi:research");
        AddRoleMenus(roleMenus, menus, 1320101000106, ResearchMenus.Concat(ComplianceMenus), "xinyi:research", "xinyi:compliance");
        AddRoleMenus(roleMenus, menus, 1320101000107, ResearchMenus.Concat(OperationMenus), "xinyi:research", "xinyi:operation");
        AddRoleMenus(roleMenus, menus, 1320101000108, AdminMenus.Concat(TeacherMenus), "xinyi:admin", "xinyi:teacher");
        AddRoleMenus(roleMenus, menus, 1320101000109, StudentMenus.Concat(TeacherMenus).Concat(ResearchMenus).Concat(AdminMenus).Concat(OperationMenus).Concat(ComplianceMenus), "xinyi:");
        AddRoleMenus(roleMenus, menus, 1320101000110, StudentMenus.Concat(TeacherMenus).Concat(ResearchMenus).Concat(OperationMenus), "xinyi:client", "xinyi:teacher", "xinyi:research", "xinyi:operation");
        AddRoleMenus(roleMenus, menus, 1320101000111, ComplianceMenus, "xinyi:compliance");
        AddRoleMenus(roleMenus, menus, 1320101000112, OperationMenus, "xinyi:operation");

        return roleMenus;
    }

    private static void AddRoleMenus(List<SysRoleMenu> roleMenus, List<SysMenu> menus, long roleId, IEnumerable<long> menuIds, params string[] permissionPrefixes)
    {
        var buttonMenuIds = menus
            .Where(u => u.Type == MenuTypeEnum.Btn && permissionPrefixes.Any(prefix => u.Permission?.StartsWith(prefix) == true))
            .Select(u => u.Id);

        roleMenus.AddRange(menuIds.Concat(buttonMenuIds).Distinct().Select(menuId => new SysRoleMenu
        {
            Id = CommonUtil.GetFixedHashCode($"{roleId}{menuId}", 1300000000000),
            RoleId = roleId,
            MenuId = menuId
        }));
    }
}
