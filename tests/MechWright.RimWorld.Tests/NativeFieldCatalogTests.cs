using System.Xml.Linq;
using MechWright.RimWorld;
using Xunit;

namespace MechWright.RimWorld.Tests;

public sealed class NativeFieldCatalogTests
{
    private static NativeFieldCatalog Create()
    {
        var core = new VanillaMechanoidLibrary.SourceDef(
            "ThingDef", "Mech_One", null, null, "Core", "Core.xml",
            XElement.Parse("<ThingDef><defName>Mech_One</defName><statBases><MoveSpeed>3.9</MoveSpeed></statBases><tools><li><power>8</power></li></tools></ThingDef>"));
        var biotech = new VanillaMechanoidLibrary.SourceDef(
            "ThingDef", "Mech_Two", null, null, "Biotech", "Biotech.xml",
            XElement.Parse("<ThingDef><defName>Mech_Two</defName><statBases><MoveSpeed>4.7</MoveSpeed><BandwidthCost>3</BandwidthCost></statBases></ThingDef>"));
        return NativeFieldCatalog.Build([core, biotech]);
    }

    [Fact]
    public void DiscoversCrossDlcScalarsAndLabelsObservedTypes()
    {
        var catalog = Create();
        var speed = Assert.Single(catalog.For("ThingDef").Where(x => x.Path == "statBases/MoveSpeed"));
        Assert.Equal("Number", speed.ObservedType);
        Assert.Equal(2, speed.Observations);
        Assert.Contains("Core", speed.SourcePackages);
        Assert.Contains("Biotech", speed.SourcePackages);
        Assert.True(speed.CanInsert);
    }

    [Fact]
    public void DoesNotOfferDirectInsertionIntoListMembers()
    {
        var field = Assert.Single(Create().For("ThingDef").Where(x => x.Path.EndsWith("li/power")));
        Assert.False(field.CanInsert);
        var doc = DefDocument.Parse("<Defs><ThingDef><defName>MP_X</defName></ThingDef></Defs>");
        Assert.Throws<InvalidOperationException>(() =>
            NativeFieldCatalog.Apply(doc, doc.Definitions().Single(), field, "12"));
    }

    [Fact]
    public void ApplyingSelectedObservedFieldIsExplicitAndUndoable()
    {
        var field = Assert.Single(Create().For("ThingDef").Where(x => x.Path == "statBases/MoveSpeed"));
        var document = DefDocument.Parse("<Defs><ThingDef><defName>MP_X</defName></ThingDef></Defs>");
        var original = document.Export();
        Assert.False(document.IsDirty);
        NativeFieldCatalog.Apply(document, document.Definitions().Single(), field, "4.5");
        Assert.Contains("<MoveSpeed>4.5</MoveSpeed>", document.Export());
        Assert.True(document.Undo());
        Assert.Equal(original, document.Export());
    }

    [Fact]
    public void FieldsAreRestrictedToTheirOwnDefType()
    {
        var field = Assert.Single(Create().For("ThingDef").Where(x => x.Path == "statBases/MoveSpeed"));
        var doc = DefDocument.Parse("<Defs><PawnKindDef><defName>MP_X</defName></PawnKindDef></Defs>");
        Assert.Throws<ArgumentException>(() =>
            NativeFieldCatalog.Apply(doc, doc.Definitions().Single(), field, "4.5"));
    }
    [Fact]
    public void PolymorphicAndCollectionLeavesRemainVisibleButCannotBeInserted()
    {
        var source = new VanillaMechanoidLibrary.SourceDef(
            "ThingDef", "MP_Fixture", null, null, "Biotech", "Fixture.xml",
            XElement.Parse("<ThingDef><defName>MP_Fixture</defName>" +
                "<comps><li Class='CompProperties_Test'><cooldown>12</cooldown></li></comps>" +
                "<verbs><li><range>20</range></li></verbs>" +
                "<lifeStages><li><label>adult</label></li></lifeStages>" +
                "<race><baseBodySize>1.2</baseBodySize></race></ThingDef>"));
        var catalog = NativeFieldCatalog.Build([source]);
        Assert.False(catalog.For("ThingDef").Single(x =>
            x.Path == "comps/li/cooldown").CanInsert);
        Assert.False(catalog.For("ThingDef").Single(x =>
            x.Path == "verbs/li/range").CanInsert);
        Assert.False(catalog.For("ThingDef").Single(x =>
            x.Path == "lifeStages/li/label").CanInsert);
        Assert.True(catalog.For("ThingDef").Single(x =>
            x.Path == "race/baseBodySize").CanInsert);
        var document = DefDocument.Parse(
            "<Defs><ThingDef><defName>MP_New</defName></ThingDef></Defs>");
        var before = document.Export();
        Assert.Throws<InvalidOperationException>(() => NativeFieldCatalog.Apply(
            document, document.Definitions().Single(),
            catalog.For("ThingDef").Single(x => x.Path == "comps/li/cooldown"), "10"));
        Assert.Equal(before, document.Export());
    }

    [Fact]
    public void PolymorphicParentLeafIsObservedButNotOfferedAsScalarInsertion()
    {
        var source = new VanillaMechanoidLibrary.SourceDef(
            "ThingDef", "MP_Fixture", null, null, "Biotech", "Fixture.xml",
            XElement.Parse("<ThingDef><defName>MP_Fixture</defName>" +
                "<race Class='CustomRaceProperties'><baseBodySize>1.2</baseBodySize></race>" +
                "<statBases><MoveSpeed>4.2</MoveSpeed></statBases></ThingDef>"));
        var catalog = NativeFieldCatalog.Build([source]);
        Assert.False(catalog.For("ThingDef").Single(x =>
            x.Path == "race/baseBodySize").CanInsert);
        Assert.True(catalog.For("ThingDef").Single(x =>
            x.Path == "statBases/MoveSpeed").CanInsert);
    }

    [Fact]
    public void CraftedCollectionPathCannotBypassInsertionGuard()
    {
        var field = new NativeFieldCatalog.Field(
            "ThingDef", "comps/li/cooldown", "12", "Integer", "Fixture", 1, true);
        var doc = DefDocument.Parse("<Defs><ThingDef><defName>MP_X</defName></ThingDef></Defs>");
        var before = doc.Export();
        Assert.Throws<InvalidOperationException>(() =>
            NativeFieldCatalog.Apply(doc, doc.Definitions().Single(), field, "10"));
        Assert.Equal(before, doc.Export());
        Assert.False(doc.IsDirty);
    }

    [Fact]
    public void ExistingPolymorphicParentRejectsScalarApplyWithoutMutation()
    {
        var field = Assert.Single(Create().For("ThingDef")
            .Where(x => x.Path == "statBases/MoveSpeed"));
        var document = DefDocument.Parse(
            "<Defs><ThingDef><defName>MP_X</defName>" +
            "<statBases Class='CustomStats'><MoveSpeed>3</MoveSpeed></statBases>" +
            "</ThingDef></Defs>");
        var before = document.Export();
        Assert.Throws<InvalidOperationException>(() =>
            NativeFieldCatalog.Apply(document, document.Definitions().Single(), field, "5"));
        Assert.Equal(before, document.Export());
        Assert.False(document.IsDirty);
    }

    [Fact]
    public void RepeatedDestinationDoesNotSilentlyEditFirstSibling()
    {
        var field = Assert.Single(Create().For("ThingDef")
            .Where(x => x.Path == "statBases/MoveSpeed"));
        var document = DefDocument.Parse(
            "<Defs><ThingDef><defName>MP_X</defName>" +
            "<statBases><MoveSpeed>3</MoveSpeed><MoveSpeed>4</MoveSpeed></statBases>" +
            "</ThingDef></Defs>");
        var before = document.Export();
        Assert.Throws<InvalidOperationException>(() =>
            NativeFieldCatalog.Apply(document, document.Definitions().Single(), field, "5"));
        Assert.Equal(before, document.Export());
        Assert.False(document.IsDirty);
    }


    [Fact]
    public void CustomStatModifierMapLeavesAreObservedButNeverOfferedAsScalarInsertion()
    {
        // StatModifier uses LoadDataFromXmlCustom: the child tag is a StatDef
        // cross-reference key, not an ordinary CLR member name.
        var source = new VanillaMechanoidLibrary.SourceDef(
            "ThingDef", "MP_StatMap", null, null, "Core", "StatMap.xml",
            XElement.Parse("<ThingDef><defName>MP_StatMap</defName>" +
                "<statOffsets><Beauty>2.5</Beauty></statOffsets></ThingDef>"));
        var field = Assert.Single(NativeFieldCatalog.Build([source]).For("ThingDef")
            .Where(x => x.Path == "statOffsets/Beauty"));

        Assert.False(field.CanInsert);
        var crafted = field with { CanInsert = true };
        var document = DefDocument.Parse(
            "<Defs><ThingDef><defName>MP_NewStatMap</defName></ThingDef></Defs>");
        var before = document.Export();
        Assert.Throws<InvalidOperationException>(() => NativeFieldCatalog.Apply(
            document, document.Definitions().Single(), crafted, "3.0"));
        Assert.Equal(before, document.Export());
        Assert.False(document.IsDirty);
    }

    [Fact]
    public void EvidenceKeepsSeparateSourceFilesAndHashesForSameField()
    {
        var first = new VanillaMechanoidLibrary.SourceDef(
            "ThingDef", "MP_One", null, null, "Biotech", "absolute/one.xml",
            XElement.Parse("<ThingDef><statBases><MoveSpeed>4.1</MoveSpeed></statBases></ThingDef>"))
        {
            SourceRelativePath = "Defs/One.xml",
            SourceSha256 = new string('A', 64)
        };
        var second = new VanillaMechanoidLibrary.SourceDef(
            "ThingDef", "MP_Two", null, null, "Biotech", "absolute/two.xml",
            XElement.Parse("<ThingDef><statBases><MoveSpeed>4.2</MoveSpeed></statBases></ThingDef>"))
        {
            SourceRelativePath = "Defs/Two.xml",
            SourceSha256 = new string('B', 64)
        };

        var rows = NativeFieldCatalog.Build([first, second]).EvidenceRows
            .Where(x => x.Path == "statBases/MoveSpeed").ToArray();

        Assert.Equal(2, rows.Length);
        Assert.Equal(new[] { "Defs/One.xml", "Defs/Two.xml" },
            rows.Select(x => x.SourceRelativePath).ToArray());
        Assert.Equal(new string('A', 64), rows[0].SourceSha256);
        Assert.Equal(new string('B', 64), rows[1].SourceSha256);
        Assert.All(rows, row => Assert.Equal("Biotech", row.Package));
    }


}
