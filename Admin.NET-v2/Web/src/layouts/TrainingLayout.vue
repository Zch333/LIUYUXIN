<template>
	<div class="xinyi-training-layout">
		<div class="xinyi-training-layout__status">
			<el-tag :type="isOnline ? 'success' : 'warning'" effect="dark">{{ isOnline ? '在线' : '离线' }}</el-tag>
			<el-badge :value="pendingCount" :hidden="pendingCount === 0">
				<el-button size="small" :loading="syncing" @click="syncPending">补传</el-button>
			</el-badge>
		</div>
		<slot />
	</div>
</template>

<script lang="ts" setup name="TrainingLayout">
import { onBeforeUnmount, onMounted, ref } from 'vue';
import { ElMessage } from 'element-plus';
import { getPendingSessionCount, pendingSessionsChangedEvent, retryPendingSessions } from '/@/training-engine/runtime/cache';

const isOnline = ref(navigator.onLine);
const pendingCount = ref(0);
const syncing = ref(false);

const refreshPending = async () => (pendingCount.value = await getPendingSessionCount());
const updateOnline = () => (isOnline.value = navigator.onLine);

const syncPending = async () => {
	if (pendingCount.value === 0) return;
	syncing.value = true;
	try {
		const result = await retryPendingSessions();
		ElMessage.success(`补传完成：成功 ${result.successCount}，失败 ${result.failedCount}`);
		await refreshPending();
	} finally {
		syncing.value = false;
	}
};

onMounted(() => {
	refreshPending();
	window.addEventListener('online', updateOnline);
	window.addEventListener('offline', updateOnline);
	window.addEventListener(pendingSessionsChangedEvent, refreshPending);
});

onBeforeUnmount(() => {
	window.removeEventListener('online', updateOnline);
	window.removeEventListener('offline', updateOnline);
	window.removeEventListener(pendingSessionsChangedEvent, refreshPending);
});
</script>

<style scoped>
.xinyi-training-layout {
	position: relative;
	min-height: 100vh;
	background: #101418;
	color: #f8fafc;
}

.xinyi-training-layout__status {
	position: fixed;
	right: 16px;
	bottom: 16px;
	z-index: 10;
	display: inline-flex;
	align-items: center;
	gap: 10px;
	padding: 8px 10px;
	border: 1px solid rgba(255, 255, 255, 0.12);
	border-radius: 8px;
	background: rgba(15, 23, 42, 0.86);
	backdrop-filter: blur(8px);
}
</style>
