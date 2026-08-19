/**
 * 教师端全局状态管理。
 *
 * 🧠 管理心理教师/班主任的工作上下文：
 * - 数据范围（schoolIds / classIds）：教师被授权查看的学校和班级 ID 集合，
 *   后端 AOP 权限守卫已做行级过滤，前端缓存用于 UI 展示和级联选择。
 * - 班级选项列表（classOptions）：从后端拉取的班级下拉选项，供看板页面筛选。
 * - 当前选中班级（selectedClassId）：教师在看板上选择查看的班级，默认取第一个。
 *
 * 🎯 权限背景：
 * 教师只能看到自己授权班级内的被试数据（ABAC 数据范围控制），
 * 后端通过 EnsureTeacherClassAccess 校验，前端通过 classOptions 限制 UI 可选范围。
 *
 * 📘 Pinia 语法：
 * - 使用 Options Store 风格（state + actions）
 * - `[...new Set(arr)]` 利用 Set 去重，提取不重复的学校 ID 集合
 */
import { defineStore } from 'pinia';
import { teacherApi, type XinyiId, type XinyiTeacherClassOption } from '/@/api/xinyi';

export const useXinyiTeacher = defineStore('xinyiTeacher', {
	state: () => ({
		/** 教师被授权的学校 ID 集合（数据范围过滤用） */
		schoolIds: [] as XinyiId[],
		/** 教师被授权的班级 ID 集合（数据范围过滤用） */
		classIds: [] as XinyiId[],
		/** 班级下拉选项列表，从后端加载，供看板页面筛选使用 */
		classOptions: [] as XinyiTeacherClassOption[],
		/** 当前选中查看的班级 ID，默认取 classOptions 第一项 */
		selectedClassId: undefined as XinyiId | undefined,
	}),
	actions: {
		/** 设置教师的数据范围（学校 ID 和班级 ID 集合） */
		setScope(schoolIds: XinyiId[], classIds: XinyiId[]) {
			this.schoolIds = schoolIds;
			this.classIds = classIds;
		},
		/** 设置当前选中的班级 ID，传 undefined 清除选择 */
		setSelectedClass(classId?: XinyiId) {
			this.selectedClassId = classId;
		},
		/** 从后端加载班级选项列表，并自动设置默认选中项和数据范围 */
		async loadClassOptions() {
			this.classOptions = await teacherApi.classOptions();
			// 若未选中班级且有可用选项，默认选中第一个
			if (!this.selectedClassId && this.classOptions.length > 0) this.selectedClassId = this.classOptions[0].classId;
			// 从班级选项中提取不重复的学校 ID 和全部班级 ID，更新数据范围
			this.setScope(
				[...new Set(this.classOptions.map((item) => item.schoolId))],
				this.classOptions.map((item) => item.classId)
			);
		},
	},
});
