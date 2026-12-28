# HoURP 回归检查

按实际改动选取下列对照。记录两包来源修订、Unity 版本、图形 API、Quality / URP Asset、Renderer、Render Graph 或 Compatibility、相机类型及目标格式。涉及跨相机资源时连续观察两台相机和下一帧，单张最终截图无法区分请求、入队与实际写入。

## 场景与观察点

| 范围 | 对照输入 | 核对结果 |
| --- | --- | --- |
| Scene View AA | 同项目分屏，两个视图分别看不同高对比轮廓。FXAA 切 TAA，单独移动一个视图，再切回 MSAA | 模式共享，TAA 历史不串图。检查 `Temporal Anti-aliasing` 与实际采样数。关闭原生后处理时区分是否有 Ho 提供者接管 |
| 后处理分工 | 相机 A 命中 Ho，B 走原生，给原生 Volume 一个明显的 Bloom 或曝光变化。互换渲染次序 | [执行记录](../Documentation~/camera-and-post.md#按相机接管图像效果) 的 `revision` 更新。A 不再应用原生调色 LUT，B 仍生效。检查自定义 Pass 的输出及最终编码 |
| TAA Alpha | 普通 TAA、带 Alpha 的目标、移动轮廓和透明背景，分别启停 `useCurrentFrameAlpha` | 输出 Alpha 跟随当前帧覆盖，RGB 保持时域路径。单独观察 Alpha 通道，排除 STP、格式与 Alpha Processing 的影响 |
| 基础相机与离屏请求 | 在基础相机的开始回调中让 Renderer 数据失效，分别直接重建和嵌套一次单相机请求 | [帧数据归属检查](../Tests/Editor/CameraRendererLifetimeTests.cs) 验证重建前后的实例不同、外层输出为绿色、嵌套输出为红色。另用空缓存打开带平面反射的真实场景，再检查叠加相机和普通视图 |
| RenderTexture 裁边 | 非全屏相机视口，Render Scale 为 1 与 0.75，对照后处理后是否还有自定义 Pass | 中间视口按描述符从零开始，最终目标才应用 `pixelRect`。用四角标记检查缩放和偏移 |
| 请求局部性 | 同一 Base 相机和目标，有主灯、点灯、聚光灯及投影体，顺序提交 `All → MainLightOnly → None → All` | 比较实时阴影图、灯光贡献、目标恢复和最后一次结果。无实时附加灯切片时，接收端能处理图集条目缺失 |
| 阴影索引与队列 | 两台相机裁掉不同灯。材质分别进入常规透明队列和不透明队列，切换 Transparent Receive Shadows | 按相机核对索引及面掩码。图中生产者早于读取方，依赖指向正确队列。早期掩码不满足条件时不得沿用上一台相机的结果 |
| 渲染事件与资源 | 同事件分别入队生产、消费两个实例，使用 [Frame Data 示例](../Samples~/URPRenderGraphSamples/TextureReferenceWithFrameData/TextureRefRendererFeature.cs) 对照 | 排序对应入队次序，资源未被裁剪。常规透明绘制前的 `_BlitTexture` 不再引用活动颜色附件 |
| Rendering Layers | 仅一个 Feature 请求层纹理，另一个不请求，再打开 MSAA | 未请求功能不改变合并事件。需输出整数层纹理且 MSAA 大于 1 时核对 Depth Normal Prepass |
| 反射图集 | 保留探针实例，换同宽新 Cubemap，再换不同宽度。保持可见探针数不变 | 新内容可见，旧 mip 分配被回收。区分图集容量告警、内容未更新和分配错误 |

## 可复用检查

[RenderPassCullingTests](../Tests/Editor/RenderPassCullingTests.cs) 覆盖 Pass 剔除 API 和分配检查，[NativeRenderPassTests](../Tests/Editor/NativeRenderPassTests.cs) 覆盖原生 Pass 数量边界，[RuntimeTests](../Tests/Runtime/RuntimeTests.cs) 使用标准渲染请求检查色彩空间等基础行为。这些测试无法证明 `SingleCameraRequest.shadowMode`、透明队列依赖或 TAA Alpha 的实际成像结果。

变更同时触及两条后处理路径时，分别核对两后端。只在 Render Graph 提供的帧数据按图路径验证。没有可运行项目时可静态比对 C#、HLSL 及配置引用，明确记录尚未执行的编译、帧检查与设备条件。
