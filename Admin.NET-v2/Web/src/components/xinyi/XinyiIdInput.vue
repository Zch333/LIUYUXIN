<template>
	<el-input
		v-bind="$attrs"
		:model-value="displayValue"
		inputmode="numeric"
		autocomplete="off"
		@input="onInput"
		@change="onChange"
	/>
</template>

<script lang="ts" setup>
import { computed } from 'vue';
import type { XinyiId } from '/@/api/xinyi';
import { tryLosslessXinyiId } from '/@/utils/xinyi-id';

defineOptions({ name: 'XinyiIdInput', inheritAttrs: false });

const props = defineProps<{ modelValue?: XinyiId | null }>();
const emit = defineEmits<{
	(e: 'update:modelValue', value: string | undefined): void;
	(e: 'change', value: string | undefined): void;
}>();

const displayValue = computed(() => (props.modelValue == null || props.modelValue === 0 || props.modelValue === '0' ? '' : String(props.modelValue)));
const normalize = (value: string): string | undefined => {
	const trimmed = value.trim();
	return trimmed === '' ? undefined : tryLosslessXinyiId(trimmed);
};

const onInput = (value: string) => {
	const normalized = normalize(value);
	emit('update:modelValue', normalized);
};

const onChange = (value: string) => emit('change', normalize(value));
</script>
