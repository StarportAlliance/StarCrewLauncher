### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|--------------------
SCL001 | Architecture | Error | 禁止新增接口白名单外的接口
SCL002 | Architecture | Error | Shared 不依赖 Features、Shell、Platform
SCL003 | Architecture | Error | ViewModel 不依赖 Microsoft.UI.Xaml
SCL004 | Architecture | Error | Feature 之间不互引 Page 或 ViewModel
SCL005 | Architecture | Error | 禁止直接 new 页面类
SCL006 | Architecture | Error | XAML 代码隐藏不直接引用数据库、HttpClient 或 Process
SCL007 | Architecture | Error | 禁止 #pragma，压制统一写 GlobalSuppressions.cs
SCL008 | Architecture | Error | XAML 只用 x:Bind，禁用 Binding
SCL009 | Architecture | Error | Frame 必须开启 ClipToBounds
SCL010 | Architecture | Error | ContentDialog 统一经 ContentDialogFactory 创建
SCL011 | Architecture | Error | Page 重写 OnNavigatedTo 必须调用 Bindings.Update
