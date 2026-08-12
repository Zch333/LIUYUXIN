/**
 * 科研中台全局状态管理。
 *
 * 🧠 管理研究员工作时的上下文：
 * - 当前选中的研究项目 ID（跨页面共享，如被试管理、数据锁库、导出等页面都依赖此 ID）
 * - 盲法映射表（Blind Map）：RCT 实验中分组编码 → 真实分组标签的映射，
 *   用于盲法分析时还原分组信息，非授权角色不可见。
 *
 * 🎯 盲法背景：
 * RCT（随机对照试验）中，研究者和被试可能不知道分组分配（单盲/双盲），
 * 数据分析时通过盲法映射表还原实验组/对照组标签。
 * 此映射由后端在授权后返回，前端缓存供多个分析页面使用。
 *
 * 📘 Pinia 语法：
 * - `Record<string, string>` 是 TypeScript 工具类型，等价于 `{ [key: string]: string }`，
 *   表示键值对字典。
 */
import { defineStore } from 'pinia';
import type { XinyiId } from '/@/api/xinyi';

export const useXinyiResearch = defineStore('xinyiResearch', {
	state: () => ({
		/** 当前选中的研究项目 ID，跨页面共享（被试管理、数据锁库、导出等） */
		projectId: undefined as XinyiId | undefined,
		/** 盲法映射表：分组编码 → 真实分组标签，RCT 盲法分析时使用 */
		blindMap: {} as Record<string, string>,
	}),
	actions: {
		/** 设置当前研究项目 ID，通常在项目列表页选择项目后调用 */
		setProject(projectId: XinyiId) {
			this.projectId = projectId;
		},
		/** 设置盲法映射表，由后端在授权后返回 */
		setBlindMap(map: Record<string, string>) {
			this.blindMap = map;
		},
	},
});
