using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace StarCrewLauncher.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ArchitectureRulesAnalyzer : DiagnosticAnalyzer
{
    private const string RootNamespace = "StarportAlliance.StarCrewLauncher";
    private const string Category = "Architecture";

    private static readonly ImmutableHashSet<string> AllowedInterfaces = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "INavigationService",
        "INotificationService",
        "IFilePickerService",
        "IBackdropSupport"
    );

    private static readonly Regex LegacyBindingRegex = new Regex(
        @"\{Binding(?=[\s}])",
        RegexOptions.CultureInvariant
    );

    private static readonly DiagnosticDescriptor RuleNoExtraInterface = Create(
        "SCL001",
        "禁止新增接口白名单外的接口",
        "禁止声明接口「{0}」：接口仅限导航、通知、文件选择、背景材质四个白名单，禁止为可测性拆接口"
    );

    private static readonly DiagnosticDescriptor RuleSharedNotDependUpper = Create(
        "SCL002",
        "Shared 不依赖上层模块",
        "Shared 不得引用上层类型或命名空间「{0}」（仅允许引用 Shared 内部与基础运行库）"
    );

    private static readonly DiagnosticDescriptor RuleViewModelNoXaml = Create(
        "SCL003",
        "ViewModel 不依赖 XAML",
        "ViewModel「{0}」不得引用 Microsoft.UI.Xaml 类型或命名空间「{1}」，请改用纯数据或字符串并由视图层转换"
    );

    private static readonly DiagnosticDescriptor RuleNoCrossFeatureView = Create(
        "SCL004",
        "Feature 之间不互引 Page 或 ViewModel",
        "Feature「{0}」不得引用 Feature「{2}」的「{1}」，跨模块跳转请走导航服务"
    );

    private static readonly DiagnosticDescriptor RuleNoNewPage = Create(
        "SCL005",
        "禁止直接 new 页面类",
        "禁止直接 new「{0}」页面实例，页面创建请统一交给导航服务"
    );

    private static readonly DiagnosticDescriptor RuleCodeBehindClean = Create(
        "SCL006",
        "XAML 代码隐藏不引用业务基础设施",
        "代码隐藏文件不得直接使用「{0}」，请把数据库、网络请求或子进程逻辑放到 ViewModel / Service"
    );

    private static readonly DiagnosticDescriptor RuleNoPragma = Create(
        "SCL007",
        "禁止散落 #pragma",
        "禁止在源码中使用 #pragma 压制警告，统一在 GlobalSuppressions.cs 登记并写明理由"
    );

    private static readonly DiagnosticDescriptor RuleXamlOnlyXBind = Create(
        "SCL008",
        "XAML 只用 x:Bind",
        "禁止使用 {Binding}，请改用 {x:Bind} 并正确设置 Mode"
    );

    private static readonly DiagnosticDescriptor RuleFrameClip = Create(
        "SCL009",
        "Frame 必须开启 ClipToBounds",
        "Frame「{0}」必须设置 ui:UIElementExtensions.ClipToBounds=\"True\" 防止页面切换动画溢出圆角"
    );

    private static readonly DiagnosticDescriptor RuleDialogFactory = Create(
        "SCL010",
        "ContentDialog 走工厂创建",
        "禁止绕过 ContentDialogFactory 直接 new ContentDialog，否则容易漏设默认弹窗样式"
    );

    private static readonly DiagnosticDescriptor RuleNavigatedBindings = Create(
        "SCL011",
        "OnNavigatedTo 必须刷新绑定",
        "重写 OnNavigatedTo 时必须调用 Bindings.Update()，否则导航复用页面时绑定不刷新"
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(
            RuleNoExtraInterface,
            RuleSharedNotDependUpper,
            RuleViewModelNoXaml,
            RuleNoCrossFeatureView,
            RuleNoNewPage,
            RuleCodeBehindClean,
            RuleNoPragma,
            RuleXamlOnlyXBind,
            RuleFrameClip,
            RuleDialogFactory,
            RuleNavigatedBindings
        );

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInterface, SyntaxKind.InterfaceDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeUsingDirective, SyntaxKind.UsingDirective);
        context.RegisterSyntaxNodeAction(
            AnalyzeObjectCreation,
            SyntaxKind.ObjectCreationExpression,
            SyntaxKind.ImplicitObjectCreationExpression
        );
        context.RegisterSyntaxNodeAction(
            AnalyzeSimpleName,
            SyntaxKind.IdentifierName,
            SyntaxKind.GenericName
        );
        context.RegisterSyntaxNodeAction(
            AnalyzeMemberAccess,
            SyntaxKind.SimpleMemberAccessExpression
        );
        context.RegisterSyntaxNodeAction(AnalyzeNavigatedTo, SyntaxKind.MethodDeclaration);
        context.RegisterCompilationAction(AnalyzePragmasAndXaml);
    }

    private static DiagnosticDescriptor Create(string id, string title, string message) =>
        new DiagnosticDescriptor(
            id,
            title,
            message,
            Category,
            DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: title
        );

    private static void AnalyzeInterface(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not InterfaceDeclarationSyntax declaration)
        {
            return;
        }

        string name = declaration.Identifier.ValueText;
        if (!AllowedInterfaces.Contains(name))
        {
            context.ReportDiagnostic(
                Diagnostic.Create(RuleNoExtraInterface, declaration.Identifier.GetLocation(), name)
            );
        }
    }

    private static void AnalyzeUsingDirective(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not UsingDirectiveSyntax usingDirective || usingDirective.Name is null)
        {
            return;
        }

        string target = usingDirective.Name.ToString();
        string? ns = GetNamespaceName(context.Node);

        if (IsUnderNamespace(ns, RootNamespace + ".Shared") && IsUpperLayerNamespace(target))
        {
            context.ReportDiagnostic(
                Diagnostic.Create(RuleSharedNotDependUpper, usingDirective.GetLocation(), target)
            );
            return;
        }

        if (
            target.StartsWith("Microsoft.UI.Xaml", StringComparison.Ordinal)
            && ContainsViewModelType(context.Node.SyntaxTree, context.CancellationToken)
        )
        {
            string? containingType = FindEnclosingTypeName(
                context.Node.SyntaxTree,
                context.CancellationToken
            );
            context.ReportDiagnostic(
                Diagnostic.Create(
                    RuleViewModelNoXaml,
                    usingDirective.GetLocation(),
                    containingType ?? "ViewModel",
                    target
                )
            );
            return;
        }

        string path = context.Node.SyntaxTree.FilePath ?? string.Empty;
        if (
            path.EndsWith(".xaml.cs", StringComparison.OrdinalIgnoreCase)
            && target.StartsWith("Microsoft.Data.Sqlite", StringComparison.Ordinal)
        )
        {
            context.ReportDiagnostic(
                Diagnostic.Create(RuleCodeBehindClean, usingDirective.GetLocation(), target)
            );
        }
    }

    private static void AnalyzeObjectCreation(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not ExpressionSyntax expression)
        {
            return;
        }

        if (
            context.SemanticModel.GetTypeInfo(expression, context.CancellationToken).Type
            is not INamedTypeSymbol named
        )
        {
            return;
        }

        string typeNs = named.ContainingNamespace?.ToDisplayString() ?? string.Empty;
        string? enclosingNs = GetNamespaceName(context.Node);
        string? enclosingType = GetEnclosingTypeName(context.Node);

        if (
            IsUnderNamespace(enclosingNs, RootNamespace + ".Shared")
            && IsUpperLayerNamespace(typeNs)
        )
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    RuleSharedNotDependUpper,
                    expression.GetLocation(),
                    named.ToDisplayString()
                )
            );
        }

        if (
            enclosingType is not null
            && enclosingType.EndsWith("ViewModel", StringComparison.Ordinal)
            && typeNs.StartsWith("Microsoft.UI.Xaml", StringComparison.Ordinal)
        )
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    RuleViewModelNoXaml,
                    expression.GetLocation(),
                    enclosingType,
                    named.ToDisplayString()
                )
            );
        }

        if (
            named.Name.EndsWith("Page", StringComparison.Ordinal)
            && typeNs.StartsWith(RootNamespace, StringComparison.Ordinal)
        )
        {
            context.ReportDiagnostic(
                Diagnostic.Create(RuleNoNewPage, expression.GetLocation(), named.Name)
            );
        }

        string path = context.Node.SyntaxTree.FilePath ?? string.Empty;
        if (path.EndsWith(".xaml.cs", StringComparison.OrdinalIgnoreCase))
        {
            if (typeNs.StartsWith("Microsoft.Data.Sqlite", StringComparison.Ordinal))
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        RuleCodeBehindClean,
                        expression.GetLocation(),
                        named.ToDisplayString()
                    )
                );
            }
            else if (
                typeNs == "System.Net.Http"
                && (named.Name == "HttpClient" || named.Name == "SocketsHttpHandler")
            )
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(RuleCodeBehindClean, expression.GetLocation(), named.Name)
                );
            }
        }

        if (
            named.Name == "ContentDialog"
            && typeNs == "Microsoft.UI.Xaml.Controls"
            && !string.Equals(enclosingType, "ContentDialogFactory", StringComparison.Ordinal)
        )
        {
            context.ReportDiagnostic(
                Diagnostic.Create(RuleDialogFactory, expression.GetLocation())
            );
        }
    }

    private static void AnalyzeSimpleName(SyntaxNodeAnalysisContext context)
    {
        string identifier = context.Node is SimpleNameSyntax simpleName
            ? simpleName.Identifier.ValueText
            : string.Empty;
        if (
            identifier.Length == 0
            || (
                !identifier.EndsWith("Page", StringComparison.Ordinal)
                && !identifier.EndsWith("ViewModel", StringComparison.Ordinal)
            )
        )
        {
            return;
        }

        string? sourceNs = GetNamespaceName(context.Node);
        string featurePrefix = RootNamespace + ".Features.";
        if (sourceNs is null || !sourceNs.StartsWith(featurePrefix, StringComparison.Ordinal))
        {
            return;
        }

        string sourceFeature = FirstSegment(sourceNs.Substring(featurePrefix.Length));
        if (sourceFeature.Length == 0)
        {
            return;
        }

        if (
            context.SemanticModel.GetSymbolInfo(context.Node, context.CancellationToken).Symbol
            is not INamedTypeSymbol target
        )
        {
            return;
        }

        string targetNs = target.ContainingNamespace?.ToDisplayString() ?? string.Empty;
        if (
            !targetNs.StartsWith(featurePrefix, StringComparison.Ordinal)
            || (
                !target.Name.EndsWith("Page", StringComparison.Ordinal)
                && !target.Name.EndsWith("ViewModel", StringComparison.Ordinal)
            )
        )
        {
            return;
        }

        string targetFeature = FirstSegment(targetNs.Substring(featurePrefix.Length));
        if (targetFeature.Length == 0 || sourceFeature == targetFeature)
        {
            return;
        }

        context.ReportDiagnostic(
            Diagnostic.Create(
                RuleNoCrossFeatureView,
                context.Node.GetLocation(),
                sourceFeature,
                target.Name,
                targetFeature
            )
        );
    }

    private static void AnalyzeMemberAccess(SyntaxNodeAnalysisContext context)
    {
        string path = context.Node.SyntaxTree.FilePath ?? string.Empty;
        if (!path.EndsWith(".xaml.cs", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (
            context.SemanticModel.GetSymbolInfo(context.Node, context.CancellationToken).Symbol
            is not { ContainingType: { } type }
        )
        {
            return;
        }

        string typeNs = type.ContainingNamespace?.ToDisplayString() ?? string.Empty;
        bool isSqlite = typeNs.StartsWith("Microsoft.Data.Sqlite", StringComparison.Ordinal);
        bool isHttpClient =
            typeNs == "System.Net.Http"
            && (type.Name == "HttpClient" || type.Name == "SocketsHttpHandler");
        bool isProcess = typeNs == "System.Diagnostics" && type.Name == "Process";
        if (isSqlite || isHttpClient || isProcess)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(RuleCodeBehindClean, context.Node.GetLocation(), type.Name)
            );
        }
    }

    private static void AnalyzeNavigatedTo(SyntaxNodeAnalysisContext context)
    {
        if (
            context.Node is not MethodDeclarationSyntax method
            || method.Identifier.ValueText != "OnNavigatedTo"
            || !method.Modifiers.Any(m => m.IsKind(SyntaxKind.OverrideKeyword))
        )
        {
            return;
        }

        if (
            context.SemanticModel.GetDeclaredSymbol(method, context.CancellationToken)
                is not IMethodSymbol symbol
            || !InheritsPage(symbol.ContainingType)
        )
        {
            return;
        }

        bool hasBindingsUpdate = method
            .DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>()
            .Any(ma =>
                ma.Name.Identifier.ValueText == "Update" && IsBindingsExpression(ma.Expression)
            );

        if (!hasBindingsUpdate)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(RuleNavigatedBindings, method.Identifier.GetLocation())
            );
        }
    }

    private static void AnalyzePragmasAndXaml(CompilationAnalysisContext context)
    {
        foreach (SyntaxTree tree in context.Compilation.SyntaxTrees)
        {
            string path = tree.FilePath ?? string.Empty;
            if (path.EndsWith("GlobalSuppressions.cs", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            SyntaxNode root = tree.GetRoot(context.CancellationToken);
            foreach (SyntaxTrivia trivia in root.DescendantTrivia(descendIntoTrivia: true))
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                if (
                    trivia.IsKind(SyntaxKind.PragmaWarningDirectiveTrivia)
                    || trivia.IsKind(SyntaxKind.PragmaChecksumDirectiveTrivia)
                )
                {
                    context.ReportDiagnostic(
                        Diagnostic.Create(RuleNoPragma, Location.Create(tree, trivia.Span))
                    );
                }
            }
        }

        foreach (AdditionalText file in context.Options.AdditionalFiles)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            string path = file.Path ?? string.Empty;
            if (
                !path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase)
                || path.IndexOf("\\obj\\", StringComparison.OrdinalIgnoreCase) >= 0
                || path.IndexOf("\\bin\\", StringComparison.OrdinalIgnoreCase) >= 0
                || path.IndexOf("/obj/", StringComparison.OrdinalIgnoreCase) >= 0
                || path.IndexOf("/bin/", StringComparison.OrdinalIgnoreCase) >= 0
            )
            {
                continue;
            }

            SourceText? text = file.GetText(context.CancellationToken);
            if (text is null)
            {
                continue;
            }

            string content = text.ToString();
            foreach (Match match in LegacyBindingRegex.Matches(content))
            {
                TextSpan span = new TextSpan(match.Index, match.Length);
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        RuleXamlOnlyXBind,
                        Location.Create(path, span, text.Lines.GetLinePositionSpan(span))
                    )
                );
            }

            XDocument document;
            try
            {
                document = XDocument.Parse(content, System.Xml.Linq.LoadOptions.SetLineInfo);
            }
            catch (XmlException)
            {
                continue;
            }

            foreach (
                XElement frame in document.Descendants().Where(e => e.Name.LocalName == "Frame")
            )
            {
                bool hasClip = frame
                    .Attributes()
                    .Any(a =>
                        (
                            a.Name.LocalName == "ClipToBounds"
                            || a.Name.LocalName.EndsWith(".ClipToBounds", StringComparison.Ordinal)
                        ) && string.Equals(a.Value, "True", StringComparison.Ordinal)
                    );
                if (hasClip)
                {
                    continue;
                }

                Location location = Location.None;
                if (
                    frame is IXmlLineInfo lineInfo
                    && lineInfo.HasLineInfo()
                    && lineInfo.LineNumber - 1 < text.Lines.Count
                )
                {
                    TextLine line = text.Lines[lineInfo.LineNumber - 1];
                    int start = Math.Min(
                        line.Start + Math.Max(0, lineInfo.LinePosition - 1),
                        line.End
                    );
                    int length = Math.Min("Frame".Length, Math.Max(0, line.End - start));
                    TextSpan span = new TextSpan(start, length);
                    location = Location.Create(path, span, text.Lines.GetLinePositionSpan(span));
                }

                string name =
                    frame.Attribute("Name")?.Value
                    ?? frame.Attribute("{http://schemas.microsoft.com/winfx/2006/xaml}Name")?.Value
                    ?? "(未命名 Frame)";
                context.ReportDiagnostic(Diagnostic.Create(RuleFrameClip, location, name));
            }
        }
    }

    private static bool IsBindingsExpression(ExpressionSyntax expression) =>
        expression is IdentifierNameSyntax id
            ? id.Identifier.ValueText == "Bindings"
            : expression is MemberAccessExpressionSyntax ma
                && ma.Name.Identifier.ValueText == "Bindings";

    private static bool InheritsPage(INamedTypeSymbol? type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (
                current.Name == "Page"
                && string.Equals(
                    current.ContainingNamespace?.ToDisplayString(),
                    "Microsoft.UI.Xaml.Controls",
                    StringComparison.Ordinal
                )
            )
            {
                return true;
            }
        }

        return false;
    }

    private static string? GetNamespaceName(SyntaxNode node)
    {
        string? direct = node.AncestorsAndSelf()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .Select(ns => (string?)ns.Name.ToString())
            .FirstOrDefault();
        if (direct is not null)
        {
            return direct;
        }

        return node
            .SyntaxTree.GetRoot()
            .DescendantNodes()
            .OfType<FileScopedNamespaceDeclarationSyntax>()
            .Select(ns => (string?)ns.Name.ToString())
            .FirstOrDefault();
    }

    private static string? GetEnclosingTypeName(SyntaxNode node) =>
        node.Ancestors()
            .OfType<TypeDeclarationSyntax>()
            .Select(t => (string?)t.Identifier.ValueText)
            .FirstOrDefault();

    private static bool IsUnderNamespace(string? actual, string expected) =>
        actual is not null
        && (
            string.Equals(actual, expected, StringComparison.Ordinal)
            || actual.StartsWith(expected + ".", StringComparison.Ordinal)
        );

    private static bool IsUpperLayerNamespace(string ns) =>
        ns.StartsWith(RootNamespace + ".Features", StringComparison.Ordinal)
        || ns.StartsWith(RootNamespace + ".Shell", StringComparison.Ordinal)
        || ns.StartsWith(RootNamespace + ".Platform", StringComparison.Ordinal);

    private static string FirstSegment(string value)
    {
        int dot = value.IndexOf('.');
        return dot < 0 ? value : value.Substring(0, dot);
    }

    private static bool ContainsViewModelType(
        SyntaxTree tree,
        CancellationToken cancellationToken
    ) =>
        tree.GetRoot(cancellationToken)
            .DescendantNodes()
            .OfType<TypeDeclarationSyntax>()
            .Any(t => t.Identifier.ValueText.EndsWith("ViewModel", StringComparison.Ordinal));

    private static string? FindEnclosingTypeName(
        SyntaxTree tree,
        CancellationToken cancellationToken
    ) =>
        tree.GetRoot(cancellationToken)
            .DescendantNodes()
            .OfType<TypeDeclarationSyntax>()
            .FirstOrDefault(t =>
                t.Identifier.ValueText.EndsWith("ViewModel", StringComparison.Ordinal)
            )
            ?.Identifier.ValueText;
}
