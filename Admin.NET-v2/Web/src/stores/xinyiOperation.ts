import { defineStore } from 'pinia';
import { ref } from 'vue';
import { operationApi, type XinyiRecord } from '/@/api/xinyi';

export const useXinyiOperationStore = defineStore('xinyiOperation', () => {
	const dashboard = ref<XinyiRecord>();

	const loadDashboard = async (range?: { startDate?: string; endDate?: string }) => {
		dashboard.value = await operationApi.dashboard(range);
	};

	return { dashboard, loadDashboard };
});
