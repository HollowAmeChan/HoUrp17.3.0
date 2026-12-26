# 相机抗锯齿与后处理

判断一台相机实际走哪条路径，先区分 AA 请求、后处理是否执行、图像效果由谁提供。Scene View 菜单记录请求，`HoPostProcessingDiagnostics` 记录该相机最近一次进入原生后处理阶段的状态。

## 场景视图抗锯齿

Scene View 顶部的 **URP** 工具栏提供「抗锯齿」下拉菜单。模式和质量写入用户的 `EditorPrefs`，多个场景视图共用选择。各视图分别持有运动数据与 TAA 历史，游戏相机继续读自己的 `UniversalAdditionalCameraData`。

| 模式 | 实际条件 |
| --- | --- |
| 关闭 | 不为场景视图请求 MSAA 或后处理 AA |
| MSAA | 使用当前 URP Asset 的采样数，要求大于 1 且 Renderer 支持 MSAA。不会同时选择其他三种 AA |
| 快速近似（FXAA） | 新用户默认值。无需历史。升级时旧 Scene View MSAA 开关为开启的用户保留 MSAA |
| 亚像素形态（SMAA） | 可单设低、中、高，默认高 |
| 时域抗锯齿（TAA） | 可单设极低到极高五档，默认高。静止时可勾「始终刷新（TAA 才能收敛）」让活动视图继续累积 |

**菜单有选择但边缘没变**　原生路径下，FXAA、SMAA 和 TAA 依赖 `Effects → Post Processing`。菜单只报告原生开关状态。Ho 接管生效时管线会为当前相机保留后处理阶段，即使原生开关关闭，也应查实际执行记录。

**TAA 不累积**　[相机启用条件](../Runtime/FrameData/UniversalCameraData.cs) 同时要求后处理开启、有历史容器、相机目标为单采样、Renderer 支持运动矢量，且相机未启用动态分辨率。Overlay 相机及具有非空相机栈的 Base 相机也会退出 TAA。固定 Render Scale 和动态分辨率分开判断。`始终刷新` 只增加重绘机会，无法绕过这些条件。

## 按相机接管图像效果

活跃的 `ScriptableRendererFeature` 实现 [IHoPostProcessingProvider](../Runtime/IHoPostProcessingProvider.cs)，通过 `ReplacesBuiltinPostProcessing(Camera camera)` 声明接管。管线在相机 Volume 更新后查询当前 Renderer，任一活跃提供者返回 `true` 即置位 `UniversalCameraData.useHoPostProcessing`。

- **管线保留**　后处理阶段、满足条件的抗锯齿与升采样、必要的输出颜色转换和显示编码。
- **由扩展负责**　曝光、调色、Bloom、景深等图像效果。接管后管线跳过原生调色 LUT 和原生 Uber 图像效果。接口只决定分工，扩展自己的图像 Pass 仍需按相机条件入队。
- **按相机排查**　Base、Overlay、Scene View 和单独提交的渲染请求分别检查。原生相机开关、Volume 覆盖以及 Feature 是否活跃可能给出不同信号。

在相机完成渲染后，以下片段可用于比较两帧。`camera` 为实际渲染的 `UnityEngine.Camera`，需要 `UnityEngine.Rendering.Universal` 命名空间。

```csharp
if (HoPostProcessingDiagnostics.TryGet(camera, out var p))
{
    UnityEngine.Debug.Log(
        $"{camera.name} #{p.revision} {p.backend} Ho={p.hoOnly} " +
        $"LUT={p.nativeColorLut} AA={p.antialiasing} TAA={p.temporalAA}");
}
```

| 信号 | 解读 |
| --- | --- |
| `revision` 未更新或查询失败 | 当前相机可能没进入记录点。记录有容量限制，旧值不能当作本帧证据 |
| `hoOnly=true`、`nativeColorLut=false` | 接管条件成立。还需在帧中确认自定义效果 Pass 确实写入目标 |
| `antialiasing=TemporalAntiAliasing`、`temporalAA=false` | 已请求 TAA，执行条件未满足。对照相机栈、采样数、历史和运动矢量 |
| `backend=RenderGraph` | 按输出路径查最终 Pass 或 `Ho Post: AA Resolve (No Built-in Effects)`。直接进入最终输出时可以没有单独的复制 Pass |
| `backend=Compatibility` | 查 [兼容路径](../Runtime/Passes/PostProcessPass.cs) 的最终材质与输出关键字，`nativeColorLut` 在这里反映原生分工标记 |

## 透明输出与缩放

**普通 TAA 的 Alpha**　对带 Alpha 的离屏目标，可让 RGB 延续时域累积，Alpha 使用当前帧中心样本的覆盖率。启用中心滤波时取滤波后的 Alpha，最终限制在 0 到 1。适合对照移动发梢、衣物轮廓等半透明边缘。以下 `cameraData` 指 `UniversalAdditionalCameraData`。

```csharp
cameraData.taaSettings.useCurrentFrameAlpha = true;
```

[该字段](../Runtime/TemporalAA.cs) 默认关闭且不序列化，需在相机配置阶段设置。它只改变 [TemporalAA.hlsl](../Shaders/PostProcessing/TemporalAA.hlsl) 中启用 `_ENABLE_ALPHA_OUTPUT` 的分支。原生后处理还需允许 URP Asset 的 **Alpha Processing**，Ho 接管同样要求目标格式本身提供 Alpha。STP 和外部升采样器走各自的解析路径。

**缩放中间目标**　Render Graph 中，写入 RenderTexture 的相机若在后处理之后仍有自定义 Pass，最后一台相机也可能先写中间纹理。中间目标视口从原点覆盖 `cameraTargetDescriptor` 尺寸，最终目标才应用相机 `pixelRect`。出现裁边或偏移时，对照 [ScaleViewport](../Runtime/Passes/PostProcessPassRenderGraph.cs) 和自定义 Pass 的目标尺寸，分别验证 1.0 与非 1.0 的 Render Scale。

相关源码见 [Scene View 菜单](../Editor/SceneViewAntialiasingToolbar.cs)、[视图状态](../Runtime/SceneViewAntialiasing.cs) 与 [相机初始化](../Runtime/UniversalRenderPipeline.cs)。离屏请求的额外控制见 [单相机请求与阴影数据](shadows.md)。
