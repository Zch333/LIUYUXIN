<template>
	<XinyiSection title="操作审计" subtitle="查看敏感操作、导出、锁库、训练上传等留痕记录。">
		<template #actions><el-button v-auth="'xinyi:admin:audit'" @click="load">刷新</el-button></template>
		<el-form :model="query" inline>
			<el-form-item label="项目ID"><XinyiIdInput v-model="query.projectId" clearable /></el-form-item>
			<el-form-item label="关键字"><el-input v-model="query.keyword" placeholder="动作或摘要" clearable /></el-form-item>
		</el-form>
		<el-table :data="rows" border>
			<el-table-column prop="eventTime" label="时间" width="180" />
			<el-table-column prop="userId" label="用户ID" width="110" />
			<el-table-column prop="projectId" label="项目ID" width="110" />
			<el-table-column prop="action" label="动作" width="180" />
			<el-table-column prop="summary" label="摘要" min-width="260" show-overflow-tooltip />
		</el-table>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiAdminAudit">
import { onMounted, reactive, ref } from 'vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { adminApi, type XinyiPageQuery, type XinyiRecord } from '/@/api/xinyi';

const rows = ref<XinyiRecord[]>([]);
const query = reactive<XinyiPageQuery>({ page: 1, pageSize: 50, projectId: undefined, keyword: '' });

// 审阅报告 FE-05：扁平 xinyiApi.auditPage 会被 complianceApi.auditPage 静默覆盖（后者展开在后），
// 管理端审计页必须显式使用模块级 adminApi.auditPage，否则错调合规端点。
const load = async () => (rows.value = (await adminApi.auditPage(query))?.items ?? []);

onMounted(load);
</script>
