/**
 * 运营分析全局状态管理。
 *
 * 🧠 管理运营分析仪表板数据：
 * - 平台整体训练统计（活跃被试数、完成率、留存率等）
 * - 按日期范围筛选的运营指标
 *
 * 🎯 运营背景：
 * 运营分析面向系统管理员和项目负责人，提供平台整体运行状况的可视化数据，
 * 用于评估训练效果、用户活跃度和项目进展。
 *
 * 📘 Pinia 语法：
 * - 使用 Composition Store 风格（setup 函数 + ref）
 * - `range?: { startDate?: string; endDate?: string }` 可选参数，
 *   不传时后端返回全量统计
 */
import { defineStore } from 'pinia';
import { ref } from 'vue';
import { operationApi, type XinyiRecord } from '/@/api/xinyi';

export const useXinyiOperationStore = defineStore('xinyiOperation', () => {
	/** 运营仪表板数据（训练统计、活跃度、留存率等综合指标） */
	const dashboard = ref<XinyiRecord>();

	/** 加载运营仪表板数据，可按日期范围筛选 */
	const loadDashboard = async (range?: { startDate?: string; endDate?: string }) => {
		dashboard.value = await operationApi.dashboard(range);
	};

	return { dashboard, loadDashboard };
});
