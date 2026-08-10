<template>
	<XinyiSection title="操作审计" subtitle="查看账号、训练、测评、风险和数据操作留痕。">
		<el-table :data="rows" border>
			<el-table-column prop="action" label="动作" width="180" />
			<el-table-column prop="summary" label="摘要" show-overflow-tooltip />
			<el-table-column prop="eventTime" label="时间" width="180" />
		</el-table>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiComplianceAudit">
import { onMounted, ref } from 'vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { xinyiApi, type XinyiComplianceAuditEvent } from '/@/api/xinyi';

const rows = ref<XinyiComplianceAuditEvent[]>([]);
onMounted(async () => (rows.value = (await xinyiApi.complianceAuditPage({ page: 1, pageSize: 50 }))?.items ?? []));
</script>
