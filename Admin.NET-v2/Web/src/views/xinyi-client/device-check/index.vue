<template>
	<ClientLayout>
		<XinyiSection title="设备检测" subtitle="训练前确认浏览器、屏幕、全屏、键盘、音频和网络状态。">
			<template #actions>
				<el-button icon="ele-Refresh" :loading="checking" @click="runChecks">重新检测</el-button>
				<el-button v-auth="'xinyi:client:view'" type="primary" icon="ele-Check" :disabled="!isPassed" :loading="submitting" @click="submit">提交检测</el-button>
			</template>

			<el-alert v-if="!isPassed" class="mb16" type="warning" :closable="false" title="请按下方未通过项调整后重新检测。键盘项需要在当前页面按一次指定按键。" />
			<el-alert v-else class="mb16" type="success" :closable="false" title="设备检测已通过，可以提交并继续今日任务。" />

			<el-table :data="checkRows" border>
				<el-table-column prop="name" label="检测项" width="140" />
				<el-table-column label="状态" width="100" align="center">
					<template #default="{ row }">
						<el-tag :type="row.ok ? 'success' : 'warning'">{{ row.ok ? '通过' : '待处理' }}</el-tag>
					</template>
				</el-table-column>
				<el-table-column prop="detail" label="结果" min-width="260" />
			</el-table>

			<div class="keyboard-panel">
				<div class="keyboard-title">必需按键</div>
				<div class="key-list">
					<el-tag v-for="key in requiredKeys" :key="key" :type="pressedKeys.has(key) ? 'success' : 'info'">{{ key }}</el-tag>
				</div>
			</div>

			<div class="calib-panel mt16">
				<div class="keyboard-title">视角校准（可选，提升刺激尺寸一致性）</div>
				<el-tag :type="calibration?.source === 'card' ? 'success' : 'info'" style="margin-bottom: 8px">
					{{ calibration?.source === 'card' ? `已校准 ${calibration.pixelsPerMm.toFixed(3)} px/mm` : '未校准（可跳过）' }}
				</el-tag>
				<CardCalibration @done="onCalibrationDone" />
			</div>

			<el-alert class="mt16" type="info" :closable="false" title="训练结果仅用于训练反馈和研究观察，不构成医学诊断。" />
		</XinyiSection>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientDeviceCheck">
import { computed, onMounted, onUnmounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import { useRouter } from 'vue-router';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import CardCalibration from '/@/training-engine/components/CardCalibration.vue';
import { loadCalibration, saveCalibration, type CalibrationSnapshot } from '/@/training-engine/core/calibration';
import { clientApi } from '/@/api/xinyi';

const router = useRouter();
const checking = ref(false);
const submitting = ref(false);
const networkChecked = ref(false);
type DeviceCheckConfig = {
	requiredKeys?: string[];
	minWidth?: number;
	minHeight?: number;
	recommendBrowsers?: string[];
};
const config = ref<DeviceCheckConfig>({});
const requiredKeys = ref<string[]>(['Space', 'KeyJ', 'KeyK']);
const pressedKeys = reactive(new Set<string>());
const calibration = ref<CalibrationSnapshot | null>(loadCalibration());
const result = reactive({
	browser: '',
	os: '',
	screen: '',
	dpr: 1,
	fullscreenSupported: false,
	screenOk: false,
	keyboardOk: false,
	audioOk: false,
	online: navigator.onLine,
	networkLatencyMs: 0,
	fpsEstimate: 0,
});

const onCalibrationDone = (snapshot: CalibrationSnapshot) => {
	calibration.value = snapshot;
	saveCalibration(snapshot);
	ElMessage.success(snapshot.source === 'card' ? '视角校准已保存' : '已标记为未校准');
};

const browserName = () => {
	const ua = navigator.userAgent;
	if (ua.includes('Edg/')) return 'Edge';
	if (ua.includes('Chrome/')) return 'Chrome';
	if (ua.includes('Firefox/')) return 'Firefox';
	if (ua.includes('Safari/')) return 'Safari';
	return 'Unknown';
};

interface NavigatorWithUserAgentData extends Navigator {
	userAgentData?: { platform?: string };
}

interface WindowWithWebkitAudio extends Window {
	webkitAudioContext?: typeof AudioContext;
}

const osName = () => (navigator as NavigatorWithUserAgentData).userAgentData?.platform || navigator.platform || 'Unknown';

const estimateFps = () =>
	new Promise<number>((resolve) => {
		let frames = 0;
		const start = performance.now();
		const tick = () => {
			frames += 1;
			const elapsed = performance.now() - start;
			if (elapsed >= 500) {
				resolve(Math.round((frames * 1000) / elapsed));
				return;
			}
			requestAnimationFrame(tick);
		};
		requestAnimationFrame(tick);
	});

const checkAudio = async () => {
	const AudioContextCtor = window.AudioContext || (window as WindowWithWebkitAudio).webkitAudioContext;
	if (!AudioContextCtor) return false;
	const ctx = new AudioContextCtor();
	try {
		if (ctx.state === 'suspended') {
			await Promise.race([ctx.resume(), new Promise((resolve) => window.setTimeout(resolve, 400))]);
		}
		return ctx.state === 'running';
	} finally {
		await ctx.close().catch(() => undefined);
	}
};

const measureNetwork = async () => {
	const start = performance.now();
	await clientApi.deviceConfig();
	return Math.round(performance.now() - start);
};

const applyStaticChecks = () => {
	const minWidth = Number(config.value?.minWidth ?? 1280);
	const minHeight = Number(config.value?.minHeight ?? 720);
	result.browser = browserName();
	result.os = osName();
	result.screen = `${window.innerWidth}x${window.innerHeight}`;
	result.dpr = Number(window.devicePixelRatio || 1);
	result.fullscreenSupported = !!document.fullscreenEnabled;
	result.screenOk = window.innerWidth >= minWidth && window.innerHeight >= minHeight;
	result.keyboardOk = requiredKeys.value.every((key) => pressedKeys.has(key));
	result.online = navigator.onLine || networkChecked.value;
};

const runChecks = async () => {
	checking.value = true;
	try {
		config.value = await clientApi.deviceConfig();
		requiredKeys.value = config.value?.requiredKeys ?? requiredKeys.value;
		applyStaticChecks();
		const [latency, fps, audioOk] = await Promise.all([measureNetwork(), estimateFps(), checkAudio().catch(() => false)]);
		result.networkLatencyMs = latency;
		networkChecked.value = true;
		result.fpsEstimate = fps;
		result.audioOk = audioOk;
		applyStaticChecks();
	} finally {
		checking.value = false;
	}
};

const onKeyDown = (event: KeyboardEvent) => {
	if (requiredKeys.value.includes(event.code)) pressedKeys.add(event.code);
	applyStaticChecks();
	if (!result.audioOk) {
		checkAudio()
			.then((ok) => {
				if (ok) result.audioOk = true;
			})
			.catch(() => undefined);
	}
};

const isPassed = computed(
	() =>
		result.fullscreenSupported &&
		result.screenOk &&
		result.keyboardOk &&
		result.audioOk &&
		result.online &&
		networkChecked.value &&
		result.networkLatencyMs >= 0 &&
		result.networkLatencyMs <= 2000 &&
		result.fpsEstimate >= 30
);

const resultLevel = computed(() => (isPassed.value ? 'Passed' : 'Failed'));

const checkRows = computed(() => [
	{ name: '浏览器', ok: config.value?.recommendBrowsers?.includes(result.browser) ?? true, detail: `${result.browser} / ${result.os}` },
	{ name: '屏幕尺寸', ok: result.screenOk, detail: `${result.screen}，要求不低于 ${config.value?.minWidth ?? 1280}x${config.value?.minHeight ?? 720}` },
	{ name: '全屏支持', ok: result.fullscreenSupported, detail: result.fullscreenSupported ? '浏览器支持全屏 API' : '当前浏览器不支持全屏 API' },
	{ name: '键盘响应', ok: result.keyboardOk, detail: `已确认 ${pressedKeys.size}/${requiredKeys.value.length} 个必需按键` },
	{ name: '音频能力', ok: result.audioOk, detail: result.audioOk ? 'AudioContext 可用' : '请点击重新检测并允许浏览器音频上下文启动' },
	{ name: '网络状态', ok: result.online && result.networkLatencyMs <= 2000, detail: result.online ? `在线，接口延迟 ${result.networkLatencyMs}ms` : '当前离线' },
	{ name: '帧率估计', ok: result.fpsEstimate >= 30, detail: `${result.fpsEstimate || 0} FPS` },
]);

const submit = async () => {
	if (!isPassed.value) {
		ElMessage.warning('设备检测未通过，请调整后重新检测');
		return;
	}
	submitting.value = true;
	try {
		await clientApi.submitDeviceCheck({
			resultLevel: resultLevel.value,
			browser: result.browser,
			os: result.os,
			screen: result.screen,
			dpr: result.dpr,
			fullscreenSupported: result.fullscreenSupported,
			audioOk: result.audioOk,
			networkLatencyMs: result.networkLatencyMs,
			fpsEstimate: result.fpsEstimate,
			rawJson: JSON.stringify({
				...result,
				requiredKeys: requiredKeys.value,
				pressedKeys: Array.from(pressedKeys),
				config: config.value,
				calibration: calibration.value,
			}),
		});
		ElMessage.success('设备检测已提交');
		router.push('/xinyi/client/today');
	} finally {
		submitting.value = false;
	}
};

onMounted(() => {
	window.addEventListener('keydown', onKeyDown);
	runChecks();
});

onUnmounted(() => {
	window.removeEventListener('keydown', onKeyDown);
});
</script>

<style scoped>
.mb16 {
	margin-bottom: 16px;
}

.mt16 {
	margin-top: 16px;
}

.keyboard-panel {
	margin-top: 16px;
}

.keyboard-title {
	margin-bottom: 8px;
	font-weight: 600;
}

.key-list {
	display: flex;
	flex-wrap: wrap;
	gap: 8px;
}
</style>
