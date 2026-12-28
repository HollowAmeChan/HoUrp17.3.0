# Ho Universal Render Pipeline 17.3.0

基于 Unity URP 17.3.0 维护的渲染管线，面向 **Unity 6000.3**。HoShader 与 HoUrpExtension 共用这套管线的相机后处理、Render Graph 阴影数据和材质接口。

- **视口与输出**　Scene View 独立抗锯齿，按相机接管图像效果并保留 AA 与最终输出，单相机离屏请求可限制实时阴影。
- **渲染扩展**　同事件按入队顺序排序，按相机公布附加灯阴影切片，对透明和不透明队列分别声明屏幕阴影读取。

先安装 [HoURP Config 17.0.3](https://github.com/HollowAmeChan/HoUrpConfig17.0.3)，再从 [Releases](https://github.com/HollowAmeChan/HoUrp17.3.0/releases) 安装管线。包 ID 保留 `com.unity.render-pipelines.universal`。具体接口以所选发行批次为准。

[使用手册](Documentation~/index.md) · [研发索引](https://github.com/HollowAmeChan/HoUrp17.3.0/blob/main/docs/README.md) · [维护技能](https://github.com/HollowAmeChan/HoUrp17.3.0/blob/main/.agents/skills/ho-urp-rendering/SKILL.md)

**[下载 AI 技能](https://github.com/HollowAmeChan/HoUrp17.3.0/releases/latest)**　解压同页的 `HoUrp17.3.0-Skills-v*.zip`，将 `ho-urp-rendering` 文件夹复制到项目根目录的 `.agents/skills/`。

上游 Universal Render Pipeline 由 Unity Technologies 提供。保留 [许可](LICENSE.md) 与 [第三方声明](Third%20Party%20Notices.md)。
