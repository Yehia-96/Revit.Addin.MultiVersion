using System;
using MH.RevitTools.Database.Link;

namespace MH.RevitTools.Database.Tests.Link;

// P4: a parameter goes where its categories in revit.ParameterCategories say, no longer by revit.Parameters' Target.
public sealed class LinkParameterTests
{
    private static LinkParameter On(params string[] categories) =>
        new(61, Guid.NewGuid(), "BAU-GEO-Dicke", "BAU", "GEO", "Dicke", "Double", "m", categories);

    // P6: the Parameterliste's Parameter-ID and IFC Pset, for the IFC export's file.
    [Fact]
    public void CodeAndPset_AreTrimmed_AndBlankOnesAreNone()
    {
        var dicke = new LinkParameter(61, Guid.NewGuid(), "BAU-GEO-Dicke", "BAU", "GEO", "Dicke", "Double", "m",
            new[] { "OST_GenericModel" }, " 00061 ", " Bauteilinformation ");
        var blank = new LinkParameter(62, Guid.NewGuid(), "BAU-GEO-Breite", "BAU", "GEO", "Breite", "Double", "m",
            new[] { "OST_GenericModel" }, " ", "");

        Assert.Equal("00061", dicke.Code);
        Assert.Equal("Bauteilinformation", dicke.Pset);
        Assert.Null(blank.Code);
        Assert.Null(blank.Pset);
        Assert.Null(On("OST_GenericModel").Code);
        Assert.Null(On("OST_GenericModel").Pset);
    }

    [Fact]
    public void OnAModelCategory_GoesOnElementsOnly()
    {
        LinkParameter parameter = On("OST_GenericModel");

        Assert.True(parameter.IsOnElements);
        Assert.False(parameter.IsOnMaterials);
        Assert.True(parameter.GoesOn(LinkTarget.Object));
        Assert.False(parameter.GoesOn(LinkTarget.Material));
    }

    [Fact]
    public void OnMaterials_GoesOnMaterialsOnly()
    {
        LinkParameter parameter = On(LinkParameter.MaterialsCategory);

        Assert.False(parameter.IsOnElements);
        Assert.True(parameter.IsOnMaterials);
        Assert.False(parameter.GoesOn(LinkTarget.Object));
        Assert.True(parameter.GoesOn(LinkTarget.Material));
    }

    [Fact]
    public void OnBoth_GoesOnBoth()
    {
        LinkParameter parameter = On(LinkParameter.MaterialsCategory, "OST_GenericModel");

        Assert.True(parameter.GoesOn(LinkTarget.Object));
        Assert.True(parameter.GoesOn(LinkTarget.Material));
    }

    // A category the views don't map yet gives none: Check parameters says why it can't be added, and its values count
    // as of elements, as everything but a material's parameter did before.
    [Fact]
    public void WithoutACategory_CountsAsOnElements()
    {
        LinkParameter none = On();
        LinkParameter unknown = new(8, Guid.NewGuid(), "BAU-GEO-Wandstärke", "BAU", "GEO", "Wandstärke", "Double", "cm", null);

        Assert.True(none.IsOnElements);
        Assert.False(none.IsOnMaterials);
        Assert.Empty(unknown.Categories);
        Assert.True(unknown.GoesOn(LinkTarget.Object));
        Assert.False(unknown.GoesOn(LinkTarget.Material));
    }
}
