using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace MechWright.RimWorld;

/// <summary>
/// Reads only ECMA-335 metadata. Never loads, resolves or executes a game
/// assembly, and never writes to the install directory. A C# field is a
/// candidate, NOT proof that RimWorld's XML loader accepts a given tag.
/// </summary>
public sealed class GameAssemblyFieldCatalog
{
    /// <summary>
    /// Identifies the exact metadata artifact inspected. This is not a
    /// RimWorld product build identifier and says nothing about XML loading.
    /// </summary>
    public sealed record AssemblyIdentity(
        string FileName, string Name, Version Version, Guid ModuleVersionId, string Sha256);

    public sealed record Field(
        string DefType, string Path, string Kind, string TypeName,
        IReadOnlyList<string> Choices, string DeclaringType, bool IsInherited)
    {
        public string Name => Path.Split('/')[^1];
    }

    /// <summary>
    /// CLR property metadata only. Accessor visibility is recorded separately;
    /// neither a public setter nor a property declaration proves XML writability.
    /// </summary>
    public sealed record Property(
        string DefType, string Path, string TypeName, string DeclaringType,
        bool IsInherited, bool HasGetter, bool GetterIsPublic,
        bool HasSetter, bool SetterIsPublic);

    /// <summary>Bounded CLR collection metadata only; not an XML list schema.</summary>
    public sealed record CollectionMember(
        string DefType, string Path, string MemberKind, string GenericDefinition,
        int Arity, string? ElementType, string? KeyType, string? ValueType,
        string DeclaringType, bool IsInherited);

    /// <summary>Method-signature matches only; method presence does not reveal parser behavior.</summary>
    public sealed record CustomXmlLoader(
        string DeclaringType, string MethodName, string ReturnType,
        IReadOnlyList<string> ParameterTypes, int GenericParameterCount,
        bool IsPublic, bool IsStatic);

    private readonly IReadOnlyDictionary<string, IReadOnlyList<Field>> _fields;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<Property>> _properties;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<CollectionMember>> _collections;
    private readonly IReadOnlyList<CustomXmlLoader> _customXmlLoaders;
    private GameAssemblyFieldCatalog(
        IReadOnlyDictionary<string, IReadOnlyList<Field>> fields,
        IReadOnlyDictionary<string, IReadOnlyList<Property>> properties,
        IReadOnlyDictionary<string, IReadOnlyList<CollectionMember>> collections,
        IReadOnlyList<CustomXmlLoader> customXmlLoaders,
        AssemblyIdentity? identity = null)
    {
        _fields = fields;
        _properties = properties;
        _collections = collections;
        _customXmlLoaders = customXmlLoaders;
        Identity = identity;
    }

    public AssemblyIdentity? Identity { get; }

    public static GameAssemblyFieldCatalog Empty { get; } =
        new(new Dictionary<string, IReadOnlyList<Field>>(StringComparer.Ordinal),
            new Dictionary<string, IReadOnlyList<Property>>(StringComparer.Ordinal),
            new Dictionary<string, IReadOnlyList<CollectionMember>>(StringComparer.Ordinal),
            []);

    public IReadOnlyList<Field> For(string defType) =>
        _fields.GetValueOrDefault(defType) ?? [];

    public IReadOnlyList<Property> PropertiesFor(string defType) =>
        _properties.GetValueOrDefault(defType) ?? [];

    public IReadOnlyList<CollectionMember> CollectionsFor(string defType) =>
        _collections.GetValueOrDefault(defType) ?? [];

    public int Count => _fields.Values.Sum(x => x.Count);
    public int PropertyCount => _properties.Values.Sum(x => x.Count);
    public int CollectionCount => _collections.Values.Sum(x => x.Count);

    public IReadOnlyList<CustomXmlLoader> CustomXmlLoaders => _customXmlLoaders;

    /// <summary>Formats an ECMA-335 array signature without conflating SZArray and MDArray.</summary>
    public static string FormatArrayTypeName(string elementType, int rank, bool isSzArray)
    {
        ArgumentNullException.ThrowIfNull(elementType);
        if (rank is < 1 or > 32) throw new ArgumentOutOfRangeException(nameof(rank));
        if (isSzArray)
        {
            if (rank != 1) throw new ArgumentException("SZArray must have rank one.", nameof(rank));
            return elementType + "[]";
        }
        return elementType + (rank == 1 ? "[*]" : "[" + new string(',', rank - 1) + "]");
    }

    public static GameAssemblyFieldCatalog Read(string assemblyPath,
        CancellationToken token = default)
    {
        var file = new FileInfo(assemblyPath);
        if (!file.Exists || file.Length is < 1024 or > 160_000_000)
            throw new InvalidDataException("游戏程序集不存在，或其大小不在允许的读取范围。");
        token.ThrowIfCancellationRequested();
        // Hash and inspect one immutable byte snapshot so the identity always
        // describes the exact PE image used to build the candidate catalog.
        var image = File.ReadAllBytes(file.FullName);
        var sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(image));
        using var stream = new MemoryStream(image, writable: false);
        using var pe = new PEReader(stream);
        if (!pe.HasMetadata)
            throw new BadImageFormatException("所选文件不是 .NET 程序集。");
        var reader = pe.GetMetadataReader();
        if (!reader.IsAssembly)
            throw new BadImageFormatException("所选文件不包含程序集元数据.");
        var assembly = reader.GetAssemblyDefinition();
        var module = reader.GetModuleDefinition();
        var identity = new AssemblyIdentity(
            file.Name,
            reader.GetString(assembly.Name),
            assembly.Version,
            reader.GetGuid(module.Mvid),
            sha256);

        // Only the named game Def types are currently exposed in the normal
        // Inspector. Other types remain available in the advanced XML view.
        string[] known = ["ThingDef", "PawnKindDef", "BodyDef", "BodyPartDef",
            "BodyPartGroupDef", "RecipeDef", "AbilityDef", "HediffDef",
            "DamageDef", "EffecterDef", "SoundDef", "StatDef"];

        var byName = new Dictionary<string, TypeDefinitionHandle>(StringComparer.Ordinal);
        var byShortName = new Dictionary<string, TypeDefinitionHandle>(StringComparer.Ordinal);
        foreach (var handle in reader.TypeDefinitions)
        {
            token.ThrowIfCancellationRequested();
            var type = reader.GetTypeDefinition(handle);
            var name = reader.GetString(type.Name);
            var ns = reader.GetString(type.Namespace);
            byName.TryAdd(ns.Length == 0 ? name : ns + "." + name, handle);
            byShortName.TryAdd(name, handle);
        }
        var signature = new MetadataTypeNames();
        var outputs = new Dictionary<string, IReadOnlyList<Field>>(StringComparer.Ordinal);
        var propertyOutputs = new Dictionary<string, IReadOnlyList<Property>>(StringComparer.Ordinal);
        var collectionOutputs = new Dictionary<string, IReadOnlyList<CollectionMember>>(StringComparer.Ordinal);
        foreach (var defType in known)
        {
            if (!byShortName.TryGetValue(defType, out var root)) continue;
            var result = new List<Field>();
            var propertyResult = new List<Property>();
            var collectionResult = new List<CollectionMember>();
            // Keep inheritance relative to the original Def root even when
            // recursively inspecting an explicitly supported nested object.
            var rootInfo = reader.GetTypeDefinition(root);
            var rootDeclaring = FullName(reader.GetString(rootInfo.Namespace),
                reader.GetString(rootInfo.Name));
            // A path may be declared more than once along an inheritance chain
            // (for example with a hidden/new field). Keep each CLR declaration.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            Collect(reader, root, defType, rootDeclaring, "", 0, result, seen,
                byName, signature, token, collectionResult);
            CollectProperties(reader, root, defType, rootDeclaring, "", 0, propertyResult,
                new HashSet<string>(StringComparer.Ordinal), byName, signature, token,
                collectionResult);
            outputs[defType] = result.OrderBy(x => x.Path, StringComparer.Ordinal)
                .ThenBy(x => x.DeclaringType, StringComparer.Ordinal).ToArray();
            propertyOutputs[defType] = propertyResult
                .OrderBy(x => x.Path, StringComparer.Ordinal)
                .ThenBy(x => x.DeclaringType, StringComparer.Ordinal).ToArray();
            collectionOutputs[defType] = collectionResult
                .OrderBy(x => x.Path, StringComparer.Ordinal)
                .ThenBy(x => x.MemberKind, StringComparer.Ordinal)
                .ThenBy(x => x.DeclaringType, StringComparer.Ordinal).ToArray();
        }
        var customLoaders = new List<CustomXmlLoader>();
        foreach (var handle in reader.TypeDefinitions)
        {
            token.ThrowIfCancellationRequested();
            var type = reader.GetTypeDefinition(handle);
            var declaring = FullName(reader.GetString(type.Namespace), reader.GetString(type.Name));
            foreach (var methodHandle in type.GetMethods())
            {
                var method = reader.GetMethodDefinition(methodHandle);
                if (!string.Equals(reader.GetString(method.Name), "LoadDataFromXmlCustom",
                    StringComparison.Ordinal)) continue;
                MethodSignature<string> methodSignature;
                try { methodSignature = method.DecodeSignature(signature, null); }
                catch (BadImageFormatException) { continue; }
                var parameters = methodSignature.ParameterTypes.ToArray();
                // Keep only the exact documented XML-node entry-point shape.
                // This is still metadata evidence, not proof of invocation or behavior.
                if (methodSignature.ReturnType != "System.Void" ||
                    parameters.Length != 1 || parameters[0] != "System.Xml.XmlNode")
                    continue;
                customLoaders.Add(new CustomXmlLoader(
                    declaring, "LoadDataFromXmlCustom", methodSignature.ReturnType,
                    parameters, methodSignature.GenericParameterCount,
                    (method.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public,
                    (method.Attributes & MethodAttributes.Static) != 0));
            }
        }
        return new GameAssemblyFieldCatalog(outputs, propertyOutputs, collectionOutputs,
            customLoaders.OrderBy(x => x.DeclaringType, StringComparer.Ordinal).ToArray(), identity);
    }

    private static void Collect(MetadataReader reader, TypeDefinitionHandle root,
        string defType, string scannedRootDeclaring, string prefix, int depth, List<Field> output,
        HashSet<string> seen, Dictionary<string, TypeDefinitionHandle> types,
        MetadataTypeNames signatures, CancellationToken token, List<CollectionMember> collections)
    {
        if (depth > 2 || output.Count >= 2400 || collections.Count >= 2400) return;
        var current = root;
        var visited = new HashSet<TypeDefinitionHandle>();
        while (!current.IsNil && visited.Add(current))
        {
            token.ThrowIfCancellationRequested();
            var info = reader.GetTypeDefinition(current);
            var declaring = FullName(reader.GetString(info.Namespace),
                reader.GetString(info.Name));
            foreach (var handle in info.GetFields())
            {
                if (output.Count >= 2400) break;
                var field = reader.GetFieldDefinition(handle);
                if ((field.Attributes & FieldAttributes.FieldAccessMask) != FieldAttributes.Public ||
                    (field.Attributes & (FieldAttributes.Static | FieldAttributes.Literal |
                        FieldAttributes.NotSerialized | FieldAttributes.SpecialName)) != 0)
                    continue;
                var fieldName = reader.GetString(field.Name);
                if (!IsLegalXmlName(fieldName) || fieldName is "defName" or "label" ||
                    fieldName.Contains("k__BackingField", StringComparison.Ordinal)) continue;
                var path = prefix + fieldName;
                if (!seen.Add(declaring + "|" + path)) continue;
                string typeName;
                try { typeName = field.DecodeSignature(signatures, null); }
                catch (BadImageFormatException) { continue; }
                if (TryCreateCollectionMember(defType, path, "Field", typeName, declaring,
                    !string.Equals(declaring, scannedRootDeclaring, StringComparison.Ordinal),
                    out var collection))
                    collections.Add(collection);
                var kind = Classify(typeName, reader, types, out var choices);
                if (kind != null)
                {
                    output.Add(new Field(defType, path, kind, typeName,
                        choices, declaring, !string.Equals(declaring, scannedRootDeclaring,
                        StringComparison.Ordinal)));
                    continue;
                }
                // Explicitly recognize only known simple object branches.
                // Lists, polymorphic comp collections and unknown classes are
                // never flattened into guessed scalar XML paths.
                if (depth != 0 || fieldName is not ("race" or "graphicData")) continue;
                if (!types.TryGetValue(typeName, out var nested)) continue;
                Collect(reader, nested, defType, scannedRootDeclaring,
                    path + "/", depth + 1, output, seen, types, signatures, token, collections);
            }
            current = ResolveBase(reader, info.BaseType, types);
        }
    }

    private static void CollectProperties(MetadataReader reader, TypeDefinitionHandle root,
        string defType, string scannedRootDeclaring, string prefix, int depth,
        List<Property> output, HashSet<string> seen,
        Dictionary<string, TypeDefinitionHandle> types,
        MetadataTypeNames signatures, CancellationToken token, List<CollectionMember> collections)
    {
        if (depth > 2 || output.Count >= 2400 || collections.Count >= 2400) return;
        var current = root;
        var visited = new HashSet<TypeDefinitionHandle>();
        while (!current.IsNil && visited.Add(current) && output.Count < 2400)
        {
            token.ThrowIfCancellationRequested();
            var info = reader.GetTypeDefinition(current);
            var declaring = FullName(reader.GetString(info.Namespace), reader.GetString(info.Name));
            foreach (var handle in info.GetProperties())
            {
                if (output.Count >= 2400) break;
                var property = reader.GetPropertyDefinition(handle);
                var name = reader.GetString(property.Name);
                if (!IsLegalXmlName(name) || name is "defName" or "label") continue;
                var path = prefix + name;
                if (!seen.Add(declaring + "|" + path)) continue;
                string typeName;
                try { typeName = property.DecodeSignature(signatures, null).ReturnType; }
                catch (BadImageFormatException) { continue; }
                var accessors = property.GetAccessors();
                var hasGetter = !accessors.Getter.IsNil;
                var hasSetter = !accessors.Setter.IsNil;
                var getterPublic = hasGetter && IsPublicInstanceMethod(reader, accessors.Getter);
                var setterPublic = hasSetter && IsPublicInstanceMethod(reader, accessors.Setter);
                var inherited = !string.Equals(declaring, scannedRootDeclaring, StringComparison.Ordinal);
                output.Add(new Property(defType, path, typeName, declaring,
                    inherited, hasGetter, getterPublic, hasSetter, setterPublic));
                if (TryCreateCollectionMember(defType, path, "Property", typeName, declaring,
                    inherited, out var collection))
                    collections.Add(collection);
                if (depth == 0 && (name is "race" or "graphicData") &&
                    types.TryGetValue(typeName, out var nestedPropertyType))
                {
                    var nestedInfo = reader.GetTypeDefinition(nestedPropertyType);
                    var nestedRoot = FullName(reader.GetString(nestedInfo.Namespace),
                        reader.GetString(nestedInfo.Name));
                    CollectProperties(reader, nestedPropertyType, defType, nestedRoot,
                        path + "/", depth + 1, output, seen, types, signatures, token, collections);
                }
            }
            if (depth == 0)
            {
                foreach (var fieldHandle in info.GetFields())
                {
                    var field = reader.GetFieldDefinition(fieldHandle);
                    var fieldName = reader.GetString(field.Name);
                    if (fieldName is not ("race" or "graphicData")) continue;
                    string fieldType;
                    try { fieldType = field.DecodeSignature(signatures, null); }
                    catch (BadImageFormatException) { continue; }
                    if (types.TryGetValue(fieldType, out var nestedFieldType))
                    {
                        var nestedInfo = reader.GetTypeDefinition(nestedFieldType);
                        var nestedRoot = FullName(reader.GetString(nestedInfo.Namespace),
                            reader.GetString(nestedInfo.Name));
                        CollectProperties(reader, nestedFieldType, defType, nestedRoot,
                            prefix + fieldName + "/", depth + 1, output, seen, types,
                            signatures, token, collections);
                    }
                }
            }
            current = ResolveBase(reader, info.BaseType, types);
        }
    }

    private static bool TryCreateCollectionMember(string defType, string path,
        string memberKind, string typeName, string declaringType, bool inherited,
        out CollectionMember member)
    {
        member = null!;
        var open = typeName.IndexOf('<');
        if (open <= 0 || !typeName.EndsWith('>')) return false;
        var genericDefinition = typeName[..open];
        var expectedArity = genericDefinition switch
        {
            "System.Collections.Generic.List\u00601" => 1,
            "System.Collections.Generic.Dictionary\u00602" => 2,
            _ => 0
        };
        if (expectedArity == 0) return false;
        var text = typeName[(open + 1)..^1];
        var arguments = new List<string>();
        var nesting = 0;
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '<') nesting++;
            else if (text[i] == '>') nesting--;
            else if (text[i] == ',' && nesting == 0)
            {
                arguments.Add(text[start..i]);
                start = i + 1;
            }
        }
        arguments.Add(text[start..]);
        if (arguments.Count != expectedArity || arguments.Any(string.IsNullOrWhiteSpace))
            return false;
        member = expectedArity == 1
            ? new CollectionMember(defType, path, memberKind, genericDefinition, 1,
                arguments[0], null, null, declaringType, inherited)
            : new CollectionMember(defType, path, memberKind, genericDefinition, 2,
                null, arguments[0], arguments[1], declaringType, inherited);
        return true;
    }

    private static bool IsPublicInstanceMethod(MetadataReader reader, MethodDefinitionHandle handle)
    {
        var method = reader.GetMethodDefinition(handle);
        return (method.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public &&
            (method.Attributes & MethodAttributes.Static) == 0;
    }

    private static TypeDefinitionHandle ResolveBase(MetadataReader reader,
        EntityHandle handle, Dictionary<string, TypeDefinitionHandle> types)
    {
        if (handle.Kind == HandleKind.TypeDefinition)
            return (TypeDefinitionHandle)handle;
        if (handle.Kind != HandleKind.TypeReference) return default;
        var type = reader.GetTypeReference((TypeReferenceHandle)handle);
        return types.GetValueOrDefault(FullName(reader.GetString(type.Namespace),
            reader.GetString(type.Name)));
    }

    private static string? Classify(string type, MetadataReader reader,
        Dictionary<string, TypeDefinitionHandle> types, out string[] choices)
    {
        choices = [];
        switch (type)
        {
            case "System.Boolean": return "Boolean";
            case "System.Single":
            case "System.Double":
            case "System.Decimal": return "Number";
            case "System.Byte":
            case "System.SByte":
            case "System.Int16":
            case "System.UInt16":
            case "System.Int32":
            case "System.UInt32":
            case "System.Int64":
            case "System.UInt64": return "Integer";
            case "System.String": return "Text";
        }
        if (!types.TryGetValue(type, out var handle)) return null;
        var def = reader.GetTypeDefinition(handle);
        if (ResolveTypeName(reader, def.BaseType) != "System.Enum")
            return null;
        choices = def.GetFields().Select(reader.GetFieldDefinition)
            .Where(x => (x.Attributes & FieldAttributes.Literal) != 0 &&
                        (x.Attributes & FieldAttributes.Static) != 0)
            .Select(x => reader.GetString(x.Name))
            .Where(x => x != "value__")
            .Distinct(StringComparer.Ordinal).Take(512).ToArray();
        return choices.Length == 0 ? null : "Enum";
    }

    private static string ResolveTypeName(MetadataReader reader, EntityHandle handle)
    {
        if (handle.Kind == HandleKind.TypeDefinition)
        {
            var type = reader.GetTypeDefinition((TypeDefinitionHandle)handle);
            return FullName(reader.GetString(type.Namespace), reader.GetString(type.Name));
        }
        if (handle.Kind == HandleKind.TypeReference)
        {
            var type = reader.GetTypeReference((TypeReferenceHandle)handle);
            return FullName(reader.GetString(type.Namespace), reader.GetString(type.Name));
        }
        return "";
    }

    private static string FullName(string ns, string name) =>
        ns.Length == 0 ? name : ns + "." + name;

    private static bool IsLegalXmlName(string name) =>
        name.Length is > 0 and <= 100 &&
        (char.IsLetter(name[0]) || name[0] == '_') &&
        name.Skip(1).All(c => char.IsLetterOrDigit(c) || c is '_' or '-');

    private sealed class MetadataTypeNames : ISignatureTypeProvider<string, object?>
    {
        public string GetArrayType(string type, ArrayShape shape) =>
            FormatArrayTypeName(type, shape.Rank, isSzArray: false);
        public string GetByReferenceType(string type) => type + "&";
        public string GetFunctionPointerType(MethodSignature<string> signature) => "function*";
        public string GetGenericInstantiation(string genericType,
            ImmutableArray<string> typeArguments) =>
            genericType + "<" + string.Join(",", typeArguments) + ">";
        public string GetGenericMethodParameter(object? context, int index) => "!!" + index;
        public string GetGenericTypeParameter(object? context, int index) => "!" + index;
        public string GetModifiedType(string modifier, string unmodifiedType, bool required) =>
            unmodifiedType;
        public string GetPinnedType(string type) => type;
        public string GetPointerType(string type) => type + "*";
        public string GetPrimitiveType(PrimitiveTypeCode type) => type switch
        {
            PrimitiveTypeCode.Void => "System.Void",
            PrimitiveTypeCode.Boolean => "System.Boolean",
            PrimitiveTypeCode.Byte => "System.Byte",
            PrimitiveTypeCode.SByte => "System.SByte",
            PrimitiveTypeCode.Int16 => "System.Int16",
            PrimitiveTypeCode.UInt16 => "System.UInt16",
            PrimitiveTypeCode.Int32 => "System.Int32",
            PrimitiveTypeCode.UInt32 => "System.UInt32",
            PrimitiveTypeCode.Int64 => "System.Int64",
            PrimitiveTypeCode.UInt64 => "System.UInt64",
            PrimitiveTypeCode.Single => "System.Single",
            PrimitiveTypeCode.Double => "System.Double",
            PrimitiveTypeCode.String => "System.String",
            PrimitiveTypeCode.Object => "System.Object",
            _ => type.ToString()
        };
        public string GetSZArrayType(string type) =>
            FormatArrayTypeName(type, 1, isSzArray: true);
        public string GetTypeFromDefinition(MetadataReader reader,
            TypeDefinitionHandle handle, byte rawKind)
        {
            var type = reader.GetTypeDefinition(handle);
            return FullName(reader.GetString(type.Namespace), reader.GetString(type.Name));
        }
        public string GetTypeFromReference(MetadataReader reader,
            TypeReferenceHandle handle, byte rawKind)
        {
            var type = reader.GetTypeReference(handle);
            return FullName(reader.GetString(type.Namespace), reader.GetString(type.Name));
        }
        public string GetTypeFromSpecification(MetadataReader reader, object? context,
            TypeSpecificationHandle handle, byte rawKind) =>
            reader.GetTypeSpecification(handle).DecodeSignature(this, context);
    }
}
