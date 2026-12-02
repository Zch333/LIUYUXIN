<template>
	<ResearchLayout>
		<XinyiSection title="Trial 数据" subtitle="按训练 Session 查询 Trial 原始记录。">
			<el-form inline :model="query">
				<el-form-item label="Session Id"><XinyiIdInput v-model="query.sessionId" clearable /></el-form-item>
				<el-form-item><el-button v-auth="'xinyi:research:report'" type="primary" icon="ele-Search" @click="load">查询</el-button></el-form-item>
			</el-form>
			<el-table :data="rows" border>
				<el-table-column prop="trialIndex" label="序号" width="90" />
				<el-table-column prop="trialType" label="类型" />
				<el-table-column prop="reactionTimeMs" label="反应时(ms)" />
				<el-table-column prop="isCorrect" label="正确" />
				<el-table-column prop="isValidTrial" label="有效 Trial" />
				<el-table-column prop="invalidReason" label="异常原因" />
			</el-table>
		</XinyiSection>
	</ResearchLayout>
</template>

<script lang="ts" setup name="xinyiResearchTrialData">
import { onMounted, reactive, ref } from 'vue';
import { useRoute } from 'vue-router';
import { ElMessage } from 'element-plus';
import ResearchLayout from '/@/layouts/ResearchLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { researchApi, type XinyiId, type XinyiRecord } from '/@/api/xinyi';
import { tryLosslessXinyiId } from '/@/utils/xinyi-id';

const route = useRoute();
const query = reactive({ sessionId: undefined as XinyiId | undefined });
const rows = ref<XinyiRecord[]>([]);
const load = async () => {
	if (!query.sessionId) {
		rows.value = [];
		return;
	}
	const sessionId = tryLosslessXinyiId(query.sessionId);
	if (!sessionId) {
		ElMessage.warning('请输入有效的 Session Id');
		rows.value = [];
		return;
	}
	rows.value = (await researchApi.trials(sessionId)) ?? [];
};

onMounted(() => {
	const raw = route.query.sessionId;
	const fromQuery = Array.isArray(raw) ? raw[0] : raw;
	if (typeof fromQuery === 'string' && fromQuery.trim()) {
		query.sessionId = fromQuery.trim();
		void load();
	}
});
</script>
