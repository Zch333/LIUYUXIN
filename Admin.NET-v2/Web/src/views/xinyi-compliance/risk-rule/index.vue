<template>
	<XinyiSection title="风险规则" subtitle="查看风险触发和处理审计。">
		<el-table :data="rows" border>
			<el-table-column prop="participantId" label="被试" width="120" />
			<el-table-column prop="riskLevel" label="等级" width="100" />
			<el-table-column prop="triggerReason" label="触发原因" show-overflow-tooltip />
			<el-table-column prop="status" label="状态" width="100" />
		</el-table>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiComplianceRiskRule">
import { onMounted, ref } from 'vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { complianceApi, type XinyiComplianceRiskAudit } from '/@/api/xinyi';

const rows = ref<XinyiComplianceRiskAudit[]>([]);
onMounted(async () => (rows.value = (await complianceApi.riskAuditPage({ page: 1, pageSize: 50 }))?.items ?? []));
</script>
