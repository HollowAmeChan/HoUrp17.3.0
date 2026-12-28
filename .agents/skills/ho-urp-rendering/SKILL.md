---
name: ho-urp-rendering
description: 定位或修改 HoURP 的相机后处理、Scene View 抗锯齿、离屏阴影请求与 Render Graph 依赖，排查透明队列错读、附加灯切片错位或材质扩展接入异常。
---

# 维护 HoURP 渲染路径

先确认项目解析的管线与 Config 来源、Unity 版本、Renderer、相机类型、图形 API 和目标纹理。相同的 `17.3.0` 可能来自不同批次。查 [源码索引](../../../docs/README.md)，从复现条件选取一条路径。

- **AA、叠色或 Alpha**　用同一台相机的 `HoPostProcessingDiagnostics.TryGet` 比较 `revision`、`hoOnly`、`nativeColorLut` 和 `temporalAA`。追到 Volume 更新后的提供者判断，再查实际后处理后端。区分普通 TAA 与 STP、目标格式与输出许可、缩放中间目标与最终视口。见 [相机手册](../../../Documentation~/camera-and-post.md)。
- **预剔除缺少相机数据**　核对 [反射相机与主相机的帧数据](../../../Documentation~/renderer-features.md#反射相机与主相机的帧数据)。同时记录外层与嵌套请求开始、结束时的 Renderer 实例。首次导入和再次打开都测，确认每台相机写入自己的目标。
- **离屏阴影或错灯**　先区分 `StandardRequest` 与 `SingleCameraRequest`。从剔除前的请求跟到 `CreateShadowData`、图集发布、绘制读取。`Rank`、`VisibleLightIndex` 与 `ShaderLightIndex` 分别核对，条目缺失可能是有效结果。按 [阴影数据](../../../Documentation~/shadows.md) 验证实际接收队列。
- **Pass 缺失、提前或资源回读**　核对 Renderer 选择、Feature 实际激活、事件和入队顺序，再查 Pass 读写与裁剪。不要靠导入全部全局纹理绕过缺失依赖。提前接收路径返回 false 时保留正常路径，避免复用上一台相机的句柄。见 [扩展手册](../../../Documentation~/renderer-features.md)。
- **平台灯数或头文件缺失**　定位 `ShaderOptions` 所属程序集、`Input.hlsl` 的 Config 引用和项目实际解析的配置包，区分单物体灯数与相机预算。

从 [回归矩阵](../../../docs/validation.md) 选与改动对应的对照，优先提供同场景、同视角的输入差异和帧证据。报告实际验证过的后端、相机及输出。只有源码时明确静态结论和待采集的帧，不将上游基础测试当成 Ho 渲染结果。
