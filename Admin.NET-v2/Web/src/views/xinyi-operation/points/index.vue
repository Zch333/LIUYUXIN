<template>
	<XinyiSection title="星尘积分" subtitle="查看积分发放概览。">
		<XinyiMetricGrid :items="metrics" />
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiOperationPoints">
import { computed, onMounted, ref } from 'vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import { xinyiApi } from '/@/api/xinyi';

type GrowthData = {
	activePointRuleCount?: number;
	badgeCount?: number;
	earnedBadgeCount?: number;
	trainingRewardPoints?: number;
	decayedPoints?: number;
	totalPoints?: number;
};
const data = ref<GrowthData>({});
const metrics = computed(() => [
	{ label: '启用规则', value: data.value.activePointRuleCount ?? 0 },
	{ label: '勋章数', value: data.value.badgeCount ?? 0 },
	{ label: '已获得勋章', value: data.value.earnedBadgeCount ?? 0 },
	{ label: '训练奖励', value: data.value.trainingRewardPoints ?? 0 },
	{ label: '衰减扣减', value: data.value.decayedPoints ?? 0 },
	{ label: '星尘流水总额', value: data.value.totalPoints ?? 0 },
]);

onMounted(async () => (data.value = ((await xinyiApi.operationGrowth()) as GrowthData) ?? {}));
</script>
