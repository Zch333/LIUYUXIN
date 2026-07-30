<template>
	<TeacherLayout>
		<XinyiSection title="教师首页" subtitle="用于班级参与度、完成率和预警待处理概览。">
			<template #actions>
				<el-select v-model="selectedClassId" clearable filterable placeholder="切换班级" class="class-switcher" @change="changeClass">
					<el-option v-for="item in classOptions" :key="item.classId" :label="`${item.className}（${item.participantCount}人）`" :value="item.classId" />
				</el-select>
			</template>
			<XinyiMetricGrid v-loading="loading" :items="metrics" />
		</XinyiSection>
	</TeacherLayout>
</template>

<script lang="ts" setup name="xinyiTeacherDashboard">
import { computed, onMounted, ref } from 'vue';
import { ElNotification } from 'element-plus';
import { storeToRefs } from 'pinia';
import { useXinyiTeacher } from '/@/stores/xinyiTeacher';
import TeacherLayout from '/@/layouts/TeacherLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiMetricGrid from '/@/components/xinyi/XinyiMetricGrid.vue';
import { teacherApi, type XinyiId, type XinyiRecord } from '/@/api/xinyi';
import { isXinyiRiskNotificationTitle, useXinyiRiskHub } from '/@/composables/xinyi/useXinyiRiskHub';

const teacherStore = useXinyiTeacher();
const { classOptions, selectedClassId } = storeToRefs(teacherStore);
const data = ref<XinyiRecord>({});
const classSummary = ref<XinyiRecord>({});
const loading = ref(false);
const num = (value: unknown) => Number(value ?? 0);
const metrics = computed(() => [
	{ label: '本校参与人数', value: num(data.value.schoolParticipants) },
	{ label: '本班参与人数', value: selectedClassId.value ? num(classSummary.value.participantCount) : num(data.value.classParticipants) },
	{ label: '本周活跃率', value: `${Math.round(num(data.value.weeklyActiveRate) * 100)}%` },
	{ label: '平均完成率', value: `${Math.round(num(data.value.averageCompletionRate) * 100)}%` },
	{ label: '需关注人数', value: selectedClassId.value ? num(classSummary.value.attentionCount) : num(data.value.attentionCount) },
	{ label: '连续未训练', value: num(data.value.inactiveCount) },
	{ label: '本周测评完成率', value: `${Math.round(num(data.value.weeklyScaleCompletionRate) * 100)}%` },
	{ label: '待处理预警', value: num(data.value.pendingRisk) },
]);

const loadClassSummary = async () => {
	classSummary.value = selectedClassId.value ? await teacherApi.classSummary(selectedClassId.value) : {};
};

const changeClass = async (value?: XinyiId) => {
	teacherStore.setSelectedClass(value);
	await loadClassSummary();
};

const load = async () => {
	loading.value = true;
	try {
		data.value = await teacherApi.dashboard();
		await loadClassSummary();
	} finally {
		loading.value = false;
	}
};

const onRiskMessage = async (message: XinyiRecord) => {
	const title = String(message.title ?? message.Title ?? '');
	if (!isXinyiRiskNotificationTitle(title)) return;
	ElNotification({ title, message: String(message.message ?? message.Message ?? '请及时查看教师端预警。'), type: 'warning', position: 'bottom-right' });
	await load();
};

useXinyiRiskHub(onRiskMessage);

onMounted(async () => {
	await teacherStore.loadClassOptions();
	await load();
});
</script>

<style scoped>
.class-switcher {
	width: 240px;
}
</style>
