/**
 * 学生端（C 端）全局状态管理。
 *
 * 🧠 管理学生登录后的核心上下文数据：今日任务状态、个人档案、设备检测结果。
 * 这些数据在多个页面间共享（如今日任务页、训练中心、设备检测页），
 * 通过 Pinia 集中管理避免重复请求和状态不一致。
 *
 * 📘 Pinia 语法：
 * - `defineStore('xinyiClient', { state, actions })` 使用 Options Store 风格
 *   （类似 Vuex 的经典写法），适合状态结构简单、逻辑清晰的场景。
 * - `state` 是返回初始状态的工厂函数，确保每次调用获得独立副本。
 * - `actions` 中的 `this` 指向 store 实例，可直接读写 state。
 */
import { defineStore } from 'pinia';
import type { XinyiRecord } from '/@/api/xinyi';

export const useXinyiClient = defineStore('xinyiClient', {
	state: () => ({
		/** 今日任务页综合数据（含门控步骤、训练任务、测评待办等） */
		today: undefined as XinyiRecord | undefined,
		/** 当前登录学生的个人档案（被试编号、学校班级、RCT 分组等） */
		me: undefined as XinyiRecord | undefined,
		/** 设备检测结果（浏览器兼容性、键盘响应、网络延迟等） */
		deviceCheck: undefined as XinyiRecord | undefined,
	}),
	actions: {
		/** 设置今日任务数据，通常在今日任务页 onMounted 时调用 */
		setToday(data: XinyiRecord) {
			this.today = data;
		},
		/** 设置当前学生个人档案，登录后或个人信息页加载时调用 */
		setMe(data: XinyiRecord) {
			this.me = data;
		},
		/** 设置设备检测结果，设备检测页完成后调用 */
		setDeviceCheck(data: XinyiRecord) {
			this.deviceCheck = data;
		},
	},
});
