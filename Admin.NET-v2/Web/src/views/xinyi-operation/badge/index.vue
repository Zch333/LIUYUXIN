<template>
	<XinyiSection title="勋章管理" subtitle="配置成长勋章规则。">
		<template #actions>
			<el-input v-model="query.keyword" clearable placeholder="勋章名称" class="query-input" @keyup.enter="load" />
			<el-button @click="load">查询</el-button>
			<el-button v-auth="'xinyi:operation:growth'" type="primary" @click="open()">新增勋章</el-button>
		</template>
		<el-table :data="rows" border>
			<el-table-column prop="name" label="勋章名称" min-width="180" />
			<el-table-column prop="ruleJson" label="规则" show-overflow-tooltip min-width="240" />
			<el-table-column prop="isEnabled" label="启用" width="100">
				<template #default="{ row }">
					<el-tag :type="row.isEnabled ? 'success' : 'info'">{{ row.isEnabled ? '是' : '否' }}</el-tag>
				</template>
			</el-table-column>
			<el-table-column label="操作" width="140" fixed="right">
				<template #default="{ row }">
					<el-button v-auth="'xinyi:operation:growth'" link type="primary" @click="open(row)">编辑</el-button>
				</template>
			</el-table-column>
		</el-table>
		<el-pagination
			v-if="total > 0"
			v-model:current-page="query.page"
			v-model:page-size="query.pageSize"
			:total="total"
			layout="total, prev, pager, next"
			@current-change="load"
		/>

		<el-dialog v-model="dialog" :title="form.id ? '编辑勋章' : '新增勋章'" width="520px">
			<el-form :model="form" label-width="100px">
				<el-form-item label="勋章名称" required><el-input v-model="form.name" maxlength="64" /></el-form-item>
				<el-form-item label="规则JSON"><el-input v-model="form.ruleJson" type="textarea" :rows="4" placeholder='{"type":"streak","days":7}' /></el-form-item>
				<el-form-item label="是否启用"><el-switch v-model="form.isEnabled" /></el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="dialog = false">取消</el-button>
				<el-button v-auth="'xinyi:operation:growth'" type="primary" :loading="saving" @click="save">保存</el-button>
			</template>
		</el-dialog>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiOperationBadge">
import { ElMessage } from 'element-plus';
import { onMounted, reactive, ref } from 'vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { xinyiApi, type XinyiId } from '/@/api/xinyi';

type BadgeRow = {
	id?: XinyiId;
	name: string;
	ruleJson?: string;
	isEnabled: boolean;
};
const query = reactive({ page: 1, pageSize: 20, keyword: '' });
const rows = ref<BadgeRow[]>([]);
const total = ref(0);
const dialog = ref(false);
const saving = ref(false);
const form = reactive<BadgeRow>({ id: 0, name: '', ruleJson: '', isEnabled: true });

const load = async () => {
	const res = await xinyiApi.badgePage(query);
	rows.value = res?.items ?? [];
	total.value = res?.total ?? 0;
};

const open = (row?: BadgeRow) => {
	Object.assign(form, {
		id: row?.id ?? 0,
		name: row?.name ?? '',
		ruleJson: row?.ruleJson ?? '',
		isEnabled: row?.isEnabled ?? true,
	});
	dialog.value = true;
};

const save = async () => {
	if (!form.name.trim()) {
		ElMessage.warning('勋章名称不能为空');
		return;
	}
	saving.value = true;
	try {
		await xinyiApi.saveBadge({ ...form });
		ElMessage.success(form.id ? '勋章已更新' : '勋章已创建');
		dialog.value = false;
		await load();
	} finally {
		saving.value = false;
	}
};

onMounted(load);
</script>

<style scoped lang="scss">
.query-input {
	width: 180px;
}
</style>
