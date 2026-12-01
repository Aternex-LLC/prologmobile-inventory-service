using System.Collections.Immutable;
using Inventory.Api;
using Inventory.Api.Common;

namespace Inventory.Tests;

public sealed class ResponseMapperTests
{
    [Fact]
    public void Non_null_formatter_and_result_map_successfully()
    {
        var mapper = new ResponseMapper(new UsdFormatter());
        var item = Sample.Item(1);
        var result = new AggregateResult([new CategorySummary("TOOLS", 10m, 1, item, [item])], [], 2);
        var response = mapper.Map(result);
        Assert.Equal("TOOLS", response.Categories.Single().Category);
    }

    [Fact]
    public void Aggregated_precision_reaches_every_mapped_money_field()
    {
        var aggregate = new InventoryAggregator().Summarize([Sample.Item(1, "TOOLS", 2.5m, 1), Sample.Item(2, "DISCONTINUED", 0.1234m, 1)]);
        var response = Endpoints.Mapper().Map(aggregate);
        Assert.Equal("$2.5000", response.Categories.Single().TotalInventoryValueDisplay);
        Assert.Equal("$2.5000", response.Categories.Single().Items.Single().PriceDisplay);
        Assert.Equal("$0.1234", response.ExcludedItems.Single().PriceDisplay);
    }

    [Fact]
    public void Mapped_collections_reject_mutation()
    {
        var item = Sample.Item(1);
        var excluded = Sample.Item(2);
        var response = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("TOOLS", 10m, 1, item, [item])], [new ExcludedItem(excluded, "Quantity is zero")], 2));
        Assert.True(response.Categories is ImmutableList<CategoryResponse>);
        Assert.True(response.Categories is not List<CategoryResponse>);
        Assert.True(response.ExcludedItems is ImmutableList<ExcludedItemResponse>);
        Assert.True(response.ExcludedItems is not List<ExcludedItemResponse>);
        Assert.True(response.Categories.Single().Items is ImmutableList<ItemResponse>);
        Assert.True(response.Categories.Single().Items is not List<ItemResponse>);
        Assert.Throws<NotSupportedException>(() => ((IList<CategoryResponse>)response.Categories).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<ExcludedItemResponse>)response.ExcludedItems).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<ItemResponse>)response.Categories.Single().Items).Clear());
        Assert.Equal("TOOLS", Assert.Single(response.Categories).Category);
        Assert.Equal(2, Assert.Single(response.ExcludedItems).Id);
        Assert.Equal(1, Assert.Single(response.Categories.Single().Items).Id);
    }

    [Fact]
    public void A_category_carries_its_figures_money_and_items()
    {
        var response = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("Tools", 1800m, 2, Sample.Item(2), [Sample.Item(1), Sample.Item(2)])], [], 2)).Categories.Single();
        Assert.Equal("Tools", response.Category);
        Assert.Equal(1800m, response.TotalInventoryValue);
        Assert.Equal("$1,800.00", response.TotalInventoryValueDisplay);
        Assert.Equal(2, response.AvailableRecordCount);
        Assert.Equal(new RecordReference(2, "ITEM 2", Sample.Moment.AddHours(2).UtcDateTime), response.MostRecentlyUpdated);
        Assert.Equal(new[] { 1, 2 }, response.Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public void The_most_recent_reference_has_utc_kind()
    {
        var item = Sample.Item(2);
        var response = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("Tools", 10m, 1, item, [item])], [], 2)).Categories.Single();
        Assert.Equal(DateTimeKind.Utc, response.MostRecentlyUpdated.LastUpdated.Kind);
    }

    [Fact]
    public void An_item_carries_its_price_as_cents_and_as_a_display_string()
    {
        var item = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("Tools", 10m, 1, Sample.Item(3), [Sample.Item(3)])], [], 2)).Categories.Single().Items.Single();
        Assert.Equal(new ItemResponse(3, "ITEM 3", 2.50m, "$2.50", 4, Sample.Moment.AddHours(3).UtcDateTime), item);
        Assert.Equal(DateTimeKind.Utc, item.LastUpdated.Kind);
    }

    [Fact]
    public void A_single_one_decimal_source_price_uses_two_places()
    {
        var item = Sample.Item(1, "TOOLS", 2.5m, 2);
        var response = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("TOOLS", 5.0m, 1, item, [item])], [], 2)).Categories.Single();
        Assert.Equal("$5.00", response.TotalInventoryValueDisplay);
        Assert.Equal("$2.50", response.Items.Single().PriceDisplay);
        Assert.Equal(2, decimal.GetBits(response.TotalInventoryValue)[3] >> 16);
        Assert.Equal(2, decimal.GetBits(response.Items.Single().Price)[3] >> 16);
    }

    [Fact]
    public void Whole_number_source_prices_use_two_places_for_all_money_fields()
    {
        var item = Sample.Item(1, "TOOLS", 10m, 2);
        var excluded = Sample.Item(2, "DISCONTINUED", 3m, 1);
        var response = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("TOOLS", 20m, 1, item, [item])], [new ExcludedItem(excluded, "Category is discontinued")], 2));
        Assert.Equal("$20.00", response.Categories.Single().TotalInventoryValueDisplay);
        Assert.Equal("$10.00", response.Categories.Single().Items.Single().PriceDisplay);
        Assert.Equal("$3.00", response.ExcludedItems.Single().PriceDisplay);
        Assert.Equal(2, decimal.GetBits(response.Categories.Single().TotalInventoryValue)[3] >> 16);
        Assert.Equal(2, decimal.GetBits(response.Categories.Single().Items.Single().Price)[3] >> 16);
        Assert.Equal(2, decimal.GetBits(response.ExcludedItems.Single().Price)[3] >> 16);
    }

    [Fact]
    public void A_three_decimal_source_price_keeps_three_places_everywhere()
    {
        var item = Sample.Item(3, "Tools", 0.333m, 3);
        var response = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("Tools", 0.999m, 1, item, [item])], [], 3)).Categories.Single();
        Assert.Equal((0.999m, "$0.999"), (response.TotalInventoryValue, response.TotalInventoryValueDisplay));
        Assert.Equal((0.333m, "$0.333"), (response.Items.Single().Price, response.Items.Single().PriceDisplay));
    }

    [Fact]
    public void An_excluded_six_decimal_price_sets_places_for_every_mapped_money_field()
    {
        var first = Sample.Item(1, "TOOLS", 2.5m, 1);
        var second = Sample.Item(2, "BOOKS", 3.25m, 1);
        var excluded = Sample.Item(3, "DISCONTINUED", 0.123456m, 1);
        var response = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("TOOLS", 2.5m, 1, first, [first]), new CategorySummary("BOOKS", 3.25m, 1, second, [second])], [new ExcludedItem(excluded, "Category is discontinued")], 6));
        Assert.Equal(new[] { "$2.500000", "$3.250000" }, response.Categories.Select(category => category.TotalInventoryValueDisplay).ToArray());
        Assert.Equal(new[] { "$2.500000", "$3.250000" }, response.Categories.Select(category => category.Items.Single().PriceDisplay).ToArray());
        Assert.Equal("$0.123456", response.ExcludedItems.Single().PriceDisplay);
        Assert.True(response.Categories.All(category => decimal.GetBits(category.TotalInventoryValue)[3] >> 16 == 6 && decimal.GetBits(category.Items.Single().Price)[3] >> 16 == 6));
        Assert.Equal(6, decimal.GetBits(response.ExcludedItems.Single().Price)[3] >> 16);
    }

    [Fact]
    public void A_seven_decimal_price_in_another_category_clamps_every_mapped_money_field_to_six()
    {
        var first = Sample.Item(1, "TOOLS", 2.5m, 1);
        var second = Sample.Item(2, "BOOKS", 0.1234567m, 1);
        var excluded = Sample.Item(3, "DISCONTINUED", 3.25m, 1);
        var response = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("TOOLS", 2.5m, 1, first, [first]), new CategorySummary("BOOKS", 0.1234567m, 1, second, [second])], [new ExcludedItem(excluded, "Category is discontinued")], 6));
        Assert.Equal(new[] { "$2.500000", "$0.123457" }, response.Categories.Select(category => category.TotalInventoryValueDisplay).ToArray());
        Assert.Equal(new[] { "$2.500000", "$0.123457" }, response.Categories.Select(category => category.Items.Single().PriceDisplay).ToArray());
        Assert.Equal("$3.250000", response.ExcludedItems.Single().PriceDisplay);
        Assert.True(response.Categories.All(category => decimal.GetBits(category.TotalInventoryValue)[3] >> 16 == 6 && decimal.GetBits(category.Items.Single().Price)[3] >> 16 == 6));
        Assert.Equal(6, decimal.GetBits(response.ExcludedItems.Single().Price)[3] >> 16);
    }

    [Fact]
    public void Two_decimal_source_prices_round_once_to_cents()
    {
        var item = Sample.Item(3, "Tools", 2.25m, 3);
        var response = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("Tools", 6.755m, 1, item, [item])], [], 2)).Categories.Single();
        Assert.Equal((6.76m, "$6.76"), (response.TotalInventoryValue, response.TotalInventoryValueDisplay));
        Assert.Equal((2.25m, "$2.25"), (response.Items.Single().Price, response.Items.Single().PriceDisplay));
    }

    [Fact]
    public void A_value_below_the_cent_midpoint_rounds_down()
    {
        var item = Sample.Item(3, "Tools", 2.25m, 3);
        var response = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("Tools", 6.744m, 1, item, [item])], [], 2)).Categories.Single();
        Assert.Equal((6.74m, "$6.74"), (response.TotalInventoryValue, response.TotalInventoryValueDisplay));
    }

    [Fact]
    public void A_midpoint_with_an_even_cent_rounds_away_from_zero()
    {
        var item = Sample.Item(3, "Tools", 2.25m, 3);
        var response = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("Tools", 6.745m, 1, item, [item])], [], 2)).Categories.Single();
        Assert.Equal((6.75m, "$6.75"), (response.TotalInventoryValue, response.TotalInventoryValueDisplay));
    }

    [Fact]
    public void A_negative_midpoint_with_an_even_cent_rounds_away_from_zero()
    {
        var item = Sample.Item(3, "Tools", 2.25m, 3);
        var response = Endpoints.Mapper().Map(new AggregateResult([new CategorySummary("Tools", -6.745m, 1, item, [item])], [], 2)).Categories.Single();
        Assert.Equal((-6.75m, "-$6.75"), (response.TotalInventoryValue, response.TotalInventoryValueDisplay));
    }

    [Fact]
    public void An_excluded_record_carries_its_reason_and_money_fields()
    {
        var response = Endpoints.Mapper().Map(new AggregateResult([], [new ExcludedItem(Sample.Item(3, "DISCONTINUED", 2.5m, 4), "Category is discontinued")], 2));
        Assert.Equal(new ExcludedItemResponse(3, "ITEM 3", "DISCONTINUED", 2.50m, "$2.50", 4, Sample.Moment.AddHours(3).UtcDateTime, "Category is discontinued"), response.ExcludedItems.Single());
    }

    [Fact]
    public void An_excluded_record_has_utc_kind()
    {
        var response = Endpoints.Mapper().Map(new AggregateResult([], [new ExcludedItem(Sample.Item(3, "DISCONTINUED", 2.5m, 4), "Category is discontinued")], 2));
        Assert.Equal(DateTimeKind.Utc, response.ExcludedItems.Single().LastUpdated.Kind);
    }

    [Fact]
    public void A_negative_excluded_price_keeps_its_sign_and_is_rounded_once()
    {
        var response = Endpoints.Mapper().Map(new AggregateResult([], [new ExcludedItem(Sample.Item(4, "TOOLS", -1.005m, 2), "Price is negative")], 3));
        Assert.Equal((-1.005m, "-$1.005"), (response.ExcludedItems.Single().Price, response.ExcludedItems.Single().PriceDisplay));
    }

    [Fact]
    public void A_negative_excluded_price_midpoint_rounds_away_from_zero_at_six_places()
    {
        var response = Endpoints.Mapper().Map(new AggregateResult([], [new ExcludedItem(Sample.Item(4, "TOOLS", -1.0000005m, 2), "Price is negative")], 6));
        Assert.Equal((-1.000001m, "-$1.000001"), (response.ExcludedItems.Single().Price, response.ExcludedItems.Single().PriceDisplay));
    }

    [Fact]
    public void No_summaries_map_to_no_categories()
    {
        Assert.True(Endpoints.Mapper().Map(new AggregateResult([], [], 2)).Categories.Count is 0);
    }

    [Fact]
    public void A_valid_formatter_and_result_pass_the_null_guards()
    {
        var mapper = new ResponseMapper(new UsdFormatter());
        Assert.True(mapper.Map(new AggregateResult([], [], 2)).Categories.Count is 0);
    }

    [Fact]
    public void New_ResponseMapper_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ResponseMapper(null!));
    }

    [Fact]
    public void Endpoints_Mapper_Map_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Endpoints.Mapper().Map(null!));
    }
}
