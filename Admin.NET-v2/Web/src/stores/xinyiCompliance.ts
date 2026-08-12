/**
 * 合规审计全局状态管理。
 *
 * 🧠 管理合规审计模块的待处理请求列表：
 * - 数据导出/删除申请（被试行使 GDPR/个保法权利提交的请求）
 * - 锁库/解锁审批请求
 * - 其他需要合规审计人员处理的待办事项
 *
 * 🎯 合规背景：
 * 根据《个人信息保护法》，被试有权申请数据导出和删除。
 * 这些请求需要合规审计人员审核后执行，前端缓存待处理列表供仪表板展示。
 *
 * 📘 Pinia 语法：
 * - 使用 Composition Store 风格（setup 函数 + ref），与 Options Store 不同，
 *   更接近 Vue 3 Composition API 的写法，适合需要复杂计算逻辑的场景。
 * - `ref<T>()` 创建响应式引用，`.value` 访问/修改值。
 * - 返回的对象自动解构为 store 的 state 和 actions。
 */
import { defineStore } from 'pinia';
import { ref } from 'vue';
import { complianceApi, type XinyiRecord } from '/@/api/xinyi';

export const useXinyiComplianceStore = defineStore('xinyiCompliance', () => {
	/** 待处理的数据请求列表（导出/删除/锁库审批等） */
	const pendingRequests = ref<XinyiRecord[]>([]);

	/** 从后端加载待处理请求列表（默认前 20 条） */
	const loadPendingRequests = async () => {
		pendingRequests.value = (await complianceApi.dataRequestPage({ page: 1, pageSize: 20 }))?.items ?? [];
	};

	return { pendingRequests, loadPendingRequests };
});
