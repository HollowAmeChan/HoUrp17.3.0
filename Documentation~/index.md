---
uid: urp-index
---

# HoURP 17.3 · 渲染管线手册

HoURP 在 Unity 的 Universal Renderer 上提供相机级后处理接管、Scene View 抗锯齿、阴影切片查询和分队列纹理依赖。HoShader 负责材质，HoUrpExtension 提供配套渲染扩展。具体效果取决于项目安装的功能、实际使用的 Renderer 和当前相机的 Volume 栈。

## 按任务查接口

| 任务 | 入口 | 可观察结果 |
| --- | --- | --- |
| [调试视口边缘与运动](camera-and-post.md#场景视图抗锯齿) | Scene View → URP → 抗锯齿 | 五种互斥模式，TAA 按视图保留历史 |
| [隔离原生调色与 Ho 后处理](camera-and-post.md#按相机接管图像效果) | `IHoPostProcessingProvider`、`HoPostProcessingDiagnostics` | 保留相机 AA、缩放及显示编码，绕过原生调色 LUT 和图像效果 |
| [为透明输出保留当前帧覆盖率](camera-and-post.md#透明输出与缩放) | `TemporalAA.Settings.useCurrentFrameAlpha` | 普通 TAA 的 RGB 继续累积，Alpha 可单独使用当前帧 |
| [控制离屏渲染成本](shadows.md#单相机阴影请求) | `UniversalRenderPipeline.SingleCameraRequest.shadowMode` | 当前请求继承全部、仅主灯、关闭实时阴影三选一 |
| [读取附加灯阴影切片](shadows.md#附加灯阴影图集) | `AdditionalLightShadowAtlasData` | 从图集发布顺序回查可见灯索引、切片范围与点灯面掩码 |
| [连接透明接收面](shadows.md#按绘制队列声明屏幕阴影) | `HoTransparentShadowDrawData` | 分别建立透明绘制与不透明队列中混合材质的读取依赖 |
| [开发 Renderer Feature](renderer-features.md) | Renderer Data、`EnqueuePass`、Rendering Layers | 控制实际启用条件、排序、依赖和反射探针图集更新 |

## 项目接入

| 包 | 包 ID | 依赖 |
| --- | --- | --- |
| [HoURP Config 17.0.3](https://github.com/HollowAmeChan/HoUrpConfig17.0.3/blob/main/Documentation~/index.md) | `com.unity.render-pipelines.universal-config` | SRP Core 17.3.0 |
| [HoURP 17.3.0](../package.json) | `com.unity.render-pipelines.universal` | SRP Core 与 Shader Graph 17.3.0，另需显式提供 Config |

使用 Unity **6000.3**。在 Package Manager 选择 `Install package from tarball`，先安装 [Config 的 .tgz](https://github.com/HollowAmeChan/HoUrpConfig17.0.3/releases)，再安装 [管线的 .tgz](https://github.com/HollowAmeChan/HoUrp17.3.0/releases)。两包沿用 Unity 原包 ID，已有同 ID 依赖时检查实际解析的来源。管线清单省略了 Config 依赖，但运行时程序集与 [Input.hlsl](../ShaderLibrary/Input.hlsl) 仍引用它。出现 `ShaderOptions` 缺失或生成头找不到时，优先核对 Config。

**资产选择**　现有工程对照 Graphics 默认管线、当前 Quality 的覆盖、管线资产的 Renderer 列表及相机 Renderer。新工程可用 `Assets → Create → Rendering → URP Asset (with Universal Renderer)` 创建管线与 Renderer Data，再挂所需 Feature。只安装包不会替换工程里的管线资产或给相机自动添加效果。

## 版本与上游

以 [version_info.json](../version_info.json) 的发布标签和源提交区分 Ho 批次，源码显示 `dev` 时核对实际修订。`17.3.0` 是包版本。**对照 `v20261127-183454`**，本手册覆盖的 Volume 控制标题、TAA 当前帧 Alpha、缩放中间目标修正和单相机阴影请求均属于该标签之后的主线增量。对旧包编写扩展前先检查对应字段。

Unity 上游资料保留 [用户手册](https://docs.unity3d.com/Manual/urp/urp-introduction.html)、[脚本 API 入口](api_index.md) 与 [URP 在线 API](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@latest/index.html?subfolder=/api/index.html)。在线 API 随上游更新，本文所列 Ho 扩展以安装包源码为准。
