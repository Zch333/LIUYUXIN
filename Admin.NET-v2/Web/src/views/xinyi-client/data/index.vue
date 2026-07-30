<template>
	<ClientLayout>
		<XinyiSection title="个人数据管理" subtitle="导出、删除和退出研究均为申请流程，需要项目负责人审核。">
			<el-form ref="formRef" :model="form" :rules="rules" label-width="120px">
				<el-form-item label="申请类型" prop="requestType">
					<el-select v-model="form.requestType" placeholder="请选择申请类型">
						<el-option label="导出个人数据" :value="1" />
						<el-option label="删除个人数据" :value="2" />
						<el-option label="退出研究" :value="3" />
					</el-select>
				</el-form-item>
				<el-form-item label="申请原因" prop="reason">
					<el-input
						v-model="form.reason"
						type="textarea"
						:rows="4"
						maxlength="500"
						show-word-limit
						placeholder="请说明申请原因（至少 5 个字）"
					/>
				</el-form-item>
				<el-form-item>
					<el-button v-auth="'xinyi:client:data-request'" type="primary" :loading="submitting" @click="submit">
						提交申请
					</el-button>
				</el-form-item>
			</el-form>
		</XinyiSection>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientData">
import { reactive, ref } from 'vue';
import type { FormInstance, FormRules } from 'element-plus';
import { ElMessage } from 'element-plus';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { clientApi } from '/@/api/xinyi';

const formRef = ref<FormInstance>();
const submitting = ref(false);
const form = reactive({ requestType: 1, reason: '' });

const rules: FormRules = {
	requestType: [{ required: true, message: '请选择申请类型', trigger: 'change' }],
	reason: [
		{ required: true, message: '请填写申请原因', trigger: 'blur' },
		{ min: 5, message: '申请原因至少 5 个字', trigger: 'blur' },
	],
};

const submit = async () => {
	// Fail Fast：客户端强校验不通过不发请求（规范.md 2.3）
	const valid = await formRef.value?.validate().catch(() => false);
	if (!valid) return;

	submitting.value = true;
	try {
		await clientApi.submitDataRequest({
			requestType: form.requestType,
			reason: form.reason.trim(),
		});
		ElMessage.success('申请已提交，请等待审核');
		form.reason = '';
		formRef.value?.clearValidate();
	} finally {
		submitting.value = false;
	}
};
</script>
