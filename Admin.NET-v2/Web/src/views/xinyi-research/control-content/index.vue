<template>
	<ResearchLayout>
		<XinyiSection title="对照组内容" subtitle="维护主动对照组训练内容。">
		<template #actions>
			<el-button v-auth="'xinyi:research:rct'" type="primary" icon="ele-Plus" @click="open">新增</el-button>
		</template>
		<el-table :data="rows" border>
			<el-table-column prop="title" label="标题" />
			<el-table-column prop="content" label="内容" show-overflow-tooltip />
			<el-table-column prop="isEnabled" label="启用" />
		</el-table>
		<el-dialog v-model="visible" title="对照内容">
			<el-form :model="form" label-width="90px">
				<el-form-item label="项目ID"><XinyiIdInput v-model="form.projectId" /></el-form-item>
				<el-form-item label="标题"><el-input v-model="form.title" /></el-form-item>
				<el-form-item label="内容"><el-input v-model="form.content" type="textarea" :rows="6" /></el-form-item>
				<el-form-item label="启用"><el-switch v-model="form.isEnabled" /></el-form-item>
			</el-form>
			<template #footer><el-button v-auth="'xinyi:research:rct'" type="primary" @click="save">保存</el-button></template>
		</el-dialog>
		</XinyiSection>
	</ResearchLayout>
</template>

<script lang="ts" setup name="xinyiResearchControlContent">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import { useXinyiResearch } from '/@/stores/xinyiResearch';
import ResearchLayout from '/@/layouts/ResearchLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { researchApi, type XinyiControlContent } from '/@/api/xinyi';

const researchStore = useXinyiResearch();
const rows = ref<XinyiControlContent[]>([]);
const visible = ref(false);
const form = reactive<XinyiControlContent>({ projectId: researchStore.projectId ?? null, title: '', content: '', isEnabled: true });
const load = async () => (rows.value = (await researchApi.controlContentPage({ page: 1, pageSize: 50, projectId: form.projectId || null }))?.items ?? []);
const open = () => {
	form.projectId = researchStore.projectId ?? form.projectId ?? null;
	form.title = '';
	form.content = '';
	form.isEnabled = true;
	visible.value = true;
};
const save = async () => {
	if (!form.projectId) {
		ElMessage.warning('请先选择或填写项目ID');
		return;
	}
	await researchApi.saveControlContent(form);
	ElMessage.success('保存成功');
	visible.value = false;
	await load();
};
onMounted(load);
</script>
