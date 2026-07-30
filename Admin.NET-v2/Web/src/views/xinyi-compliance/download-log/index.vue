<template>
	<XinyiSection title="下载日志" subtitle="记录导出下载人、时间和 IP。">
		<el-table :data="rows" border>
			<el-table-column prop="exportJobId" label="导出任务" width="130" />
			<el-table-column prop="downloadUserId" label="下载人" width="130" />
			<el-table-column prop="downloadTime" label="下载时间" width="180" />
			<el-table-column prop="ipAddress" label="IP" />
		</el-table>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiComplianceDownloadLog">
import { onMounted, ref } from 'vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { xinyiApi } from '/@/api/xinyi';

const rows = ref<any[]>([]);
onMounted(async () => (rows.value = (await xinyiApi.downloadLogPage({ page: 1, pageSize: 50 }))?.items ?? []));
</script>
