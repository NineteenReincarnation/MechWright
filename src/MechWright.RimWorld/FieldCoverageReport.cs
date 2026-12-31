using System.Globalization;
using System.Text;

namespace MechWright.RimWorld;

/// <summary>
/// An auditable, read-only inventory derived from the user's own installed
/// RimWorld data. Observed XML and CLR candidates are deliberately not
/// described as validated or complete RimWorld serialization fields.
/// </summary>
public static class FieldCoverageReport
{
    private static readonly string[] AssemblyTypes =
    [
        "ThingDef", "PawnKindDef", "BodyDef", "BodyPartDef",
        "BodyPartGroupDef", "RecipeDef", "AbilityDef", "HediffDef",
        "DamageDef", "EffecterDef", "SoundDef", "StatDef"
    ];

    private sealed record LoaderClassContextMatch(
        string DefType, string Path, string Package, string ClassContext,
        string SourceRelativePath, string SourceSha256,
        IReadOnlyList<string> MatchingLoaderDeclaringTypes);

    /// <summary>
    /// Associates only explicit XML Class values that exactly equal a discovered
    /// CLR loader DeclaringType. This is a provenance join, not proof the loader
    /// is invoked for the observed node or that its parser accepts the sample.
    /// </summary>
    private static IReadOnlyList<LoaderClassContextMatch> FindLoaderClassContextMatches(
        DefCatalog.CatalogScan scan)
    {
        var loaders = scan.GameFields.CustomXmlLoaders
            .Select(x => x.DeclaringType).ToHashSet(StringComparer.Ordinal);
        return scan.NativeFields.EvidenceRows
            .Where(x => !string.IsNullOrWhiteSpace(x.ClassContext))
            .SelectMany(row => row.ClassContext.Split(" / ", StringSplitOptions.RemoveEmptyEntries)
                .Select(context =>
                {
                    var separator = context.IndexOf(':');
                    return separator < 0 ? null : context[(separator + 1)..];
                })
                .Where(className => !string.IsNullOrWhiteSpace(className))
                .Distinct(StringComparer.Ordinal)
                .Select(className => new LoaderClassContextMatch(
                    row.DefType, row.Path, row.Package, row.ClassContext,
                    row.SourceRelativePath, row.SourceSha256,
                    loaders.Contains(className!) ? [className!] : [])))
            .OrderBy(x => x.DefType, StringComparer.Ordinal)
            .ThenBy(x => x.Path, StringComparer.Ordinal)
            .ThenBy(x => x.Package, StringComparer.Ordinal)
            .ThenBy(x => x.ClassContext, StringComparer.Ordinal)
            .ThenBy(x => x.SourceRelativePath, StringComparer.Ordinal)
            .ToArray();
    }

    public static string Generate(DefCatalog.CatalogScan scan)
    {
        ArgumentNullException.ThrowIfNull(scan);
        if (!scan.IsGameInstallation)
            throw new InvalidOperationException("请先连接合法 RimWorld 游戏安装目录。");

        var observed = scan.NativeFields.All;
        var types = observed.Select(x => x.DefType).Concat(AssemblyTypes)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(x => x, StringComparer.Ordinal).ToArray();

        var result = new StringBuilder();
        result.AppendLine("# MechWright · 本机 RimWorld 字段证据清单");
        result.AppendLine();
        result.AppendLine("> 来源：当前用户本机 Core 与 DLC 的 XML、可读取的 Assembly-CSharp.dll 元数据。");
        result.AppendLine("> **证据限制**：观察到的 XML 路径不等于完整 schema；程序集公开字段只是候选。")
            .AppendLine("本报告不代表游戏加载验证，也不计算未经证明的“字段覆盖率”。");
        result.AppendLine();

        result.AppendLine("## 程序集制品身份");
        result.AppendLine();
        if (scan.GameFields.Identity is { } identity)
        {
            result.AppendLine("| 属性 | 值 |");
            result.AppendLine("| --- | --- |");
            result.Append("| 文件 | ").Append(Escape(identity.FileName)).AppendLine(" |");
            result.Append("| CLR 名称 | ").Append(Escape(identity.Name)).AppendLine(" |");
            result.Append("| AssemblyVersion | ").Append(Escape(identity.Version.ToString())).AppendLine(" |");
            result.Append("| Module MVID | ").Append(identity.ModuleVersionId.ToString("D")).AppendLine(" |");
            result.Append("| SHA-256 | ").Append(identity.Sha256).AppendLine(" |");
        }
        else result.AppendLine("未读取到 Assembly-CSharp.dll；程序集身份未知。");
        result.AppendLine();
        result.AppendLine("以上仅标识扫描到的 PE 制品；RimWorld 产品 Build、运行时实际加载制品及 XML 序列化规则仍为未知。");
        result.AppendLine();

        result.AppendLine("## 游戏包扫描情况");
        result.AppendLine();
        result.AppendLine("| 包 | Def XML 目录 | 有 defName 的定义数 | 已观察的字段路径（去重） |");
        result.AppendLine("| --- | --- | ---: | ---: |");
        foreach (var p in scan.Packages)
        {
            var paths = observed.Count(x => IncludesPackage(x.SourcePackages, p.Name));
            result.Append("| ").Append(Escape(p.Name)).Append(" | ")
                .Append(p.Present ? "存在" : "未安装或未找到").Append(" | ")
                .Append(p.DefinitionCount.ToString(CultureInfo.InvariantCulture))
                .Append(" | ").Append(paths.ToString(CultureInfo.InvariantCulture))
                .AppendLine(" |");
        }
        result.AppendLine();
        result.AppendLine("注意：定义数只统计有 defName 的定义；字段路径仅统计扫描算法可提取的非空文本叶节点，")
            .AppendLine("不包括所有复杂 XML 属性、空容器、Patch 操作及 C# 运行时行为。");
        result.AppendLine();

        result.AppendLine("## 类型统计（独立证据来源）");
        result.AppendLine();
        result.AppendLine("| Def 类型 | XML 已观察路径 | CLR 字段候选 | CLR 属性候选 |");
        result.AppendLine("| --- | ---: | ---: | ---: |");
        foreach (var type in types)
        {
            var count = observed.Count(x => x.DefType == type);
            var metadataCount = scan.GameFields.For(type).Count;
            var propertyCount = scan.GameFields.PropertiesFor(type).Count;
            if (count == 0 && metadataCount == 0 && propertyCount == 0) continue;
            result.Append("| ").Append(Escape(type)).Append(" | ")
                .Append(count.ToString(CultureInfo.InvariantCulture)).Append(" | ")
                .Append(metadataCount.ToString(CultureInfo.InvariantCulture)).Append(" | ")
                .Append(propertyCount.ToString(CultureInfo.InvariantCulture))
                .AppendLine(" |");
        }
        result.AppendLine();

        result.AppendLine("## XML 中已观察的字段路径");
        result.AppendLine();
        result.AppendLine("| Def 类型 | 字段路径 | 观察类型 | 来源包 | 出现次数 | 编辑器插入策略 | CLR 证据 |");
        result.AppendLine("| --- | --- | --- | --- | ---: | --- | --- |");
        foreach (var f in observed.OrderBy(x => x.DefType, StringComparer.Ordinal)
                     .ThenBy(x => x.Path, StringComparer.Ordinal))
        {
            var metadata = scan.GameFields.For(f.DefType)
                .Any(x => string.Equals(x.Path, f.Path, StringComparison.Ordinal));
            result.Append("| ").Append(Escape(f.DefType)).Append(" | ")
                .Append(Escape(f.Path)).Append(" | ")
                .Append(Escape(f.ObservedType)).Append(" | ")
                .Append(Escape(f.SourcePackages)).Append(" | ")
                .Append(f.Observations.ToString(CultureInfo.InvariantCulture)).Append(" | ")
                .Append(f.CanInsert ? "可尝试简单标量编辑（仍需验证）" : "禁止直接标量插入").Append(" | ")
                .Append(metadata ? "另见 CLR 候选" : "无匹配候选")
                .AppendLine(" |");
        }
        result.AppendLine();

        result.AppendLine("## 仅从程序集元数据推导的候选字段");
        result.AppendLine();
        result.AppendLine("| Def 类型 | 字段路径 | 候选类型 | CLR 类型 | DeclaringType | 声明关系 | XML 样本中出现 |");
        result.AppendLine("| --- | --- | --- | --- | --- | --- | --- |");
        var observedKeys = observed.Select(x => (x.DefType, x.Path)).ToHashSet();
        foreach (var type in AssemblyTypes)
            foreach (var f in scan.GameFields.For(type)
                         .OrderBy(x => x.Path, StringComparer.Ordinal)
                         .ThenBy(x => x.DeclaringType, StringComparer.Ordinal))
            {
                result.Append("| ").Append(Escape(type)).Append(" | ")
                    .Append(Escape(f.Path)).Append(" | ")
                    .Append(Escape(f.Kind)).Append(" | ")
                    .Append(Escape(f.TypeName)).Append(" | ")
                    .Append(Escape(f.DeclaringType)).Append(" | ")
                    .Append(f.IsInherited ? "继承成员" : "根类型直接声明").Append(" | ")
                    .Append(observedKeys.Contains((type, f.Path)) ? "是" : "否")
                    .AppendLine(" |");
            }
        result.AppendLine();

        result.AppendLine("## 仅从程序集元数据推导的 CLR 集合成员");
        result.AppendLine();
        result.AppendLine("> 以下是 DLL-only 泛型签名候选，不代表 XML 使用 li、键值节点或可直接编辑。");
        result.AppendLine();
        result.AppendLine("| Def 类型 | 成员路径 | 成员来源 | 泛型定义 | 元数 | 元素类型 | 键类型 | 值类型 | DeclaringType | 声明关系 |");
        result.AppendLine("| --- | --- | --- | --- | ---: | --- | --- | --- | --- | --- |");
        foreach (var type in AssemblyTypes)
            foreach (var collection in scan.GameFields.CollectionsFor(type)
                         .OrderBy(x => x.Path, StringComparer.Ordinal)
                         .ThenBy(x => x.MemberKind, StringComparer.Ordinal)
                         .ThenBy(x => x.DeclaringType, StringComparer.Ordinal))
            {
                result.Append("| ").Append(Escape(type)).Append(" | ")
                    .Append(Escape(collection.Path)).Append(" | ")
                    .Append(Escape(collection.MemberKind)).Append(" | ")
                    .Append(Escape(collection.GenericDefinition)).Append(" | ")
                    .Append(collection.Arity.ToString(CultureInfo.InvariantCulture)).Append(" | ")
                    .Append(Escape(collection.ElementType ?? "")).Append(" | ")
                    .Append(Escape(collection.KeyType ?? "")).Append(" | ")
                    .Append(Escape(collection.ValueType ?? "")).Append(" | ")
                    .Append(Escape(collection.DeclaringType)).Append(" | ")
                    .Append(collection.IsInherited ? "继承成员" : "根类型直接声明")
                    .AppendLine(" |");
            }
        result.AppendLine();

        result.AppendLine("## 仅从程序集元数据观察到的自定义 XML Loader 签名");
        result.AppendLine();
        result.AppendLine("> 仅记录精确匹配 void LoadDataFromXmlCustom(System.Xml.XmlNode) 的方法签名；不执行方法，也不推断解析规则。");
        result.AppendLine();
        result.AppendLine("| 声明类型 | 方法 | 返回类型 | 参数类型 | 泛型参数 | Public | Static |");
        result.AppendLine("| --- | --- | --- | --- | ---: | --- | --- |");
        foreach (var loader in scan.GameFields.CustomXmlLoaders)
        {
            result.Append("| ").Append(Escape(loader.DeclaringType)).Append(" | ")
                .Append(Escape(loader.MethodName)).Append(" | ")
                .Append(Escape(loader.ReturnType)).Append(" | ")
                .Append(Escape(string.Join(", ", loader.ParameterTypes))).Append(" | ")
                .Append(loader.GenericParameterCount.ToString(CultureInfo.InvariantCulture)).Append(" | ")
                .Append(loader.IsPublic ? "是" : "否").Append(" | ")
                .Append(loader.IsStatic ? "是" : "否").AppendLine(" |");
        }
        result.AppendLine();

        result.AppendLine("## XML Class 上下文与自定义 Loader 的精确名称关联");
        result.AppendLine();
        result.AppendLine("> 仅当样本中的显式 Class 值与 DLL Loader 的 DeclaringType 完全相等时才记录匹配；不解析别名、不推断继承或运行时分派。");
        result.AppendLine("> 匹配只表示同名证据同时存在，不证明该节点实际调用 Loader，也不证明解析成功。");
        result.AppendLine();
        result.AppendLine("| Def 类型 | XML 路径 | 包 | 显式 Class 上下文 | 来源文件 | 精确匹配的 Loader 声明类型 | 样本证据 | DLL 证据 |");
        result.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var match in FindLoaderClassContextMatches(scan))
        {
            result.Append("| ").Append(Escape(match.DefType)).Append(" | ")
                .Append(Escape(match.Path)).Append(" | ")
                .Append(Escape(match.Package)).Append(" | ")
                .Append(Escape(match.ClassContext)).Append(" | ")
                .Append(Escape(match.SourceRelativePath)).Append(" | ")
                .Append(Escape(string.Join(", ", match.MatchingLoaderDeclaringTypes))).Append(" | ")
                .Append("仅在样本出现").Append(" | ")
                .Append(match.MatchingLoaderDeclaringTypes.Count > 0
                    ? "仅在 DLL 中观察到" : "无精确匹配")
                .AppendLine(" |");
        }
        result.AppendLine();

        result.AppendLine("## 仅从程序集元数据推导的 CLR 属性");
        result.AppendLine();
        result.AppendLine("> 以下均为 DLL 元数据候选；Getter / Setter 可见性不证明 RimWorld XML Loader 会写入该属性。");
        result.AppendLine();
        result.AppendLine("| Def 类型 | 属性路径 | CLR 类型 | DeclaringType | 声明关系 | Getter | Setter |");
        result.AppendLine("| --- | --- | --- | --- | --- | --- | --- |");
        foreach (var type in AssemblyTypes)
            foreach (var property in scan.GameFields.PropertiesFor(type)
                         .OrderBy(x => x.Path, StringComparer.Ordinal)
                         .ThenBy(x => x.DeclaringType, StringComparer.Ordinal))
            {
                result.Append("| ").Append(Escape(type)).Append(" | ")
                    .Append(Escape(property.Path)).Append(" | ")
                    .Append(Escape(property.TypeName)).Append(" | ")
                    .Append(Escape(property.DeclaringType)).Append(" | ")
                    .Append(property.IsInherited ? "继承成员" : "根类型直接声明").Append(" | ")
                    .Append(!property.HasGetter ? "无" : property.GetterIsPublic ? "公开实例" : "非公开/非实例")
                    .Append(" | ")
                    .Append(!property.HasSetter ? "无" : property.SetterIsPublic ? "公开实例" : "非公开/非实例")
                    .AppendLine(" |");
            }
        result.AppendLine();

        if (scan.Warnings.Count > 0)
        {
            result.AppendLine("## 扫描注意事项");
            result.AppendLine();
            result.AppendLine("扫描时发生读取异常或缺项，共 " +
                scan.Warnings.Count.ToString(CultureInfo.InvariantCulture) +
                " 条；请在程序内查看状态并复核本地安装。");
            result.AppendLine();
        }
        result.AppendLine("## 尚未验证");
        result.AppendLine();
        result.AppendLine("- 游戏实际加载、继承 / PatchOperation 的最终生效值、不同 DLC 组合合法性。");
        result.AppendLine("- CLR 属性是否可由 DirectXmlToObjectNew 写入；属性访问器元数据不是序列化证明。");
        result.AppendLine("- 复杂集合、多态 Class、空节点、运行时 C# 逻辑与第三方 Mod 注入字段。");
        result.AppendLine("- 当前报告使用观察路径与程序集候选，不提供完整性百分比。");

        return result.ToString();
    }

    /// <summary>Machine-readable XML sample evidence and separate DLL-only candidates.</summary>
    public static string GenerateSampleJson(DefCatalog.CatalogScan scan)
    {
        ArgumentNullException.ThrowIfNull(scan);
        if (!scan.IsGameInstallation)
            throw new InvalidOperationException("请先连接合法 RimWorld 游戏安装目录。");

        var rows = scan.NativeFields.EvidenceRows
            .OrderBy(x => x.DefType, StringComparer.Ordinal)
            .ThenBy(x => x.Path, StringComparer.Ordinal)
            .ThenBy(x => x.Package, StringComparer.Ordinal)
            .ThenBy(x => x.ClassContext, StringComparer.Ordinal)
            .ThenBy(x => x.SourceRelativePath, StringComparer.Ordinal)
            .ThenBy(x => x.SourceSha256, StringComparer.Ordinal)
            .Select(x => new { x.DefType, x.Path, x.Package, x.ClassContext,
                x.SourceRelativePath, x.SourceSha256, x.Observations,
                Evidence = "仅在样本出现" }).ToArray();
        return System.Text.Json.JsonSerializer.Serialize(new
        {
            SchemaVersion = 1,
            Scope = "Nonempty XML text leaves; explicit Class context only",
            GameLoadVerified = false,
            GameBuild = (string?)null,
            AssemblyIdentity = scan.GameFields.Identity is { } identity
                ? new
                {
                    identity.FileName,
                    identity.Name,
                    Version = identity.Version.ToString(),
                    ModuleVersionId = identity.ModuleVersionId.ToString("D"),
                    identity.Sha256
                }
                : null,
            DllCandidates = AssemblyTypes.SelectMany(type =>
                scan.GameFields.For(type).Select(field => new
                {
                    DefType = type,
                    field.Path,
                    field.Kind,
                    field.TypeName,
                    field.DeclaringType,
                    field.IsInherited,
                    Evidence = "仅在 DLL 中观察到"
                })).OrderBy(x => x.DefType, StringComparer.Ordinal)
                    .ThenBy(x => x.Path, StringComparer.Ordinal)
                    .ThenBy(x => x.DeclaringType, StringComparer.Ordinal).ToArray(),
            DllPropertyCandidates = AssemblyTypes.SelectMany(type =>
                scan.GameFields.PropertiesFor(type).Select(property => new
                {
                    DefType = type,
                    property.Path,
                    property.TypeName,
                    property.DeclaringType,
                    property.IsInherited,
                    property.HasGetter,
                    property.GetterIsPublic,
                    property.HasSetter,
                    property.SetterIsPublic,
                    Evidence = "仅在 DLL 中观察到"
                })).OrderBy(x => x.DefType, StringComparer.Ordinal)
                    .ThenBy(x => x.Path, StringComparer.Ordinal)
                    .ThenBy(x => x.DeclaringType, StringComparer.Ordinal).ToArray(),
            DllCollectionCandidates = AssemblyTypes.SelectMany(type =>
                scan.GameFields.CollectionsFor(type).Select(collection => new
                {
                    DefType = type,
                    collection.Path,
                    collection.MemberKind,
                    collection.GenericDefinition,
                    collection.Arity,
                    collection.ElementType,
                    collection.KeyType,
                    collection.ValueType,
                    collection.DeclaringType,
                    collection.IsInherited,
                    Evidence = "仅在 DLL 中观察到"
                })).OrderBy(x => x.DefType, StringComparer.Ordinal)
                    .ThenBy(x => x.Path, StringComparer.Ordinal)
                    .ThenBy(x => x.MemberKind, StringComparer.Ordinal)
                    .ThenBy(x => x.DeclaringType, StringComparer.Ordinal).ToArray(),
            LoaderClassContextMatches = FindLoaderClassContextMatches(scan)
                .Select(match => new
                {
                    match.DefType,
                    match.Path,
                    match.Package,
                    match.ClassContext,
                    match.SourceRelativePath,
                    match.SourceSha256,
                    match.MatchingLoaderDeclaringTypes,
                    SampleEvidence = "仅在样本出现",
                    LoaderEvidence = match.MatchingLoaderDeclaringTypes.Count > 0
                        ? "仅在 DLL 中观察到" : (string?)null,
                    ExactNameMatchOnly = true,
                    GameLoadVerified = false
                }).ToArray(),
            DllCustomXmlLoaders = scan.GameFields.CustomXmlLoaders
                .Select(loader => new
                {
                    loader.DeclaringType,
                    loader.MethodName,
                    loader.ReturnType,
                    loader.ParameterTypes,
                    loader.GenericParameterCount,
                    loader.IsPublic,
                    loader.IsStatic,
                    Evidence = "仅在 DLL 中观察到"
                }).ToArray(),
            Packages = scan.Packages.OrderBy(x => x.Name, StringComparer.Ordinal)
                .Select(x => new { x.Name, x.Present, x.DefinitionCount }).ToArray(),
            WarningCount = scan.Warnings.Count,
            Rows = rows
        }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    }

    /// <summary>Deterministic CSV export of observed XML sample evidence only.</summary>
    public static string GenerateSampleCsv(DefCatalog.CatalogScan scan)
    {
        ArgumentNullException.ThrowIfNull(scan);
        if (!scan.IsGameInstallation)
            throw new InvalidOperationException("请先连接合法 RimWorld 游戏安装目录。");

        const string newline = "\r\n";
        var result = new StringBuilder();
        var identity = scan.GameFields.Identity;
        result.Append("def_type,xml_path,package,class_context,source_relative_path,source_sha256,observations,evidence_status,assembly_file_name,assembly_name,assembly_version,assembly_mvid,assembly_sha256")
            .Append(newline);
        foreach (var row in scan.NativeFields.EvidenceRows
                     .OrderBy(x => x.DefType, StringComparer.Ordinal)
                     .ThenBy(x => x.Path, StringComparer.Ordinal)
                     .ThenBy(x => x.Package, StringComparer.Ordinal)
                     .ThenBy(x => x.ClassContext, StringComparer.Ordinal)
                     .ThenBy(x => x.SourceRelativePath, StringComparer.Ordinal)
                     .ThenBy(x => x.SourceSha256, StringComparer.Ordinal))
        {
            result.Append(Csv(row.DefType)).Append(',')
                .Append(Csv(row.Path)).Append(',')
                .Append(Csv(row.Package)).Append(',')
                .Append(Csv(row.ClassContext)).Append(',')
                .Append(Csv(row.SourceRelativePath)).Append(',')
                .Append(Csv(row.SourceSha256)).Append(',')
                .Append(row.Observations.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(Csv("仅在样本出现")).Append(',')
                .Append(Csv(identity?.FileName ?? "")).Append(',')
                .Append(Csv(identity?.Name ?? "")).Append(',')
                .Append(Csv(identity?.Version.ToString() ?? "")).Append(',')
                .Append(Csv(identity?.ModuleVersionId.ToString("D") ?? "")).Append(',')
                .Append(Csv(identity?.Sha256 ?? ""))
                .Append(newline);
        }
        return result.ToString();
    }

    private static string Csv(string value) =>
        "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

    private static bool IncludesPackage(string sourcePackages, string package) =>
        sourcePackages.Split(" / ", StringSplitOptions.RemoveEmptyEntries)
            .Contains(package, StringComparer.Ordinal);

    private static string Escape(string value) =>
        value.Replace("|", "\\|", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);
}
