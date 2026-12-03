# 踩坑日志

项目开发中遇到的真实问题。
默认不新增。只有连续多轮排查才定位到病根的坑才值得记，且必须经用户批准后写入。

## 构建与打包

- MSIX 不支持 `zh-Hans-CN`：`DefaultLanguage` 只能回退 `zh-Hans`，真实默认语言由 `RealDefaultLanguage` 和 `ForceDefaultResourceLanguage` target 转写。
- VS 资源编辑器每次保存 `.resw` 都会重写 `Microsoft ResX Schema` 头部注释，不需要理睬，门禁会豁免。
- 实例安装先写 `<根>/.staging/<名>`，写完元数据后同盘 `Directory.Move` 到 `<根>/<名>`；`.staging` 在启动时整体清理，不能移到实例根以外，跨卷 Move 会失败。

## WinUI / XAML

- `ThemeResource` 不会刷新已创建的元素：改字体、改强调色都要自己遍历视觉树改本地值，或强制切一次 `RequestedTheme` 让子树重新解析。同一轮内切回不产生中间渲染，按帧合并，否则拖拽取色会反复全树重解析。强调色写在 `Application.Resources` 顶层键覆盖主题字典，且只对当前生效主题写，切换主题时要重算。
- `Message` 与 `IsOpen` 绑同一校验结果时，退场先更新 `Message` 再切 `IsOpen`：`Closing` 里 `Message` 已被清空，退场动画要用缓存的上一条文案回填，否则文字会比动画先消失。
- `InfoBadge.Value` 只接受 `Int32`；文本标签走 `FrameworkElement.Tag`，默认模板只渲染 Value，因此要换成 `ContentPresenter`。
- `Frame` 会复用旧 ViewModel 参数，从其他页返回后 `OnNavigatedTo` 里的 `Bindings.Update()` 必须保留，否则绑定与开关状态不生效。
- `Frame` 默认模板只有 `ContentPresenter`，不裁剪内容：`SlideNavigationTransitionInfo` 的出场页会越过帧边界，盖在侧栏上方而不是收进侧栏。承载滑动转场的 `Frame` 都要开 `ui:UIElementExtensions.ClipToBounds`。

## 窗口与输入

- 最小窗口尺寸是物理像素，不随 DPI 缩放。
- 首屏要等 `Frame` 进视觉树再 `Navigate`，构造器里导航会被静默丢弃。
- `FocusState.Programmatic` 会在键盘输入后被强制改写成 `Keyboard`，所以用 `Pointer`。
- 输入框失焦只在窗口根节点统一处理，并要 `handledEventsToo`；鼠标松开时 `TextBox` 会经 TSF/RichEdit 把焦点抢回去，需要再兜一次；点击位置仍属于该控件自身时不抢焦点。

## UI 控件

- 代码创建的 `ContentDialog` 必须显式指定默认样式，否则模板不展开、入场动画丢失。
- `NumberBox` 清空时给 `NaN`：视图模型里对应属性保持 `double` 同型，`NaN` 视为未提交，落库前取整并夹取；失焦时才把空输入判为 `NaN` 并把显示值拉回已保存值。
- `IFilePickerService.AttachHostWindow` 必须先挂宿主窗口句柄，否则选择框不弹在当前窗口前。

## 外部进程与协议

- StarDepotDownloader 走 `--json` NDJSON 协议；非 JSON 行（trace 等）直接忽略。
- `ProcessRunner`：进程退出后读取任务会读到 EOF，必须 `await` 两个 pump 才不丢行；取消时先强杀整棵进程树，
  再最多等 5 秒退出；取消时读取随之中断，进程已释放流时抛的异常要吞掉。
- 日志里出现的账号名必须过 `LogRedaction`；二维码只进内存与界面，不落盘。
