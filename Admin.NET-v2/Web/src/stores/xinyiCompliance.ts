import { defineStore } from 'pinia';
import { ref } from 'vue';
import { complianceApi, type XinyiRecord } from '/@/api/xinyi';

export const useXinyiComplianceStore = defineStore('xinyiCompliance', () => {
	const pendingRequests = ref<XinyiRecord[]>([]);

	const loadPendingRequests = async () => {
		pendingRequests.value = (await complianceApi.dataRequestPage({ page: 1, pageSize: 20 }))?.items ?? [];
	};

	return { pendingRequests, loadPendingRequests };
});
