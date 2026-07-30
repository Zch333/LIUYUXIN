<template>
	<div class="account-readiness">
		<el-empty v-if="!readiness" description="选择被试或完成候选账号关联后查看就绪检查" />
		<template v-else>
			<el-alert
				:type="readiness.isReady ? 'success' : 'error'"
				:closable="false"
				show-icon
				:title="readiness.isReady ? '系统配置已具备进入学生业务流程的条件' : `发现 ${readiness.blockingItems.length} 项配置或数据阻塞`"
			/>
			<el-table v-if="readiness.blockingItems.length" :data="readiness.blockingItems" border class="readiness-table">
				<el-table-column prop="code" label="阻塞编码" min-width="180" />
				<el-table-column prop="message" label="必须处理" min-width="280" />
				<el-table-column label="操作" width="100">
					<template #default="{ row }">
						<el-button v-if="row.managementRoute" link type="primary" @click="go(row.managementRoute)">去配置</el-button>
					</template>
				</el-table-column>
			</el-table>
			<el-divider content-position="left">正常业务待办</el-divider>
			<el-alert
				v-if="readiness.workflowItems.length === 0"
				type="success"
				:closable="false"
				title="当前没有待完成的学生流程步骤"
			/>
			<el-table v-else :data="readiness.workflowItems" border>
				<el-table-column prop="code" label="流程编码" min-width="180" />
				<el-table-column prop="message" label="待办事项" min-width="280" />
				<el-table-column label="入口" width="100">
					<template #default="{ row }">
						<el-button v-if="row.managementRoute" link type="primary" @click="go(row.managementRoute)">查看</el-button>
					</template>
				</el-table-column>
			</el-table>
		</template>
	</div>
</template>

<script lang="ts" setup>
import { useRouter } from 'vue-router';
import type { XinyiAccountReadiness } from '/@/api/xinyi';

defineProps<{ readiness: XinyiAccountReadiness | null }>();
const router = useRouter();
const go = (path: string) => router.push(path);
</script>

<style scoped>
.readiness-table {
	margin-top: 12px;
}
</style>
