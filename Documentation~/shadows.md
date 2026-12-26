# 单相机请求与阴影数据

相机请求控制本次生成哪些实时阴影。Render Graph 扩展可查询实际进入图集的附加灯，再按接收材质的绘制队列声明纹理读取。三者分属请求、图集发布和表面绘制阶段。

## 单相机阴影请求

使用 `UniversalRenderPipeline.SingleCameraRequest` 单独渲染一台 Base 相机。`shadowMode` 只限制本次实时阴影，保留相机、管线资产及灯光原有设置。`RenderPipeline.StandardRequest` 没有此字段。

| `SingleCameraShadowMode` | 本次请求 |
| --- | --- |
| `All`（默认） | 继承管线与相机允许的实时阴影。不会启用已关闭的光源或阴影 |
| `MainLightOnly` | 跳过附加灯实时阴影，仍保留附加灯光照。主灯本身需要支持投影 |
| `None` | 在剔除前将阴影距离置零，跳过实时阴影图。烘焙光照仍可能包含明暗信息 |

以下片段使用 `UnityEngine.Rendering` 和 `UnityEngine.Rendering.Universal`。`camera` 为 Base 相机，`target` 为有效的 `RenderTexture`。

```csharp
var request = new UniversalRenderPipeline.SingleCameraRequest
{
    destination = target,
    shadowMode = SingleCameraShadowMode.MainLightOnly
};
if (RenderPipeline.SupportsRenderRequest(camera, request))
    RenderPipeline.SubmitRenderRequest(camera, request);
```

单相机路径更新目标相机的 Volume，忽略相机栈中的 Overlay。单独提交 Overlay 会被跳过。2D 目标的 mip 0 可直接渲染，指定其他 mip、数组切片或 Cubemap 面时可能使用临时纹理，并要求平台支持相应复制操作。扩展读取 `UniversalCameraData.requestedShadowMode` 或 `CameraData.requestedShadowMode` 获知请求值，实际可用阴影仍需检查该帧资源。

实现见 [ProcessRenderRequests 与 CreateShadowData](../Runtime/UniversalRenderPipeline.cs)。对照验证可将同一相机依次按 `All → MainLightOnly → None → All` 输出，比较主灯和附加灯阴影 Pass，确认最后一次恢复项目原有结果。

## 附加灯阴影图集

在 Universal Renderer 的常规 Render Graph 路径中，附加灯投影 Pass 记录后才有可查询的切片。将依赖查询的自定义 Pass 放在 `RenderPassEvent.AfterRenderingShadows` 或之后。数据属于**当前相机、当前图的记录期**。未分配有效切片、使用空阴影图或请求禁用附加灯阴影时，数据项可能不存在。

在 `RecordRenderGraph` 中按发布顺序查找当前可见灯，可采用以下写法。示例的 `frameData` 是当前相机的 `ContextContainer`。

```csharp
if (!frameData.Contains<AdditionalLightShadowAtlasData>())
    return;

var atlas = frameData.Get<AdditionalLightShadowAtlasData>();
var lights = frameData.Get<UniversalLightData>().visibleLights;
for (int rank = 0; rank < atlas.Count; ++rank)
{
    var entry = atlas[rank];
    var light = lights[entry.VisibleLightIndex].light;
    UnityEngine.Debug.Log($"{light} first={entry.FirstShadowSlice} " +
        $"count={entry.ShadowSliceCount} mask=0x{entry.ShadowSliceMask:X}");
}
```

| 字段 | 用途 |
| --- | --- |
| `Count`、`Rank` | 获得实时切片的灯数及其发布次序，点灯多面仍只算一盏 |
| `VisibleLightIndex` | 回查本相机 `UniversalLightData.visibleLights` |
| `ShaderLightIndex` | 原生附加阴影参数索引，可用 `TryGetByShaderLightIndex` 反查。仅在 `UsesForwardLightIndices` 为真时兼作 Forward 系列的全局附加灯索引 |
| `FirstShadowSlice`、`ShadowSliceCount` | 原生 world-to-shadow 切片表的起点及已接收的连续条数 |
| `ShadowSliceMask` | 聚光灯使用第 0 位，点灯按 Cubemap 面索引置位。不能从灯型直接推定六面都可读 |

[图集条目](../Runtime/FrameData/AdditionalLightShadowAtlasData.cs) 只描述索引。实际采样仍需声明对 `UniversalResourceData.additionalShadowsTexture` 的读取。不要跨相机缓存索引或 `TextureHandle`。发布条件见 [AdditionalLightsShadowCasterPass](../Runtime/Passes/AdditionalLightsShadowCasterPass.cs)。

## 按绘制队列声明屏幕阴影

[Core.hlsl](../ShaderLibrary/Core.hlsl) 定义 `HO_URP_SCREEN_SHADOW_ABI 1`，向材质标识该接口。宏只能说明编译时接入了管线，无法证明当前相机已产出可采样纹理。

| 接收面在哪里绘制 | 写入方在相应 DrawObjects 记录前登记 |
| --- | --- |
| 常规透明队列 | `frameData.GetOrCreate<HoTransparentShadowDrawData>().RegisterTexture(handle)` |
| 使用混合但进入不透明队列的表面 | `frameData.GetOrCreate<HoTransparentShadowDrawData>().RegisterOpaqueQueueTexture(handle)` |

[登记方法](../Runtime/FrameData/HoTransparentShadowDrawData.cs) 过滤无效句柄，分队列去重。[DrawObjects](../Runtime/Passes/DrawObjectsPass.cs) 在对应阶段声明只读依赖。生产 Pass 仍负责创建纹理、实际写入以及材质所需的绑定。两阶段都需要时分别登记，且资源必须赶在最早读取前产出。

**不透明队列的提前接收**　先调用 [UniversalRenderer.TryGetEarlyTransparentShadowLayerMask](../Runtime/UniversalRenderer.cs)。Renderer 必须与相机对应，启用 **Transparent Receive Shadows**，采用前向路径，Depth Priming 设为 Disabled，未使用 GPU 遮挡剔除，且默认模板状态未启用。Prepass 与 Opaque 层掩码分别和相机 Culling Mask 相交后必须相同、非空。返回 `false` 时不能依赖这条提前绘制路径，不能把零掩码当作全部层。

若阴影只在透明队列丢失，继续查 [透明阶段的资源边界](renderer-features.md#透明阶段的资源边界)。
