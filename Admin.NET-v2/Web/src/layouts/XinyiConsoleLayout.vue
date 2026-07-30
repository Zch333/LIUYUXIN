<template>
	<div class="xinyi-console-layout">
		<XinyiWatermark :text="watermark" />
		<slot />
	</div>
</template>

<script lang="ts" setup name="XinyiConsoleLayout">
import XinyiWatermark from '/@/components/xinyi/Watermark.vue';

defineProps<{ watermark: string }>();
</script>

<style scoped>
.xinyi-console-layout {
	position: relative;
	display: flex;
	flex-direction: column;
	gap: 12px;
	padding: 12px;
}
</style>
