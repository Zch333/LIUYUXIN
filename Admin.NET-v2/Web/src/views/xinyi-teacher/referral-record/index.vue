<template>
	<TeacherLayout>
		<XinyiSection title="转介记录" subtitle="转介遵循学校既有危机流程，本页仅展示授权范围内的闭环记录。">
			<el-form inline>
				<el-form-item label="关键词">
					<el-input v-model="query.keyword" clearable placeholder="匿名编号、去向或说明" />
				</el-form-item>
				<el-form-item label="被试ID">
					<XinyiIdInput v-model="query.participantId" clearable placeholder="被试ID" />
				</el-form-item>
				<el-form-item>
					<el-button v-auth="'xinyi:teacher:referral'" type="primary" :loading="loading" @click="load">查询</el-button>
				</el-form-item>
			</el-form>

			<el-table v-loading="loading" :data="rows" border>
				<el-table-column prop="id" label="记录ID" width="120" />
				<el-table-column prop="participantNo" label="匿名编号" min-width="160" />
				<el-table-column prop="referralTo" label="转介去向" min-width="180" show-overflow-tooltip />
				<el-table-column prop="remark" label="转介说明" min-width="260" show-overflow-tooltip />
				<el-table-column prop="createTime" label="创建时间" width="180" />
			</el-table>
		</XinyiSection>
	</TeacherLayout>
</template>

<script lang="ts" setup name="xinyiTeacherReferralRecord">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import TeacherLayout from '/@/layouts/TeacherLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { teacherApi, type XinyiId, type XinyiTeacherReferral } from '/@/api/xinyi';

const loading = ref(false);
const rows = ref<XinyiTeacherReferral[]>([]);
const query = reactive({
	keyword: '',
	participantId: undefined as XinyiId | undefined,
});

const load = async () => {
	loading.value = true;
	try {
		const result = await teacherApi.referralPage({
			page: 1,
			pageSize: 50,
			keyword: query.keyword || undefined,
			participantId: query.participantId || undefined,
		});
		rows.value = result?.items ?? [];
	} catch {
		ElMessage.error('转介记录加载失败');
	} finally {
		loading.value = false;
	}
};

onMounted(load);
</script>
