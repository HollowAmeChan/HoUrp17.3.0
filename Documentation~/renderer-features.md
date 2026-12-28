# Renderer Feature 与资源依赖

在实际使用的 **Renderer Data → Add Renderer Feature** 选择功能。运行时先按相机和 Volume 决定是否入队，再由 `RenderPassEvent` 与入队顺序确定位置。Render Graph 还需要独立的资源声明。

## 功能缺失或没有启用框

| 现象 | 判断依据 |
| --- | --- |
| 搜不到 Feature | [添加菜单](../Editor/ScriptableRendererFeatureProvider.cs) 过滤非公开、抽象、开放泛型与标记废弃的类型。核对支持的 Renderer、禁止重复添加属性和现有实例。菜单按显示名排序，显示名可由属性指定 |
| 标题只有折叠箭头 | `DisallowMultipleRendererFeature.volumeControlsActivation` 为真时，[Renderer Data 编辑器](../Editor/ScriptableRendererDataEditor.cs) 隐藏启用框。到对应 Volume Override 检查参数、相机 Volume Layer Mask 和实际权重 |
| 已挂载但无 Pass | 检查 `isActive`、当前相机类型与功能自己的入队条件。标题属性只改变编辑器呈现，无法替代运行时检查或自动创建 Volume |
| 后处理叠色或没有原生 Bloom | 按相机查看 [HoPostProcessingDiagnostics](camera-and-post.md#按相机接管图像效果)，核对提供者和图像 Pass 是否使用相同的启用条件 |

## 反射相机与主相机的帧数据

在 \`beginCameraRendering\` 回调中请求离屏反射时，Unity 可能在回调期间重建 Renderer。即使相机的 Renderer 索引相同，实例也可能改变。[基础相机的渲染路径](../Runtime/UniversalRenderPipeline.cs) 在回调和 Volume 更新之后重新解析 Renderer，并在该实例的帧容器上创建相机数据。扩展应使用当前回调提供的相机和当前 Pass 的 \`ContextContainer\`，不要跨相机缓存帧数据。

若首次打开场景时在 \`OnCameraPreCull\` 读取 \`UniversalCameraData\` 失败，记录主视图与嵌套视图的相机、Renderer 实例及各自的输出目标。用空缓存和再次打开两种条件比较。首个读取失败的 Feature 只能说明错误被发现的位置。

## 同一渲染事件的次序

[ScriptableRenderer](../Runtime/ScriptableRenderer.cs) 优先比较 `renderPassEvent`，相同事件再比较 `EnqueuePass` 的调用顺序。依赖前一个结果时，保证生成在先、消费在后。不同事件的次序仍由事件值决定。

```csharp
produce.renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
consume.renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
renderer.EnqueuePass(produce);
renderer.EnqueuePass(consume);
```

`produce` 和 `consume` 使用不同的 Pass 实例，入队序号保存在实例上。相同事件只确定排序。生产者写入的纹理还要作为消费者的输入，供图编译器判断生命周期和裁剪。参见随包 [TextureReferenceWithFrameData](../Samples~/URPRenderGraphSamples/TextureReferenceWithFrameData/TextureRefRendererFeature.cs) 示例。

## 透明阶段的资源边界

在常规 Render Graph 路径中，`BeforeRenderingTransparents` 的自定义 Pass 结束后，管线通过 `Reset Blit Texture Global` 将 `_BlitTexture` 绑定到黑纹理，随后绘制透明物体。常规透明 DrawObjects 只声明所需资源，避免将当前颜色附件经残留的全局 Blit 绑定再次当作输入。

- **透明材质采样变黑**　给跨 Pass 结果分配专用纹理与绑定名。自定义消费 Pass 用 `UseTexture` 声明读取。屏幕阴影使用[分队列登记](shadows.md#按绘制队列声明屏幕阴影)。
- **同一纹理既读又写**　检查 `activeColorTexture` 与输入句柄是否指向同一附件。全屏处理可写到独立目标，再替换后续颜色引用。参考 [BlitAndSwapColor](../Samples~/URPRenderGraphSamples/BlitWithMaterial/BlitAndSwapColorRendererFeature.cs)。
- **另一台相机读到旧图**　把本次结果存入 `ContextContainer` 的相机帧数据。记录时重新取得 `TextureHandle`，在 `ContextItem.Reset()` 清空引用。

实现见 [UniversalRendererRenderGraph](../Runtime/UniversalRendererRenderGraph.cs) 与 [DrawObjectsPass](../Runtime/Passes/DrawObjectsPass.cs)。这些句柄和声明属于 Render Graph。Compatibility 路径需要各自的目标设置与执行逻辑。

## Rendering Layers 与探针

**意外出现 Depth Normal Prepass**　[RenderingLayerUtils](../Runtime/RenderingLayerUtils.cs) 只合并活跃且 `RequireRenderingLayers` 返回真的 Feature。请求之间取较早的事件和较大的掩码位宽，项目层数也会影响位宽。需要输出 Rendering Layers 时，MSAA 大于 1 会把原定在 Opaque 的整数掩码输出移到 Depth Normal Prepass。该方法属于管线内部接口。

**反射探针仍显示旧环境**　启用反射图集的集群路径按探针实例缓存。更换 Cubemap 或改变宽度会回收旧 mip 分配并重新申请。同一纹理的内容更新还会检查 `updateCount` 与 HDR 数据，编辑器额外检查内容哈希。复现时保留同一个探针，更换两张内容明显不同、分辨率相同的贴图，再改变分辨率，分别排查缓存与图集容量。见 [ReflectionProbeManager](../Runtime/ReflectionProbeManager.cs)。
