<template>
	<XinyiSection title="留存分析" subtitle="观察 7 日留存和 12 周完成率 MVP。">
		<XinyiMetricGrid :items="metrics" />
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiOperationRetention">
import { computed, onMounted, ref } from 'vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import { xinyiApi } from '/@/api/xinyi';

type RetentionData = {
	active7?: number;
	active84?: number;
	retention7?: number;
	completion12WeekMvp?: number;
};
const data = ref<RetentionData>({});
const metrics = computed(() => [
	{ label: '7日活跃', value: data.value.active7 ?? 0 },
	{ label: '12周活跃', value: data.value.active84 ?? 0 },
	{ label: '7日留存率', value: `${Math.round((data.value.retention7 ?? 0) * 100)}%` },
	{ label: '12周完成率 MVP', value: `${Math.round((data.value.completion12WeekMvp ?? 0) * 100)}%` },
]);

onMounted(async () => (data.value = ((await xinyiApi.operationRetention()) as RetentionData) ?? {}));
</script>
