---
name: ho-urp-rendering
description: 定位或修改 HoURP 的相机后处理、Scene View 抗锯齿、离屏阴影请求与 Render Graph 依赖，排查首次启动反射嵌套时相机数据丢失、透明队列错读、附加灯切片错位或材质扩展接入异常。
---

# 维护 HoURP 渲染路径

先确认项目解析的管线与 Config 来源、Unity 版本、Renderer、相机类型、图形 API 和目标纹理。相同的 `17.3.0` 可能来自不同批次。查 [源码索引](../../../docs/README.md)，从复现条件选取一条路径。

- **AA、叠色或 Alpha**　用同一台相机的 `HoPostProcessingDiagnostics.TryGet` 比较 `revision`、`hoOnly`、`nativeColorLut` 和 `temporalAA`。追到 Volume 更新后的提供者判断，再查实际后处理后端。区分普通 TAA 与 STP、目标格式与输出许可、缩放中间目标与最终视口。见 [相机手册](../../../Documentation~/camera-and-post.md)。
- **预剔除缺少相机数据**　按[反射相机与主相机的帧数据](../../../Documentation~/renderer-features.md#反射相机与主相机的帧数据)记录 `beginCameraRendering` 前后、嵌套请求结束和预剔除时的相机、Renderer 实例、帧容器与目标。相同 Renderer 索引也可能换实例。检查 Base 相机是否在回调和 `UpdateVolumeFramework` 之后重新取当前 Renderer，再创建 `UniversalCameraData`。
- **离屏阴影或错灯**　先区分 `StandardRequest` 与 `SingleCameraRequest`。从剔除前的请求跟到 `CreateShadowData`、图集发布、绘制读取。`Rank`、`VisibleLightIndex` 与 `ShaderLightIndex` 分别核对，条目缺失可能是有效结果。按 [阴影数据](../../../Documentation~/shadows.md) 验证实际接收队列。
- **Pass 缺失、提前或资源回读**　核对 Renderer 选择、Feature 实际激活、事件和入队顺序，再查 Pass 读写与裁剪。不要靠导入全部全局纹理绕过缺失依赖。提前接收路径返回 false 时保留正常路径，避免复用上一台相机的句柄。见 [扩展手册](../../../Documentation~/renderer-features.md)。
- **平台灯数或头文件缺失**　定位 `ShaderOptions` 所属程序集、`Input.hlsl` 的 Config 引用和项目实际解析的配置包，区分单物体灯数与相机预算。

首次导入或进入播放才报错时，用独立副本分别跑空缓存首开与重开，保留第一条异常和回调顺序。用 [CameraRendererLifetimeTests](../../../Tests/Editor/CameraRendererLifetimeTests.cs) 在外层 `StandardRequest` 的首次回调里触发 Renderer 重建，分别有、无嵌套 `SingleCameraRequest`。确认实例确实改变，再读回外层绿色和嵌套红色目标。重建没有发生、只验证无异常或只测暖启动都无法覆盖原故障。涉及相机栈时另测实际 Overlay 配置。

从 [回归矩阵](../../../docs/validation.md) 选与改动对应的对照，优先提供同场景、同视角的输入差异和帧证据。报告实际验证过的后端、相机及输出。只有源码时明确静态结论和待采集的帧，不将上游基础测试当成 Ho 渲染结果。

## 验收后清理

- 需要临时产物时，新建本任务独占的目录，登记路径和借用方，交付另存。只读排查不删文件。
- 保留可复现基线、相机与平台设置、关键帧和必要的 GPU 取证。等所有后端及跨进程回归结束，再清重复抓帧和临时 Player。
- 只按登记清单逐项核对真实绝对路径、目录内容、跨对话交接、任务队列、进程和锁。路径越界、涉及符号链接或目录联接、混有外来文件或未交付改动、仍在用或归属不清时跳过。进程退出不代表借用结束。不要停其他任务或清扫共享目录。
- 验收通过、确认交付不依赖临时目录且所有借用方已释放后，直接删除本轮独占且不再需要的临时工程及缓存、逐帧图和验证视频。保留正式工程、源文件、恢复备份和用户指定内容。待复核或验收未过时保留现场。清后复查交付引用，简述结果及跳过原因。
