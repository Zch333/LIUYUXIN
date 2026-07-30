/**
 * 数字倒背（Digit Backward）范式音频引擎（BLUE.MD 10.7.2）。
 *
 * 🧠 数字倒背需要逐个播放数字（0-9），要求精确控制播放时序。
 * 本模块实现三级降级策略：
 *
 * 1. **Audio Buffer（首选）**：使用 Web Audio API + 预解码的真人发音资源，
 *    样本级调度精度，可记录精确的输出延迟
 * 2. **TTS（语音合成回退）**：使用 SpeechSynthesis API，各浏览器质量不一，
 *    但无需额外音频资源
 * 3. **Visual（视觉降级）**：用户听到的替代为"看到"（由调用方负责 UI），
 *    本模块提供固定的 320ms 节拍间隔
 *
 * 🎯 为什么需要降级？
 * - 部分学校/机构网络受限，无法下载音频资源
 * - 某些浏览器/设备不支持 AudioContext（如一些老旧的 IE）
 * - speechSynthesis 在某些 Linux 环境下不可用
 * - **训练不能因为音频不可用而中断** → 降级到 visual 仍可继续训练
 *
 * 📘 TypeScript 语法：
 * - `&&` 短路求值：`Ctx && digitUrls && ...` 只有所有条件都为 truthy 时才执行后续代码
 * - `Promise.all(array)` 等待所有 Promise 完成（并行等待），比逐个 await 快
 * - `Object.entries(obj)` 将对象转换为 `[key, value]` 键值对数组，便于遍历
 * - `as unknown as FooType` 双重断言：绕过 TypeScript 的类型检查，
 *   用于访问非标准 API（如 webkitAudioContext）
 * - `void ctx.close()` 的 `void` 运算符：明确表示我们故意忽略 await 的 Promise
 *
 * @see Web Audio API: https://developer.mozilla.org/en-US/docs/Web/API/Web_Audio_API
 * @see SpeechSynthesis: https://developer.mozilla.org/en-US/docs/Web/API/SpeechSynthesis
 */

/** 音频引擎模式：buffer（Web Audio 缓冲区）、tts（语音合成）、visual（视觉降级） */
export type AudioMode = 'buffer' | 'tts' | 'visual';

/**
 * 真人数字发音默认资源路径（保留项 #6）。
 * 约定文件名：`0.wav` … `9.wav`（WAV 与 MP3 均可；decodeAudioData 原生支持）。
 * 缺失时 createAudioEngine 自动降级 TTS → visual。
 */
export const DEFAULT_DIGIT_AUDIO_BASE = '/xinyi/audio/digits';

/** 构造 0-9 默认 URL 映射（与 public/xinyi/audio/digits/{0-9}.wav 对齐） */
export const buildDefaultDigitAudioUrls = (base = DEFAULT_DIGIT_AUDIO_BASE): Record<number, string> =>
	Object.fromEntries(Array.from({ length: 10 }, (_, d) => [d, `${base}/${d}.wav`])) as Record<number, string>;

/**
 * 音频引擎接口。
 *
 * @property mode - 当前引擎的工作模式
 * @property outputLatencyMs - 预估硬件输出延迟（毫秒），记录到 Trial 遥测
 * @property playDigit - 播放单个数字（0-9），返回调度的高精度时间戳
 * @property dispose - 释放音频资源（关闭 AudioContext、取消 TTS 等）
 */
export interface AudioEngine {
	mode: AudioMode;
	/** 预估硬件输出延迟（毫秒），写入 Trial 遥测 */
	outputLatencyMs: number;
	/** 播放单个数字（0-9），返回该次调度的高精度开始时间（performance.now 域）；
	 *  Promise 在可感知播放结束后 resolve，保证串行（前一个播完才播下一个） */
	playDigit: (digit: number) => Promise<number>;
	dispose: () => void;
}

/**
 * 探测音频能力（兼容旧的 canPlayAudio 名称）。
 *
 * 🧠 检查浏览器是否支持：
 * 1. AudioContext（标准 Web Audio API）
 * 2. webkitAudioContext（旧版 Safari/Chrome 前缀）
 * 3. speechSynthesis（语音合成 API）
 *
 * @returns 是否支持至少一种音频模式
 */
export const canPlayAudio = async (): Promise<boolean> => {
	const Ctx = window.AudioContext || (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
	if (Ctx) return true;
	return typeof window.speechSynthesis !== 'undefined';
};

/**
 * 加载并解码音频文件为 AudioBuffer。
 *
 * 📘 `fetch(url)` → `arrayBuffer()` → `decodeAudioData(raw)` 是 Web Audio API
 * 的标准三步加载流程。注意必须 await 每个步骤。
 *
 * @param ctx - AudioContext 实例
 * @param url - 音频资源 URL
 * @returns 解码后的 AudioBuffer
 */
const loadBuffer = async (ctx: AudioContext, url: string): Promise<AudioBuffer> => {
	const resp = await fetch(url);
	const raw = await resp.arrayBuffer();
	return await ctx.decodeAudioData(raw);
};

/**
 * Promise 化 setTimeout（等待指定毫秒数）。
 *
 * @param ms - 等待时长
 * @returns void Promise
 */
const waitMs = (ms: number) =>
	new Promise<void>((resolve) => {
		window.setTimeout(resolve, Math.max(0, ms));
	});

/**
 * 创建音频引擎。
 *
 * 🧠 初始化逻辑（三级降级）：
 * 第 1 步：检查能否用 AudioBuffer（需要 AudioContext 支持 + 提供 0-9 共 10 个音频资源）
 * 第 2 步：若不行，尝试 SpeechSynthesis TTS
 * 第 3 步：若还不行，返回 visual 降级引擎
 *
 * 📘 `ctx.state === 'suspended'` 时需主动调用 `ctx.resume()` 恢复上下文。
 * 浏览器自动策略要求 AudioContext 必须由用户手势触发创建/恢复。
 *
 * @param digitUrls - 数字 0-9 的真人发音音频资源 URL 映射（可空）
 * @returns 音频引擎实例
 */
export const createAudioEngine = async (digitUrls?: Record<number, string>): Promise<AudioEngine> => {
	const Ctx = window.AudioContext || (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
	// 未显式传入时尝试默认真人资产路径（#6）；加载失败则落入 TTS
	const resolvedUrls = digitUrls && Object.keys(digitUrls).length >= 10 ? digitUrls : buildDefaultDigitAudioUrls();

	// 方案 1：AudioBuffer 精确调度（需 0-9 全部资源）
	if (Ctx && Object.keys(resolvedUrls).length >= 10) {
		try {
			const ctx = new Ctx();
			if (ctx.state === 'suspended') await ctx.resume();
			const buffers: Record<number, AudioBuffer> = {};
			// 并行加载并解码所有数字的音频资源
			await Promise.all(
				Object.entries(resolvedUrls).map(async ([d, url]) => {
					buffers[Number(d)] = await loadBuffer(ctx, url);
				})
			);
			const latencySec = (ctx as AudioContext & { outputLatency?: number }).outputLatency ?? ctx.baseLatency ?? 0;
			let disposed = false;
			return {
				mode: 'buffer',
				outputLatencyMs: latencySec * 1000,
				playDigit: (digit: number) =>
					new Promise<number>((resolve) => {
						if (disposed) {
							resolve(performance.now());
							return;
						}
						const startAt = performance.now();
						const buf = buffers[digit];
						if (!buf) {
							resolve(startAt);
							return;
						}
						// 创建 BufferSource → 连接到音频输出 → 播放
						const src = ctx.createBufferSource();
						src.buffer = buf;
						src.connect(ctx.destination);
						src.onended = () => resolve(startAt); // 播放完成后 resolve
						src.start(ctx.currentTime); // 立即播放
					}),
				dispose: () => {
					disposed = true;
					void ctx.close(); // 关闭 AudioContext 释放资源
				},
			};
		} catch {
			/* 降落到 TTS */
		}
	}

	// 方案 2：speechSynthesis（TTS）—— 必须 await onend，否则倒背序列会叠音
	if (typeof window.speechSynthesis !== 'undefined') {
		let disposed = false;
		return {
			mode: 'tts',
			outputLatencyMs: 0,
			playDigit: (digit: number) =>
				new Promise<number>((resolve) => {
					if (disposed) {
						resolve(performance.now());
						return;
					}
					const startAt = performance.now();
					const u = new SpeechSynthesisUtterance(String(digit));
					u.lang = 'zh-CN'; // 中文发音
					u.rate = 0.85; // 语速略慢（0.85 倍），更适合青少年理解
					u.onend = () => resolve(startAt);
					u.onerror = () => resolve(startAt); // 错误不抛——静默降级
					window.speechSynthesis.cancel(); // 取消之前的未完成语音，防止重叠
					window.speechSynthesis.speak(u);
				}),
			dispose: () => {
				disposed = true;
				window.speechSynthesis.cancel();
			},
		};
	}

	// 方案 3：视觉降级 —— 调用方负责 UI 呈现，引擎仅提供节拍间隔
	return {
		mode: 'visual',
		outputLatencyMs: 0,
		playDigit: async () => {
			const startAt = performance.now();
			await waitMs(320); // 固定间隔 320ms ≈ 3 帧 @60Hz
			return startAt;
		},
		dispose: () => {},
	};
};
