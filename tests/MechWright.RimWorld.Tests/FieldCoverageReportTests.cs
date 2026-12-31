using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MechWright.RimWorld;
using Xunit;

namespace MechWright.RimWorld.Tests;

public sealed class FieldCoverageReportTests
{
    [Fact]
    public async Task ScanAndEvidenceExportsRetainPackageRelativePathAndExactFileHash()
    {
        var root = Path.Combine(Path.GetTempPath(), "mechwright-field-evidence-" +
            Guid.NewGuid().ToString("N"));
        var defs = Path.Combine(root, "Data", "Core", "Defs");
        Directory.CreateDirectory(defs);
        var managed = Path.Combine(root, "RimWorldWin64_Data", "Managed");
        Directory.CreateDirectory(managed);
        // The scanner only populates AssemblyIdentity when the expected
        // game Managed layout contains Assembly-CSharp.dll. Use this test
        // assembly as a synthetic PE fixture; it is not official game data.
        var fixtureAssembly = Path.Combine(managed, "Assembly-CSharp.dll");
        File.Copy(typeof(FieldCoverageReportTests).Assembly.Location, fixtureAssembly);
        try
        {
            const string xml = "<Defs><ThingDef><defName>MP_EvidenceFixture</defName>" +
                "<statBases Class=\"MechWright.RimWorld.Tests.FixtureModels.FixturePayload\">" +
                "<MoveSpeed>4.2</MoveSpeed></statBases></ThingDef></Defs>";
            var file = Path.Combine(defs, "Units.xml");
            await File.WriteAllTextAsync(file, xml, new UTF8Encoding(false));
            var expectedHash = Convert.ToHexString(SHA256.HashData(
                await File.ReadAllBytesAsync(file)));

            var scan = await DefCatalog.ScanFullAsync(root);
            Assert.True(scan.IsGameInstallation);
            var row = Assert.Single(scan.NativeFields.EvidenceRows.Where(x =>
                x.Path == "statBases/MoveSpeed"));
            Assert.Equal("Units.xml", row.SourceRelativePath);
            Assert.Equal(expectedHash, row.SourceSha256);

            var assemblyIdentity = Assert.IsType<GameAssemblyFieldCatalog.AssemblyIdentity>(scan.GameFields.Identity);
            using var json = JsonDocument.Parse(FieldCoverageReport.GenerateSampleJson(scan));
            var jsonRow = Assert.Single(json.RootElement.GetProperty("Rows").EnumerateArray());
            Assert.Equal("Units.xml", jsonRow.GetProperty("SourceRelativePath").GetString());
            Assert.Equal(expectedHash, jsonRow.GetProperty("SourceSha256").GetString());
            Assert.Null(json.RootElement.GetProperty("GameBuild").GetString());
            var jsonIdentity = json.RootElement.GetProperty("AssemblyIdentity");
            Assert.Equal(assemblyIdentity.Name, jsonIdentity.GetProperty("Name").GetString());
            Assert.Equal(assemblyIdentity.Version.ToString(), jsonIdentity.GetProperty("Version").GetString());
            Assert.Equal(assemblyIdentity.ModuleVersionId.ToString("D"),
                jsonIdentity.GetProperty("ModuleVersionId").GetString());
            Assert.Equal(assemblyIdentity.Sha256, jsonIdentity.GetProperty("Sha256").GetString());

            var dllProperties = json.RootElement.GetProperty("DllPropertyCandidates")
                .EnumerateArray().ToArray();
            var publicValue = Assert.Single(dllProperties.Where(x =>
                x.GetProperty("DefType").GetString() == "ThingDef" &&
                x.GetProperty("Path").GetString() == "PublicValue"));
            Assert.Equal("仅在 DLL 中观察到",
                publicValue.GetProperty("Evidence").GetString());
            Assert.True(publicValue.GetProperty("GetterIsPublic").GetBoolean());
            Assert.True(publicValue.GetProperty("SetterIsPublic").GetBoolean());
            Assert.DoesNotContain(json.RootElement.GetProperty("DllCandidates").EnumerateArray(),
                x => x.GetProperty("Path").GetString() == "PublicValue");

            var dllCollections = json.RootElement.GetProperty("DllCollectionCandidates")
                .EnumerateArray().ToArray();
            var listCandidate = Assert.Single(dllCollections.Where(x =>
                x.GetProperty("DefType").GetString() == "ThingDef" &&
                x.GetProperty("Path").GetString() == "race/tools"));
            Assert.Equal("Field", listCandidate.GetProperty("MemberKind").GetString());
            Assert.Equal("System.Collections.Generic.List\u00601",
                listCandidate.GetProperty("GenericDefinition").GetString());
            Assert.Equal("System.String", listCandidate.GetProperty("ElementType").GetString());
            Assert.Equal("仅在 DLL 中观察到", listCandidate.GetProperty("Evidence").GetString());
            Assert.DoesNotContain(json.RootElement.GetProperty("Rows").EnumerateArray(),
                x => x.GetProperty("Path").GetString() == "race/tools");

            var customLoaders = json.RootElement.GetProperty("DllCustomXmlLoaders")
                .EnumerateArray().ToArray();
            var fixtureLoader = Assert.Single(customLoaders.Where(x =>
                x.GetProperty("DeclaringType").GetString()!.EndsWith(
                    ".FixturePayload", StringComparison.Ordinal)));
            Assert.Equal("LoadDataFromXmlCustom",
                fixtureLoader.GetProperty("MethodName").GetString());
            Assert.Equal("System.Void", fixtureLoader.GetProperty("ReturnType").GetString());
            Assert.Equal("System.Xml.XmlNode",
                fixtureLoader.GetProperty("ParameterTypes")[0].GetString());
            Assert.Equal("仅在 DLL 中观察到",
                fixtureLoader.GetProperty("Evidence").GetString());
            Assert.DoesNotContain(customLoaders, x =>
                x.GetProperty("ParameterTypes")[0].GetString() == "System.String");

            var loaderMatches = json.RootElement.GetProperty("LoaderClassContextMatches")
                .EnumerateArray().ToArray();
            var loaderMatch = Assert.Single(loaderMatches.Where(x =>
                x.GetProperty("Path").GetString() == "statBases/MoveSpeed"));
            Assert.Equal("MechWright.RimWorld.Tests.FixtureModels.FixturePayload",
                loaderMatch.GetProperty("MatchingLoaderDeclaringTypes")[0].GetString());
            Assert.Equal("仅在样本出现", loaderMatch.GetProperty("SampleEvidence").GetString());
            Assert.Equal("仅在 DLL 中观察到", loaderMatch.GetProperty("LoaderEvidence").GetString());
            Assert.True(loaderMatch.GetProperty("ExactNameMatchOnly").GetBoolean());
            Assert.False(loaderMatch.GetProperty("GameLoadVerified").GetBoolean());

            var markdown = FieldCoverageReport.Generate(scan);
            Assert.Contains("仅从程序集元数据推导的 CLR 属性", markdown,
                StringComparison.Ordinal);
            Assert.Contains("PublicValue", markdown, StringComparison.Ordinal);
            Assert.Contains("仅从程序集元数据推导的 CLR 集合成员", markdown,
                StringComparison.Ordinal);
            Assert.Contains("race/tools", markdown, StringComparison.Ordinal);
            Assert.Contains("仅从程序集元数据观察到的自定义 XML Loader 签名",
                markdown, StringComparison.Ordinal);
            Assert.Contains("LoadDataFromXmlCustom", markdown, StringComparison.Ordinal);
            Assert.Contains("XML Class 上下文与自定义 Loader 的精确名称关联", markdown, StringComparison.Ordinal);
            Assert.Contains("FixturePayload", markdown, StringComparison.Ordinal);

            var csv = FieldCoverageReport.GenerateSampleCsv(scan);
            Assert.StartsWith("def_type,xml_path,package,class_context,source_relative_path,source_sha256,observations,evidence_status,assembly_file_name,assembly_name,assembly_version,assembly_mvid,assembly_sha256\r\n",
                csv, StringComparison.Ordinal);
            Assert.Contains("\"" + assemblyIdentity.FileName + "\",\"" +
                assemblyIdentity.Name + "\"", csv, StringComparison.Ordinal);
            Assert.Contains("\"Units.xml\",\"" + expectedHash + "\"",
                csv, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
