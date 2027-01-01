using MechWright.RimWorld;
using Xunit;

namespace MechWright.RimWorld.Tests
{

public sealed class GameAssemblyFieldCatalogTests
{
    [Fact]
    public void ReadsFieldsAndEnumsFromPeMetadataWithoutExecutingAnyAssemblyCode()
    {
        var catalog = GameAssemblyFieldCatalog.Read(typeof(FixtureModels.ThingDef).Assembly.Location);
        var identity = Assert.IsType<GameAssemblyFieldCatalog.AssemblyIdentity>(catalog.Identity);
        var assemblyPath = typeof(FixtureModels.ThingDef).Assembly.Location;
        Assert.Equal("MechWright.RimWorld.Tests", identity.Name);
        Assert.Equal(typeof(FixtureModels.ThingDef).Assembly.GetName().Version, identity.Version);
        Assert.Equal(typeof(FixtureModels.ThingDef).Module.ModuleVersionId, identity.ModuleVersionId);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            File.ReadAllBytes(assemblyPath))), identity.Sha256);
        Assert.Equal(Path.GetFileName(assemblyPath), identity.FileName);

        var fields = catalog.For("ThingDef");
        Assert.Contains(fields, x => x.Path == "description" && x.Kind == "Text" &&
            x.DeclaringType.EndsWith(".ThingDef", StringComparison.Ordinal) && !x.IsInherited);
        Assert.Contains(fields, x => x.Path == "description" && x.Kind == "Text" &&
            x.DeclaringType.EndsWith(".FakeDef", StringComparison.Ordinal) && x.IsInherited);
        Assert.Contains(fields, x => x.Path == "customFloat" && x.Kind == "Number");
        Assert.Contains(fields, x => x.Path == "race/needsRest" && x.Kind == "Boolean");
        var properties = catalog.PropertiesFor("ThingDef");
        Assert.Contains(properties, x => x.Path == "PublicValue" && x.HasGetter &&
            x.GetterIsPublic && x.HasSetter && x.SetterIsPublic && !x.IsInherited);
        Assert.Contains(properties, x => x.Path == "ReadOnlyValue" && x.HasGetter &&
            x.GetterIsPublic && !x.HasSetter && !x.SetterIsPublic);
        Assert.Contains(properties, x => x.Path == "PrivateSetValue" && x.HasGetter &&
            x.GetterIsPublic && x.HasSetter && !x.SetterIsPublic);
        Assert.Contains(properties, x => x.Path == "InheritedValue" && x.IsInherited &&
            x.DeclaringType.EndsWith(".FakeDef", StringComparison.Ordinal));
        Assert.Equal(7, properties.Count);
        var nestedProperty = Assert.Single(properties.Where(x => x.Path == "race/NestedValue"));
        Assert.Equal("System.Single", nestedProperty.TypeName);
        Assert.False(nestedProperty.IsInherited);
        var inheritedNestedProperty = Assert.Single(properties.Where(x =>
            x.Path == "race/InheritedNestedValue"));
        Assert.True(inheritedNestedProperty.IsInherited);
        Assert.Equal("InheritedRaceProperties", inheritedNestedProperty.DeclaringType.Split('.').Last());
        Assert.Contains(fields, x => x.Path == "race/baseBodySize" && x.Kind == "Number");
        var inheritedRaceField = Assert.Single(fields.Where(x =>
            x.Path == "race/inheritedRaceField"));
        Assert.Equal("InheritedRaceProperties", inheritedRaceField.DeclaringType.Split('.').Last());
        Assert.True(inheritedRaceField.IsInherited);
        var weight = Assert.Single(fields.Where(x => x.Path == "race/mechWeightClass"));
        Assert.Equal("Enum", weight.Kind);
        Assert.Contains("Heavy", weight.Choices);
        Assert.DoesNotContain(fields, x => x.Path == "staticTag");
        Assert.DoesNotContain(fields, x => x.Path == "defName");
        Assert.DoesNotContain(fields, x => x.Path == "tools");
        var collections = catalog.CollectionsFor("ThingDef");
        Assert.Contains(collections, x => x.Path == "race/tools" &&
            x.MemberKind == "Field" && x.GenericDefinition == "System.Collections.Generic.List`1" &&
            x.Arity == 1 && x.ElementType == "System.String" &&
            x.KeyType == null && x.ValueType == null);
        Assert.Contains(collections, x => x.Path == "customWeights" &&
            x.MemberKind == "Property" &&
            x.GenericDefinition == "System.Collections.Generic.Dictionary`2" &&
            x.Arity == 2 && x.ElementType == null &&
            x.KeyType == "System.String" && x.ValueType == "System.Single");
        Assert.Contains(collections, x => x.Path == "inheritedItems" &&
            x.IsInherited && x.DeclaringType.EndsWith(".FakeDef", StringComparison.Ordinal) &&
            x.ElementType == "System.Int32");
        Assert.Contains(collections, x => x.Path == "race/customPayloads" &&
            x.ElementType == "MechWright.RimWorld.Tests.FixtureModels.FixturePayload");
        Assert.Equal(4, collections.Count);
        var customLoader = Assert.Single(catalog.CustomXmlLoaders.Where(x =>
            x.DeclaringType.EndsWith(".FixturePayload", StringComparison.Ordinal)));
        Assert.Equal("LoadDataFromXmlCustom", customLoader.MethodName);
        Assert.Equal("System.Void", customLoader.ReturnType);
        Assert.Equal(new[] { "System.Xml.XmlNode" }, customLoader.ParameterTypes);
        Assert.True(customLoader.IsPublic);
        Assert.False(customLoader.IsStatic);
        Assert.Contains(catalog.For("PawnKindDef"), x =>
            x.Path == "combatPower" && x.Kind == "Number");
    }

    [Theory]
    [InlineData("T", 1, true, "T[]")]
    [InlineData("T", 1, false, "T[*]")]
    [InlineData("T", 2, false, "T[,]")]
    [InlineData("T", 3, false, "T[,,]")]
    public void FormatsArraySignaturesWithoutLosingShape(
        string elementType, int rank, bool isSzArray, string expected)
    {
        Assert.Equal(expected,
            GameAssemblyFieldCatalog.FormatArrayTypeName(elementType, rank, isSzArray));
    }

    [Fact]
    public void RejectsInvalidArrayRanks()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            GameAssemblyFieldCatalog.FormatArrayTypeName("T", 0, false));
        Assert.Throws<ArgumentException>(() =>
            GameAssemblyFieldCatalog.FormatArrayTypeName("T", 2, true));
    }

    [Fact]
    public void ReadsClrInheritanceAndInterfaceMetadataWithoutClaimingXmlSupport()
    {
        var catalog = GameAssemblyTypeCatalog.Read(
            typeof(FixtureModels.DerivedComponentProperties).Assembly.Location);
        var baseType = Assert.IsType<GameAssemblyTypeCatalog.TypeEntry>(
            catalog.Find(typeof(FixtureModels.BaseComponentProperties).FullName!));
        var derived = Assert.IsType<GameAssemblyTypeCatalog.TypeEntry>(
            catalog.Find(typeof(FixtureModels.DerivedComponentProperties).FullName!));

        Assert.Equal(typeof(object).FullName, baseType.BaseType);
        Assert.True(baseType.IsAbstract);
        Assert.False(baseType.IsSealed);
        Assert.Equal(typeof(FixtureModels.BaseComponentProperties).FullName, derived.BaseType);
        Assert.True(derived.IsSealed);
        Assert.Contains(typeof(FixtureModels.IFixtureMarker).FullName!, derived.Interfaces);
        Assert.Equal(derived.FullName, Assert.Single(catalog.DerivedFrom(baseType.FullName)).FullName);
        Assert.Equal(typeof(FixtureModels.DerivedComponentProperties).Assembly.GetName().Name,
            catalog.Identity.Name);
    }

    [Fact]
    public void RejectsNonAssembliesWithoutAttemptingToLoadThem()
    {
        var file = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".dll");
        try
        {
            File.WriteAllBytes(file, new byte[2048]);
            Assert.Throws<BadImageFormatException>(() =>
                GameAssemblyFieldCatalog.Read(file));
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public async Task FindsDllMetadataAlongsideInstalledCoreXmlInSingleScan()
    {
        var root = Path.Combine(Path.GetTempPath(), "MechWright_Metadata_" +
            Guid.NewGuid().ToString("N"));
        var defs = Path.Combine(root, "Data", "Core", "Defs");
        var managed = Path.Combine(root, "RimWorldWin64_Data", "Managed");
        Directory.CreateDirectory(defs);
        Directory.CreateDirectory(managed);
        try
        {
            File.WriteAllText(Path.Combine(defs, "Fixture.xml"),
                "<Defs><ThingDef><defName>Fixture</defName><statBases>" +
                "<MoveSpeed>4.5</MoveSpeed></statBases></ThingDef></Defs>");
            File.Copy(typeof(FixtureModels.ThingDef).Assembly.Location,
                Path.Combine(managed, "Assembly-CSharp.dll"));
            var assemblyPath = Path.Combine(managed, "Assembly-CSharp.dll");
            var expectedHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                File.ReadAllBytes(assemblyPath)));
            var scan = await DefCatalog.ScanFullAsync(root);
            Assert.True(scan.IsGameInstallation);
            Assert.Equal(expectedHash, scan.GameFields.Identity?.Sha256);
            Assert.Equal(typeof(FixtureModels.ThingDef).Module.ModuleVersionId,
                scan.GameFields.Identity?.ModuleVersionId);
            Assert.Contains(scan.NativeFields.For("ThingDef"),
                x => x.Path == "statBases/MoveSpeed");
            Assert.Contains(scan.GameFields.For("ThingDef"),
                x => x.Path == "customFloat" && x.Kind == "Number");
            Assert.Contains(InspectorFieldCatalog.For("ThingDef", scan.NativeFields,
                scan.GameFields), x => x.Path == "customFloat" &&
                x.IsAssemblyCandidate && !x.IsObserved);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void InspectorMarksClrOnlyCandidatesAndKeepsBuiltInPriority()
    {
        var metadata = GameAssemblyFieldCatalog.Read(typeof(FixtureModels.ThingDef).Assembly.Location);
        var fields = InspectorFieldCatalog.For("ThingDef", NativeFieldCatalog.Empty, metadata);
        Assert.Contains(fields, x => x.Path == "customFloat" &&
            x.Kind == "Number" && x.SourceLabel.Contains("候选"));
        Assert.Single(fields.Where(x => x.Path == "race/baseBodySize"));
        var known = fields.Single(x => x.Path == "race/baseBodySize");
        Assert.True(known.IsStarter);
        Assert.Contains(fields, x => x.Path == "race/mechWeightClass" &&
            x.Kind == "Enum" && x.Choices.Contains("Heavy"));
        Assert.DoesNotContain(fields, x => x.Path == "combatPower");
    }
}
}

namespace MechWright.RimWorld.Tests.FixtureModels
{
    public interface IFixtureMarker { }
    public abstract class BaseComponentProperties { }
    public sealed class DerivedComponentProperties : BaseComponentProperties, IFixtureMarker { }

    public class FakeDef
    {
        public string description = "";
        public string defName = "";
        public string InheritedValue { get; set; } = "";
        public List<int> inheritedItems = [];
        private float privateField;
    }

    public enum WeightClass { Light, Medium, Heavy }

    public sealed class FixturePayload
    {
        public float amount;
        public void LoadDataFromXmlCustom(System.Xml.XmlNode node) { }
        public void LoadDataFromXmlCustom(string ignored) { }
    }

    public class InheritedRaceProperties
    {
        public float inheritedRaceField;
        public float InheritedNestedValue { get; set; }
    }

    public sealed class RaceProperties : InheritedRaceProperties
    {
        public float baseBodySize;
        public bool needsRest;
        public WeightClass mechWeightClass;
        public List<string> tools = [];
        public List<FixturePayload> customPayloads = [];
        public float NestedValue { get; set; }
    }

    public sealed class ThingDef : FakeDef
    {
        public new string description = "";
        public static string staticTag = "";
        public float customFloat;
        public RaceProperties race = new();
        public string label = "";
        public float PublicValue { get; set; }
        public float ReadOnlyValue => 1f;
        public float PrivateSetValue { get; private set; }
        public Dictionary<string, float> customWeights { get; set; } = [];
    }

    public sealed class PawnKindDef : FakeDef
    {
        public float combatPower;
    }
}
