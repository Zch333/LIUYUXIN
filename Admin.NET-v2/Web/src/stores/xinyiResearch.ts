import { defineStore } from 'pinia';
import type { XinyiId } from '/@/api/xinyi';

export const useXinyiResearch = defineStore('xinyiResearch', {
	state: () => ({
		projectId: undefined as XinyiId | undefined,
		blindMap: {} as Record<string, string>,
	}),
	actions: {
		setProject(projectId: XinyiId) {
			this.projectId = projectId;
		},
		setBlindMap(map: Record<string, string>) {
			this.blindMap = map;
		},
	},
});
