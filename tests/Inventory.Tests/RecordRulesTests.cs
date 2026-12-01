using System.Globalization;
using Inventory.Api;

namespace Inventory.Tests;

public sealed class RecordRulesTests
{
    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_is_Sample_Item_7()
    {
        Assert.Equal(Sample.Item(7), RecordRules.ToItem(Sample.Valid(7)));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_is_RecordRules_ToItem_Sample_Valid_7_new_Dictionary_string_string()
    {
        Assert.Equal(RecordRules.ToItem(Sample.Valid(7), new Dictionary<string, string>()), RecordRules.ToItem(Sample.Valid(7)));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_null_is_Sample_Item_7()
    {
        Assert.Equal(Sample.Item(7), RecordRules.ToItem(Sample.Valid(7), null));
    }

    [Fact]
    public void RecordRules_ToItem_null_is_null()
    {
        Assert.Null(RecordRules.ToItem(null));
    }

    [Fact]
    public void RecordRules_ToItem_null_new_Dictionary_string_string_is_null()
    {
        Assert.Null(RecordRules.ToItem(null, new Dictionary<string, string>()));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Name_Item_7_Category_Tools_t_is_Sample_Item_7()
    {
        Assert.Equal(Sample.Item(7), RecordRules.ToItem(Sample.Valid(7) with { Name = " Item 7 ", Category = " Tools\t" }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Category_home_kitchen_Category_is_HOME_KITCHEN()
    {
        Assert.Equal("HOME & KITCHEN", RecordRules.ToItem(Sample.Valid(7) with { Category = "  home & kitchen " })!.Category);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Name_Barcode_Scanner_MK_1037_Name_is_BARCODE_SCANNER_MK_1037()
    {
        Assert.Equal("BARCODE SCANNER MK-1037", RecordRules.ToItem(Sample.Valid(7) with { Name = " Barcode Scanner MK-1037 " })!.Name);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Category_Office_Supplies_Category_is_RecordRules_ToItem_Sample_Valid_8_with_Category_OFFICE_SUPPLIES_Category()
    {
        Assert.Equal(RecordRules.ToItem(Sample.Valid(8) with { Category = "OFFICE SUPPLIES" })!.Category, RecordRules.ToItem(Sample.Valid(7) with { Category = "Office Supplies " })!.Category);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Id_null_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { Id = null }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_1_is_Sample_Item_1()
    {
        Assert.Equal(Sample.Item(1), RecordRules.ToItem(Sample.Valid(1)));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Id_0_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { Id = 0 }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Id_minus_1_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { Id = -1 }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Name_null_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { Name = null }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Name_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { Name = "  " }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Category_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { Category = "" }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Name_new_string_A_200_Name_Length_is_200()
    {
        Assert.Equal(200, RecordRules.ToItem(Sample.Valid(7) with { Name = " " + new string('A', 200) + " " })!.Name.Length);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Name_new_string_A_201_Name_Length_is_201()
    {
        Assert.Equal(201, RecordRules.ToItem(Sample.Valid(7) with { Name = new string('A', 201) })!.Name.Length);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Category_new_string_A_200_Category_Length_is_200()
    {
        Assert.Equal(200, RecordRules.ToItem(Sample.Valid(7) with { Category = " " + new string('A', 200) + " " })!.Category.Length);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Category_new_string_A_201_Category_Length_is_201()
    {
        Assert.Equal(201, RecordRules.ToItem(Sample.Valid(7) with { Category = new string('A', 201) })!.Category.Length);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Price_null_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { Price = null }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Price_minus_0_01m_Price_is_minus_0_01m()
    {
        Assert.Equal(-0.01m, RecordRules.ToItem(Sample.Valid(7) with { Price = -0.01m })!.Price);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Quantity_null_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { Quantity = null }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Quantity_minus_1_Quantity_is_minus_1()
    {
        Assert.Equal(-1, RecordRules.ToItem(Sample.Valid(7) with { Quantity = -1 })!.Quantity);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Quantity_0_Quantity_is_0()
    {
        Assert.Equal(0, RecordRules.ToItem(Sample.Valid(7) with { Quantity = 0 })!.Quantity);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_Price_0m_Price_is_0m()
    {
        Assert.Equal(0m, RecordRules.ToItem(Sample.Valid(7) with { Price = 0m })!.Price);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_null_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = null }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15T12_30_00_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15T12:30:00" }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_not_a_dateZ_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "not a dateZ" }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15T12_30_00_Z_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15T12:30:00.Z" }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15T12_30_00_00_00_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15T12:30:00.+00:00" }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15_12_30_00Z_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15 12:30:00Z" }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15T19_30_00_02_00_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15T19:30:00+02:00" }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15T19_30_00_00_00_LastUpdated_is_Sample_Moment_AddHours_7()
    {
        Assert.Equal(Sample.Moment.AddHours(7), RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15T19:30:00+00:00" })!.LastUpdated);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15T19_30_00_5Z_LastUpdated_is_Sample_Moment_AddHours_7_AddMilliseconds_500()
    {
        Assert.Equal(Sample.Moment.AddHours(7).AddMilliseconds(500), RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15T19:30:00.5Z" })!.LastUpdated);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15T19_30_00_5_00_00_LastUpdated_is_Sample_Moment_AddHours_7_AddMilliseconds_500()
    {
        Assert.Equal(Sample.Moment.AddHours(7).AddMilliseconds(500), RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15T19:30:00.5+00:00" })!.LastUpdated);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15T19_30_00_1234567Z_LastUpdated_is_Sample_Moment_AddHours_7_AddTicks_1234567()
    {
        Assert.Equal(Sample.Moment.AddHours(7).AddTicks(1234567), RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15T19:30:00.1234567Z" })!.LastUpdated);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15T19_30_00_1234567_00_00_LastUpdated_is_Sample_Moment_AddHours_7_AddTicks_1234567()
    {
        Assert.Equal(Sample.Moment.AddHours(7).AddTicks(1234567), RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15T19:30:00.1234567+00:00" })!.LastUpdated);
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15T19_30_00_12345678Z_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15T19:30:00.12345678Z" }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15T19_30_00_12345678_00_00_is_null()
    {
        Assert.Null(RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15T19:30:00.12345678+00:00" }));
    }

    [Fact]
    public void RecordRules_ToItem_Sample_Valid_7_with_LastUpdated_2026_10_15T12_30_00Z_LastUpdated_Equals_new_DateTimeOffset_2026_10_15_12_30_0_TimeSpan_Zero()
    {
        Assert.True(RecordRules.ToItem(Sample.Valid(7) with { LastUpdated = "2026-10-15T12:30:00Z" })!.LastUpdated.Equals(new DateTimeOffset(2026, 10, 15, 12, 30, 0, TimeSpan.Zero)));
    }
}
