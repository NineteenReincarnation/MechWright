using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace MechWright.RimWorld;

/// <summary>
/// Read-only CLR type-shape inventory from one PE image. It records inheritance
/// and interface metadata only; it does not establish XML Class validity,
/// assignability at runtime, or RimWorld deserialization support.
/// </summary>
public sealed class GameAssemblyTypeCatalog
{
    public sealed record AssemblyIdentity(
        string FileName, string Name, Version Version, Guid ModuleVersionId, string Sha256);

    public sealed record TypeEntry(
        string FullName,
        string Namespace,
        string Name,
        string? BaseType,
        IReadOnlyList<string> Interfaces,
        string? DeclaringType,
        int GenericParameterCount,
        bool IsPublic,
        bool IsNestedPublic,
        bool IsAbstract,
        bool IsSealed,
        bool IsInterface);

    private readonly IReadOnlyDictionary<string, TypeEntry> _byName;

    private GameAssemblyTypeCatalog(AssemblyIdentity identity,
        IReadOnlyDictionary<string, TypeEntry> byName)
    {
        Identity = identity;
        _byName = byName;
    }

    public AssemblyIdentity Identity { get; }
    public IReadOnlyList<TypeEntry> Types => _byName.Values
        .OrderBy(x => x.FullName, StringComparer.Ordinal).ToArray();
    public int Count => _byName.Count;

    public TypeEntry? Find(string fullName) => _byName.GetValueOrDefault(fullName);

    public IReadOnlyList<TypeEntry> DerivedFrom(string fullName) => Types
        .Where(x => string.Equals(x.BaseType, fullName, StringComparison.Ordinal))
        .ToArray();

    public static GameAssemblyTypeCatalog Read(string assemblyPath,
        CancellationToken token = default)
    {
        var file = new FileInfo(assemblyPath);
        if (!file.Exists || file.Length is < 1024 or > 160_000_000)
            throw new InvalidDataException("程序集不存在，或其大小不在允许的读取范围。");

        token.ThrowIfCancellationRequested();
        var image = File.ReadAllBytes(file.FullName);
        var hash = Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(image));
        using var stream = new MemoryStream(image, writable: false);
        using var pe = new PEReader(stream);
        if (!pe.HasMetadata)
            throw new BadImageFormatException("所选文件不包含 .NET 元数据。");

        var reader = pe.GetMetadataReader();
        if (!reader.IsAssembly)
            throw new BadImageFormatException("所选文件不是 .NET 程序集。");

        var assembly = reader.GetAssemblyDefinition();
        var module = reader.GetModuleDefinition();
        var identity = new AssemblyIdentity(file.Name,
            reader.GetString(assembly.Name), assembly.Version,
            reader.GetGuid(module.Mvid), hash);
        var signatures = new TypeNameProvider();
        var entries = new Dictionary<string, TypeEntry>(StringComparer.Ordinal);

        string FullName(TypeDefinitionHandle handle)
        {
            var type = reader.GetTypeDefinition(handle);
            var name = reader.GetString(type.Name);
            var parent = type.GetDeclaringType();
            if (!parent.IsNil) return FullName(parent) + "+" + name;
            var ns = reader.GetString(type.Namespace);
            return ns.Length == 0 ? name : ns + "." + name;
        }

        string TypeName(EntityHandle handle) => handle.Kind switch
        {
            HandleKind.TypeDefinition => FullName((TypeDefinitionHandle)handle),
            HandleKind.TypeReference => ReferenceName((TypeReferenceHandle)handle),
            HandleKind.TypeSpecification => reader
                .GetTypeSpecification((TypeSpecificationHandle)handle)
                .DecodeSignature(signatures, null),
            _ => ""
        };

        string ReferenceName(TypeReferenceHandle handle)
        {
            var type = reader.GetTypeReference(handle);
            var name = reader.GetString(type.Name);
            var ns = reader.GetString(type.Namespace);
            if (type.ResolutionScope.Kind == HandleKind.TypeReference)
                return ReferenceName((TypeReferenceHandle)type.ResolutionScope) + "+" + name;
            return ns.Length == 0 ? name : ns + "." + name;
        }

        foreach (var handle in reader.TypeDefinitions)
        {
            token.ThrowIfCancellationRequested();
            var type = reader.GetTypeDefinition(handle);
            var attrs = type.Attributes;
            var visibility = attrs & TypeAttributes.VisibilityMask;
            var declaring = type.GetDeclaringType();
            var interfaces = type.GetInterfaceImplementations()
                .Select(reader.GetInterfaceImplementation)
                .Select(x => TypeName(x.Interface))
                .Where(x => x.Length != 0)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToArray();
            var fullName = FullName(handle);
            entries.TryAdd(fullName, new TypeEntry(
                fullName,
                reader.GetString(type.Namespace),
                reader.GetString(type.Name),
                type.BaseType.IsNil ? null : TypeName(type.BaseType),
                interfaces,
                declaring.IsNil ? null : FullName(declaring),
                type.GetGenericParameters().Count,
                visibility == TypeAttributes.Public,
                visibility == TypeAttributes.NestedPublic,
                (attrs & TypeAttributes.Abstract) != 0,
                (attrs & TypeAttributes.Sealed) != 0,
                (attrs & TypeAttributes.Interface) != 0));
        }

        return new GameAssemblyTypeCatalog(identity, entries);
    }

    private sealed class TypeNameProvider : ISignatureTypeProvider<string, object?>
    {
        public string GetArrayType(string type, ArrayShape shape) =>
            type + "[" + new string(',', Math.Max(0, shape.Rank - 1)) + "]";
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
            PrimitiveTypeCode.Char => "System.Char",
            PrimitiveTypeCode.SByte => "System.SByte",
            PrimitiveTypeCode.Byte => "System.Byte",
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
        public string GetSZArrayType(string type) => type + "[]";
        public string GetTypeFromDefinition(MetadataReader reader,
            TypeDefinitionHandle handle, byte rawKind)
        {
            var type = reader.GetTypeDefinition(handle);
            var name = reader.GetString(type.Name);
            var parent = type.GetDeclaringType();
            if (!parent.IsNil)
            {
                var parentName = GetTypeFromDefinition(reader, parent, rawKind);
                return parentName + "+" + name;
            }
            var ns = reader.GetString(type.Namespace);
            return ns.Length == 0 ? name : ns + "." + name;
        }
        public string GetTypeFromReference(MetadataReader reader,
            TypeReferenceHandle handle, byte rawKind)
        {
            var type = reader.GetTypeReference(handle);
            var name = reader.GetString(type.Name);
            if (type.ResolutionScope.Kind == HandleKind.TypeReference)
                return GetTypeFromReference(reader,
                    (TypeReferenceHandle)type.ResolutionScope, rawKind) + "+" + name;
            var ns = reader.GetString(type.Namespace);
            return ns.Length == 0 ? name : ns + "." + name;
        }
        public string GetTypeFromSpecification(MetadataReader reader, object? context,
            TypeSpecificationHandle handle, byte rawKind) =>
            reader.GetTypeSpecification(handle).DecodeSignature(this, context);
    }
}
