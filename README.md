# Unity Snow Cover Tool · 给任意模型加雪

一个 Unity 编辑器工具：**选中模型 → 一键加雪**。  
不修改原模型的材质和贴图——工具会在模型网格上复制一层「雪壳（Snow Shell）」，用透明 URP Shader 只画朝上的积雪，随时可以一键移除。

> Unity Editor Tool to add procedural snow caps to any static mesh in URP projects.  
> Non-destructive: it duplicates each mesh as a transparent snow shell, so the original materials/textures stay untouched.

![snow preview](docs/preview.png)

## 功能特性

- 任意静态模型（树、石头、木柴堆、建筑……）都能加雪，多选、父子层级一起处理
- 只覆盖朝上的表面，积雪厚度沿法线外扩，边缘由世界空间噪声打散，不规则更自然
- 雪壳接收 URP 主光、阴影与球谐环境光
- 共享一份材质，窗口滑杆实时调节所有雪壳
- 支持 `Ctrl+Z` 撤销；可「移除选中模型的雪」或「移除整个场景的雪」
- 不依赖任何第三方插件 / 贴图

## 环境要求

- Unity：2022.3 LTS 及以上（在 **Unity 6.3 LTS / 6000.3.20f1** 实测）
- 渲染管线：**URP**（Universal Render Pipeline，实测 URP 17.3）
- 仅适用于静态 `MeshRenderer`；`SkinnedMeshRenderer` 会被跳过
- Built-in 渲染管线不支持

## 安装

把本仓库的 `Editor/` 和 `Shaders/` 两个文件夹直接复制到你的 Unity 工程 `Assets/` 下任意位置即可，例如：

```
Assets/SnowCoverTool/
├── Editor/
│   ├── SnowCoverTool.cs
│   └── SnowCoverLauncher.cs   (可选，命令行/快捷方式自动弹窗用)
└── Shaders/
    ├── SnowShellURP.shader
    └── SnowCoverURP.shader    (可选：直接给木柴堆这类单贴图模型换材质的方案)
```

Unity 编译完成后，菜单栏会出现 **Tools → 雪覆盖工具 (Snow Cover Tool)**。

## 使用方法

1. 打开菜单 `Tools → 雪覆盖工具 (Snow Cover Tool)`
2. 在 Hierarchy 里选中要加雪的模型（可多选）
3. 点 **「给选中模型加雪」**
4. 拖动滑杆调参数，实时预览
5. 还原：点「移除选中模型的雪」或「移除整个场景的雪」

### 参数

| 参数 | 说明 | 建议 |
|---|---|---|
| Snow Amount 雪量 | 积雪整体不透明度 | 0.9 ~ 1.0 |
| Snow Slope Threshold 坡度阈值 | 法线朝上程度达到多少才积雪，越小雪盖得越深 | 0.2 厚雪 / 0.6 仅顶面薄雪 |
| Snow Softness 边缘柔和 | 雪边过渡宽度 | 0.15 ~ 0.25 |
| Noise Scale 噪声密度 | 雪边不规则图案的频率 | 1 ~ 4 |
| Noise Strength 噪声强度 | 雪边不规则程度 | 0.25 ~ 0.4 |
| Shell Offset 雪层厚度 | 雪壳沿法线向外扩出的距离（世界单位） | 0.005 ~ 0.03 |
| Cast Shadows 投射阴影 | 雪壳是否投射阴影 | 默认关闭 |

## 工作原理

- `SnowCoverTool` 遍历选中物体下所有 `MeshRenderer`，在每个网格下创建一个名为 `SnowShell_Auto_<原名>` 的子物体，克隆它的 Mesh 并挂上 `SnowShell_Auto` 材质。
- `SnowShellURP.shader` 是透明队列的 URP Shader：顶点沿世界法线向外偏移 `_ShellOffset`；片元用世界法线 `y` 分量加两层 Value Noise 计算遮罩，只保留朝上的部分；颜色受主光（含阴影）和环境光照明。
- 所有雪壳共用 `Assets/.../SnowShell_Auto.mat`，在工具窗口中调参即实时写入该材质。
- `SnowCoverURP.shader` 是另一个思路：直接给单一贴图模型的材质换 Shader，在着色器里按法线混合雪色（不增加几何体）。木柴堆示例用的是这个方案。
- 可选组件 `SnowCoverLauncher.cs` 支持两种自动打开方式：命令行参数 `-openSnowTool`，或在 `Library/SnowToolRequest.txt` 出现时自动弹出工具窗口（配合桌面快捷方式使用）。

## 已知限制

- 仅 `MeshRenderer`（静态网格），`SkinnedMeshRenderer` 会跳过并在 Console 提示
- 仅 URP；透明雪壳不写深度，会被其它透明物体按队列排序
- 雪壳克隆网格会增加一定 Draw Call（每个原网格多一个 Renderer）；可把多个雪壳合并或使用 GPU Instancing 优化
- 雪边噪声按世界坐标 XZ 采样，移动的物体会出现「雪在表面滑动」的效果（静态场景无影响）
- 使用本工具请保留 `.meta` 文件（GUID 已固定，确保材质引用不丢）

## 文件说明

| 文件 | 说明 |
|---|---|
| `Editor/SnowCoverTool.cs` | 编辑器窗口 + 加雪/移除逻辑（核心） |
| `Editor/SnowCoverLauncher.cs` | 可选：命令行/请求文件自动弹窗 |
| `Shaders/SnowShellURP.shader` | 透明雪壳 Shader（通用方案） |
| `Shaders/SnowCoverURP.shader` | 单材质覆盖雪 Shader（材质方案） |

## License

本仓库未附带开源许可证，默认保留所有权利（All rights reserved）。
