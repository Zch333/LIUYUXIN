<template>
	<XinyiSection title="匿名排行榜" subtitle="只展示匿名昵称和星尘积分。">
		<el-table :data="rows" border>
			<el-table-column prop="rank" label="排名" width="100" />
			<el-table-column prop="displayName" label="匿名昵称" />
			<el-table-column prop="points" label="星尘" width="140" />
		</el-table>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiOperationRanking">
import { onMounted, ref } from 'vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { operationApi, type XinyiClientRankingRow } from '/@/api/xinyi';

const rows = ref<XinyiClientRankingRow[]>([]);
onMounted(async () => {
	const data = await operationApi.ranking();
	rows.value = (data ?? []) as XinyiClientRankingRow[];
});
</script>
