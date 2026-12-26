# HoURP 研发索引

[当前手册](../Documentation~/index.md) 按项目任务列出可用能力。实现变动从下表选择相机、资源或扩展入口，再按 [回归检查](validation.md) 选择能区分故障的场景。AI 维护入口为 [ho-urp-rendering](../.agents/skills/ho-urp-rendering/SKILL.md)。

## 改动落点

| 问题 | 从哪里追 | 要同时核对的边界 |
| --- | --- | --- |
| Scene View 模式、分屏或切换管线后残留 | [Toolbar](../Editor/SceneViewAntialiasingToolbar.cs) → [SceneViewCameraStates](../Runtime/SceneViewAntialiasing.cs) → [相机初始化](../Runtime/UniversalRenderPipeline.cs) | 偏好按用户保存，历史与运动数据按相机保存。检查 [运动矩阵](../Runtime/Passes/MotionVectorRenderPass.cs) 与 [Native Render Pass 采样数](../Runtime/NativeRenderPass.cs) |
| TAA、透明边缘或 Alpha 失效 | [相机条件](../Runtime/FrameData/UniversalCameraData.cs) → [TemporalAA](../Runtime/TemporalAA.cs) → [着色器](../Shaders/PostProcessing/TemporalAA.hlsl) | 两条后处理路径的材质参数、`_ENABLE_ALPHA_OUTPUT`、当前帧 Alpha 与 RGB 历史分开检查 |
| Volume、重复调色、输出编码 | [提供者与诊断](../Runtime/IHoPostProcessingProvider.cs) → [Renderer](../Runtime/ScriptableRenderer.cs) → [Render Graph](../Runtime/Passes/PostProcessPassRenderGraph.cs) / [Compatibility](../Runtime/Passes/PostProcessPass.cs) | 同时检查 [图路径](../Runtime/UniversalRendererRenderGraph.cs) 与 [兼容路径](../Runtime/UniversalRenderer.cs) 的 LUT 创建条件和中间目标 |
| 同事件次序或多余预通道 | [入队与排序](../Runtime/ScriptableRenderer.cs)、[Pass 状态](../Runtime/Passes/ScriptableRenderPass.cs)、[Rendering Layers](../Runtime/RenderingLayerUtils.cs) | 独立 Pass 实例、事件、实际入队次序、图资源依赖分别确认 |
| 单相机离屏投影异常 | [ProcessRenderRequests](../Runtime/UniversalRenderPipeline.cs) → `RenderSingleCameraInternal` → `CreateShadowData` | 核对 `UniversalCameraData.Reset` 默认值、[CameraData 映射](../Runtime/UniversalRenderPipelineCore.cs) 和投影剔除 |
| 附加灯错位、透明阴影丢失 | [图集发布](../Runtime/Passes/AdditionalLightsShadowCasterPass.cs) → [切片数据](../Runtime/FrameData/AdditionalLightShadowAtlasData.cs) → [队列登记](../Runtime/FrameData/HoTransparentShadowDrawData.cs) → [DrawObjects](../Runtime/Passes/DrawObjectsPass.cs) | `ShaderLightIndex` 与 `VisibleLightIndex` 分开，按实际绘制队列登记。材质端标识见 [Core.hlsl](../ShaderLibrary/Core.hlsl) |
| 反射图集错位或设备灯数异常 | [探针管理](../Runtime/ReflectionProbeManager.cs)、[灯光缓冲](../Runtime/ForwardLights.cs)、[Input.hlsl](../ShaderLibrary/Input.hlsl) | 对照 [Config 分档与布局](https://github.com/HollowAmeChan/HoUrpConfig17.0.3/blob/main/Documentation~/light-budget.md)，区分图集分配与平台上限 |

## 版本与维护

- [上游 CHANGELOG](../CHANGELOG.md) 保留 Unity 的包版本历史。[发布说明](../.github/RELEASING.md) 对应 Ho 日期发行流程。定位差异时用 [版本信息](../version_info.json) 和实际源提交。
- 以 `v20261127-183454` 为旧包对照点。后续主线增加 Volume 控制标题、TAA 独立 Alpha 和单相机阴影模式，修正后处理后仍有 Pass 时的中间纹理视口。移植前结合目标源码核对符号和调用点。
- [Renderer Feature 与资源依赖](../Documentation~/renderer-features.md) 记录当前对外可用的扩展方式。新增跨包接口时，把公开入口、生命周期、缺失时的处理方式和至少一个可观察的验收结果一起更新。
