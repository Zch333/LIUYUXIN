import { defineStore } from 'pinia';
import { ref } from 'vue';
import { adminApi, type XinyiSchool, type XinyiUserOption } from '/@/api/xinyi';

export const useXinyiAdminStore = defineStore('xinyiAdmin', () => {
	const schools = ref<XinyiSchool[]>([]);
	const userOptions = ref<XinyiUserOption[]>([]);

	const loadSchools = async () => {
		schools.value = (await adminApi.schoolPage({ page: 1, pageSize: 200 }))?.items ?? [];
	};

	const loadUserOptions = async (keyword?: string) => {
		userOptions.value = await adminApi.userOptions(keyword);
	};

	return { schools, userOptions, loadSchools, loadUserOptions };
});
