import { computed, ref } from 'vue';
import { adminApi, type XinyiAccountFormInit, type XinyiAccountOption, type XinyiId } from '/@/api/xinyi';
import { sameLosslessXinyiId } from '/@/utils/xinyi-id';

export const useAccountProvisioningOptions = () => {
	const initData = ref<XinyiAccountFormInit | null>(null);
	const projects = computed(() => initData.value?.projects ?? []);
	const schools = computed(() => initData.value?.schools ?? []);
	const classes = computed(() => initData.value?.classes ?? []);
	const systemReadiness = computed(() => initData.value?.systemReadiness ?? null);

	const load = async () => {
		initData.value = await adminApi.accountFormInit();
	};

	const classesFor = (schoolId?: XinyiId | null): XinyiAccountOption[] => (schoolId ? classes.value.filter((item) => sameLosslessXinyiId(item.parentId, schoolId)) : []);

	return { projects, schools, classes, systemReadiness, load, classesFor };
};
