<template>
	<ClientLayout>
		<XinyiSection title="消息中心" subtitle="查看项目通知、训练提醒和系统消息。">
			<template #actions>
				<el-badge :value="unreadCount" :hidden="unreadCount === 0" :max="99">
					<el-button v-auth="XyPermission.ClientView" type="primary" icon="ele-Check" :disabled="unreadCount === 0" :loading="markingAll" @click="markAllRead">全部已读</el-button>
				</el-badge>
			</template>

			<el-table v-loading="loading" :data="rows" border stripe>
				<el-table-column label="状态" width="80" align="center">
					<template #default="{ row }">
						<el-tag v-if="!row.isRead" type="danger" size="small">未读</el-tag>
						<el-tag v-else type="info" size="small">已读</el-tag>
					</template>
				</el-table-column>
				<el-table-column prop="title" label="标题" min-width="180" />
				<el-table-column prop="content" label="内容" min-width="280" show-overflow-tooltip />
				<el-table-column prop="createTime" label="时间" width="180">
					<template #default="{ row }">{{ formatTime(row.createTime) }}</template>
				</el-table-column>
				<el-table-column label="操作" width="100" fixed="right">
					<template #default="{ row }">
						<el-button v-if="!row.isRead" v-auth="XyPermission.ClientView" link type="primary" @click="markRead(row)">标为已读</el-button>
					</template>
				</el-table-column>
			</el-table>

			<el-empty v-if="!loading && rows.length === 0" description="暂无消息" />
			<el-pagination class="xy-pager" background layout="total, prev, pager, next" :total="total" :current-page="query.page" :page-size="query.pageSize" @current-change="onPage" />
		</XinyiSection>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientMessageCenter">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { clientApi, XyPermission, type XinyiNotificationItem } from '/@/api/xinyi';

const loading = ref(false);
const markingAll = ref(false);
const rows = ref<XinyiNotificationItem[]>([]);
const total = ref(0);
const unreadCount = ref(0);
const query = reactive({ page: 1, pageSize: 20 });

const load = async () => {
	loading.value = true;
	try {
		const res = await clientApi.notificationList({ page: query.page, pageSize: query.pageSize });
		rows.value = res?.items ?? [];
		total.value = res?.total ?? rows.value.length;
		unreadCount.value = res?.unreadCount ?? 0;
	} finally {
		loading.value = false;
	}
};

const onPage = (p: number) => {
	query.page = p;
	load();
};

const markRead = async (row: XinyiNotificationItem) => {
	await clientApi.readNotification(row.id);
	ElMessage.success('已标记为已读');
	await load();
};

const markAllRead = async () => {
	markingAll.value = true;
	try {
		await clientApi.readAllNotifications();
		ElMessage.success('全部未读消息已标记为已读');
		await load();
	} finally {
		markingAll.value = false;
	}
};

const formatTime = (t: string) => {
	if (!t) return '-';
	return t.replace('T', ' ').slice(0, 19);
};

onMounted(load);
</script>

<style scoped>
.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
