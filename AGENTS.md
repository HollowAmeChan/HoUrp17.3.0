# HoUrp17.3.0 任务入口

[当前手册](Documentation~/index.md) · [研发工作区](docs/README.md) · [四仓目录约定](https://github.com/HollowAmeChan/HoUnityTools/blob/master/docs/repository-layout.md)

本仓库持有管线与相机行为。着色器的全局编译常量由 HoURP Config 维护，渲染扩展和材质在 HoShader。按项目实际锁定的三份包核对，不要把场景差异直接归到管线。

## 按任务选择技能

| 技能 | 适用范围 |
| --- | --- |
| [HoURP 渲染管线](.agents/skills/ho-urp-rendering/SKILL.md) | 检查相机抗锯齿、离屏阴影请求及 Render Graph 的资源依赖。 |

## 维护边界

- `Documentation~/` 保存用户与 AI 共用的现行功能、数据格式、依赖和排错依据。按安装包的 `version_info.json` 确认版本，界面或数据契约变化时同时更新手册。
- `docs/` 保存设计、研究与验证。引用计划时标出当前源码已经实现的范围。
- `.agents/skills/<name>/` 保存任务操作、可复用脚本与协议参考。新技能使用独立名称和 `SKILL.md`，在本页链接，直接引用已有手册。
- 在仓库根目录运行 `python -m unittest discover -s .github/tests -v` 验证发布与文档契约。其他验证见[工作索引](docs/README.md)。
- 新增或迁移技能时，把「验收后清理」写进各自的 `SKILL.md`，确保单独安装也能区分交付、回退依赖和任务独占的临时产物。跨对话借用结束前保留现场。
