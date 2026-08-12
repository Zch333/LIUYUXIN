/**
 * 管理端全局状态管理。
 *
 * 🧠 管理端（学校管理员/系统管理员）的共享数据：
 * - 学校列表（schools）：全量学校分页数据，供学校管理页面和级联选择使用
 * - 用户选项（userOptions）：系统用户下拉选项，供账号分配和关联选择使用
 *
 * 🎯 管理背景：
 * 学校管理员负责创建学校、班级、教师和学生账号，需要学校列表和用户选项
 * 作为操作的基础数据源。这些数据在多个管理页面间共享。
 *
 * 📘 Pinia 语法：
 * - 使用 Composition Store 风格（setup 函数 + ref）
 * - `ref<T[]>([])` 创建响应式数组引用
 * - 返回的对象自动解构为 store 的 state 和 actions
 */
import { defineStore } from 'pinia';
import { ref } from 'vue';
import { adminApi, type XinyiSchool, type XinyiUserOption } from '/@/api/xinyi';

export const useXinyiAdminStore = defineStore('xinyiAdmin', () => {
	/** 学校列表（分页加载前 200 条，覆盖大多数部署场景） */
	const schools = ref<XinyiSchool[]>([]);
	/** 系统用户选项列表（供账号分配页面的用户选择下拉使用） */
	const userOptions = ref<XinyiUserOption[]>([]);

	/** 加载学校列表（默认取前 200 条，覆盖大多数部署场景） */
	const loadSchools = async () => {
		schools.value = (await adminApi.schoolPage({ page: 1, pageSize: 200 }))?.items ?? [];
	};

	/** 加载用户选项列表，支持按关键字搜索 */
	const loadUserOptions = async (keyword?: string) => {
		userOptions.value = await adminApi.userOptions(keyword);
	};

	return { schools, userOptions, loadSchools, loadUserOptions };
});
