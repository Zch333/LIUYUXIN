<template>
	<ClientLayout>
		<XinyiSection title="知情同意" subtitle="请阅读项目说明、数据使用范围、退出和删除权利。">
			<el-alert v-if="template?.versionWarning" class="consent-alert" :type="template.isExpired ? 'warning' : 'info'" show-icon :title="template.versionWarning" />
			<el-scrollbar height="420px">
				<div class="consent-content">{{ template?.content ?? '暂无启用模板，请联系项目管理员。' }}</div>
			</el-scrollbar>
			<el-checkbox v-model="confirmed">我已阅读并理解，确认签署</el-checkbox>
			<el-button v-auth="'xinyi:client:view'" type="primary" :disabled="!confirmed || !template" :loading="saving" @click="sign">签署</el-button>
		</XinyiSection>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientConsent">
import { ElMessage } from 'element-plus';
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { clientApi, type XinyiClientConsent } from '/@/api/xinyi';
import { useXinyiClient } from '/@/stores/xinyiClient';

const router = useRouter();
const clientStore = useXinyiClient();
const template = ref<XinyiClientConsent>();
const confirmed = ref(false);
const saving = ref(false);
const sign = async () => {
	saving.value = true;
	try {
		if (!template.value?.templateId) throw new Error('知情同意模板不存在');
		await clientApi.signConsent({ templateId: template.value.templateId, confirmed: confirmed.value });
		ElMessage.success('知情同意已签署');
		router.push('/xinyi/client/today');
	} finally {
		saving.value = false;
	}
};
onMounted(async () => {
	template.value = await clientApi.currentConsent();
	clientStore.setToday({ currentConsentTemplateId: template.value.templateId });
});
</script>

<style scoped>
.consent-alert {
	margin-bottom: 12px;
}

.consent-content {
	white-space: pre-wrap;
	line-height: 1.8;
}
</style>
