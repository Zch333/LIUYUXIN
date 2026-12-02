<template>
	<XinyiSection title="下载日志" subtitle="记录导出下载人、时间、IP 与下载终态（开始/完成/中止）。">
		<el-table :data="rows" border>
			<el-table-column prop="exportJobId" label="导出任务" width="130" />
			<el-table-column prop="downloadUserId" label="下载人" width="130" />
			<el-table-column prop="downloadTime" label="下载时间" width="180" />
			<el-table-column label="终态" width="100">
				<template #default="{ row }">
					<el-tag :type="statusTag(row.status)">{{ statusText(row.status) }}</el-tag>
				</template>
			</el-table-column>
			<el-table-column prop="completedTime" label="终结时间" width="180" />
			<el-table-column label="已传输" width="120">
				<template #default="{ row }">{{ formatBytes(row.transferredBytes) }}</template>
			</el-table-column>
			<el-table-column prop="ipAddress" label="IP" />
		</el-table>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiComplianceDownloadLog">
import { onMounted, ref } from 'vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { complianceApi, type XinyiComplianceDownloadLog } from '/@/api/xinyi';

const rows = ref<XinyiComplianceDownloadLog[]>([]);
// 下载终态：0=Started（验签通过、开始下发）1=Completed（完整到达）2=Aborted（中途断开）
const statusText = (status: unknown) => ({ 0: '已开始', 1: '已完成', 2: '已中止' })[Number(status)] ?? status;
const statusTag = (status: unknown) => (Number(status) === 1 ? 'success' : Number(status) === 2 ? 'danger' : 'info');
const formatBytes = (bytes: unknown) => {
	const n = Number(bytes ?? 0);
	if (n >= 1024 * 1024) return `${(n / 1024 / 1024).toFixed(1)} MB`;
	if (n >= 1024) return `${(n / 1024).toFixed(1)} KB`;
	return `${n} B`;
};
onMounted(async () => (rows.value = (await complianceApi.downloadLogPage({ page: 1, pageSize: 50 }))?.items ?? []));
</script>
