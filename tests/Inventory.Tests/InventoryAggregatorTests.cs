using Inventory.Api;
using Inventory.Api.Common;

namespace Inventory.Tests;

public sealed class InventoryAggregatorTests
{
    [Fact]
    public void Zero_amounts_have_the_zero_reason()
    {
        Assert.Equal("Price is zero", InventoryAggregator.ReasonFor(Sample.Item(1, "TOOLS", 0m, 1)));
        Assert.Equal("Quantity is zero", InventoryAggregator.ReasonFor(Sample.Item(2, "TOOLS", 1m, 0)));
    }

    [Fact]
    public void A_null_list_element_is_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => new InventoryAggregator().Summarize([null!]));
    }

    [Fact]
    public void A_non_null_list_element_is_summarized()
    {
        var item = Sample.Item(1, "TOOLS", 2m, 1);
        Assert.Equal(item, new InventoryAggregator().Summarize([item]).Categories.Single().Items.Single());
    }

    [Fact]
    public void Money_places_cover_all_source_records_and_are_bounded()
    {
        var aggregator = new InventoryAggregator();
        Assert.Equal(2, aggregator.Summarize([]).MoneyPlaces);
        Assert.Equal(3, aggregator.Summarize([Sample.Item(1, "TOOLS", 1.234m, 1)]).MoneyPlaces);
        Assert.Equal(6, aggregator.Summarize([Sample.Item(1, "TOOLS", 1m, 1), Sample.Item(2, "DISCONTINUED", 0.123456m, 1)]).MoneyPlaces);
        Assert.Equal(6, aggregator.Summarize([Sample.Item(1, "TOOLS", 0.1234567m, 1)]).MoneyPlaces);
    }

    [Fact]
    public void Money_places_cover_included_and_excluded_source_prices()
    {
        var items = new[] { Sample.Item(1, "TOOLS", 1.2m, 1), Sample.Item(2, "DISCONTINUED", 0.1234567m, 1) };
        Assert.Equal(6, new InventoryAggregator().Summarize(items).MoneyPlaces);
    }

    [Fact]
    public void Money_places_of_exactly_six_are_kept()
    {
        Assert.Equal(6, new InventoryAggregator().Summarize([Sample.Item(1, "TOOLS", 0.123456m, 1)]).MoneyPlaces);
    }

    [Fact]
    public void Aggregate_collections_cannot_be_mutated()
    {
        var result = new InventoryAggregator().Summarize([Sample.Item(1, "Tools", 1m, 1), Sample.Item(2, "Tools", 1m, 0)]);
        Assert.Throws<NotSupportedException>(() => ((IList<CategorySummary>)result.Categories).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<ExcludedItem>)result.ExcludedItems).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<InventoryItem>)result.Categories.Single().Items).Clear());
        Assert.Equal(1, result.Categories.Single().Items.Single().Id);
        Assert.Equal(2, result.ExcludedItems.Single().Item.Id);
    }

    [Fact]
    public void Smallest_positive_quantity_and_price_are_included()
    {
        var item = Sample.Item(1, "Tools", 0.0000000000000000000000000001m, 1);
        var result = new InventoryAggregator().Summarize([item]);
        Assert.True(result.ExcludedItems.Count is 0);
        Assert.Equal(item, result.Categories.Single().Items.Single());
        Assert.Equal(1, result.Categories.Single().AvailableRecordCount);
        Assert.Equal(0.0000000000000000000000000001m, result.Categories.Single().TotalInventoryValue);
    }

    [Fact]
    public void Zero_quantity_records_are_left_out_of_every_figure()
    {
        var summaries = new InventoryAggregator().Summarize([Sample.Item(1, "Tools", 2.50m, 4), Sample.Item(2, "Tools", 99m, 0)]).Categories;
        Assert.Equal(1, summaries.Single().AvailableRecordCount);
        Assert.Equal(10.00m, summaries.Single().TotalInventoryValue);
        Assert.Equal(new[] { 1 }, summaries.Single().Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public void A_category_whose_records_are_all_zero_quantity_does_not_appear()
    {
        var summaries = new InventoryAggregator().Summarize([Sample.Item(1, "Tools", 2m, 0), Sample.Item(2, "Books", 3m, 1)]).Categories;
        Assert.Equal(new[] { "Books" }, summaries.Select(summary => summary.Category).ToArray());
    }

    [Fact]
    public void Categories_are_ordered_by_name_and_items_by_id()
    {
        var summaries = new InventoryAggregator().Summarize([Sample.Item(5, "Tools", 1m, 1), Sample.Item(3, "Books", 1m, 1), Sample.Item(2, "Tools", 1m, 1)]).Categories;
        Assert.Equal(new[] { "Books", "Tools" }, summaries.Select(summary => summary.Category).ToArray());
        Assert.Equal(new[] { 2, 5 }, summaries[1].Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public void Items_are_ordered_by_id_even_when_names_sort_differently()
    {
        var apple = Sample.Item(1, "Tools", 1m, 1) with { Name = "apple" };
        var banana = Sample.Item(2, "Tools", 1m, 1) with { Name = "Banana" };
        Assert.Equal(new[] { 1, 2 }, new InventoryAggregator().Summarize([banana, apple]).Categories.Single().Items.Select(item => item.Id).ToArray());
        Assert.Equal(new[] { (1, "Banana"), (2, "apple") }, new InventoryAggregator().Summarize([apple with { Id = 2 }, banana with { Id = 1 }]).Categories.Single().Items.Select(item => (item.Id, item.Name)).ToArray());
    }

    [Fact]
    public void Categories_are_ordered_ordinally_not_by_culture()
    {
        var summaries = new InventoryAggregator().Summarize([Sample.Item(1, "apple", 1m, 1), Sample.Item(2, "Banana", 1m, 1)]).Categories;
        Assert.Equal(new[] { "Banana", "apple" }, summaries.Select(summary => summary.Category).ToArray());
    }

    [Fact]
    public void Categories_are_grouped_by_exact_name()
    {
        var summaries = new InventoryAggregator().Summarize([Sample.Item(1, "Tools", 1m, 1), Sample.Item(2, "tools", 1m, 1)]).Categories;
        Assert.Equal(2, summaries.Count);
    }

    [Fact]
    public void The_value_is_the_exact_sum_of_price_times_quantity()
    {
        var summaries = new InventoryAggregator().Summarize([Sample.Item(1, "Tools", 149.99m, 12), Sample.Item(2, "Tools", 0.333m, 3)]).Categories;
        Assert.Equal(1800.879m, summaries.Single().TotalInventoryValue);
    }

    [Fact]
    public void The_most_recent_record_wins_and_ties_keep_the_first_lowest_id()
    {
        var newest = Sample.Item(9, "Tools", 1m, 1) with { LastUpdated = Sample.Moment.AddHours(5) };
        var tied = Sample.Item(4, "Tools", 1m, 1) with { LastUpdated = Sample.Moment.AddHours(5) };
        var summaries = new InventoryAggregator().Summarize([Sample.Item(1, "Tools", 1m, 1), newest, tied]).Categories;
        Assert.Equal(tied, summaries.Single().MostRecentlyUpdated);
    }

    [Fact]
    public void An_older_record_with_a_higher_id_does_not_replace_the_most_recent()
    {
        var newest = Sample.Item(1, "Tools", 1m, 1) with { LastUpdated = Sample.Moment.AddHours(5) };
        var older = Sample.Item(2, "Tools", 1m, 1) with { LastUpdated = Sample.Moment.AddHours(4) };
        Assert.Equal(newest, new InventoryAggregator().Summarize([older, newest]).Categories.Single().MostRecentlyUpdated);
    }

    [Fact]
    public void A_newer_zero_quantity_record_cannot_be_the_most_recent()
    {
        var summaries = new InventoryAggregator().Summarize([Sample.Item(1, "Tools", 1m, 1), Sample.Item(9, "Tools", 1m, 0)]).Categories;
        Assert.Equal(1, summaries.Single().MostRecentlyUpdated.Id);
    }

    [Fact]
    public void A_value_too_large_for_decimal_throws_overflow()
    {
        Assert.Throws<OverflowException>(() => new InventoryAggregator().Summarize([Sample.Item(1, "Tools", decimal.MaxValue, 2)]));
    }

    [Fact]
    public void A_decimal_maximum_value_is_a_valid_category_total()
    {
        Assert.Equal(decimal.MaxValue, new InventoryAggregator().Summarize([Sample.Item(1, "Tools", decimal.MaxValue, 1)]).Categories.Single().TotalInventoryValue);
    }

    [Fact]
    public void Individually_representable_values_whose_sum_equals_decimal_maximum_are_accepted()
    {
        Assert.Equal(decimal.MaxValue, new InventoryAggregator().Summarize([Sample.Item(1, "Tools", decimal.MaxValue - 1m, 1), Sample.Item(2, "Tools", 1m, 1)]).Categories.Single().TotalInventoryValue);
    }

    [Fact]
    public void Individually_representable_values_whose_sum_exceeds_decimal_maximum_throw()
    {
        Assert.Throws<OverflowException>(() => new InventoryAggregator().Summarize([Sample.Item(1, "Tools", decimal.MaxValue, 1), Sample.Item(2, "Tools", 1m, 1)]));
    }

    [Fact]
    public void No_items_give_no_categories()
    {
        Assert.True(new InventoryAggregator().Summarize([]).Categories.Count is 0);
    }

    [Fact]
    public void Excluded_records_are_listed_with_one_reason_each_in_id_order()
    {
        var result = new InventoryAggregator().Summarize([Sample.Item(6, "TOOLS", 2m, 3), Sample.Item(5, "TOOLS", -1m, 2), Sample.Item(4, "TOOLS", 0m, 2), Sample.Item(3, "TOOLS", 2m, -1), Sample.Item(2, "TOOLS", 2m, 0), Sample.Item(1, "DISCONTINUED", 2m, 5)]);
        Assert.Equal(new[] { (1, "Category is discontinued"), (2, "Quantity is zero"), (3, "Quantity is negative"), (4, "Price is zero"), (5, "Price is negative") }, result.ExcludedItems.Select(entry => (entry.Item.Id, entry.Reason)).ToArray());
        Assert.Equal(new[] { 6 }, result.Categories.Single().Items.Select(item => item.Id).ToArray());
        Assert.Equal(6m, result.Categories.Single().TotalInventoryValue);
    }

    [Fact]
    public void A_discontinued_record_with_stock_never_counts()
    {
        var result = new InventoryAggregator().Summarize([Sample.Item(1, "DISCONTINUED", 9m, 4)]);
        Assert.True(result.Categories.Count is 0);
        Assert.Equal("Category is discontinued", result.ExcludedItems.Single().Reason);
    }

    [Fact]
    public void InventoryAggregator_ReasonFor_Sample_Item_1_DISCONTINUED_0m_0_is_Category_is_discontinued()
    {
        Assert.Equal("Category is discontinued", InventoryAggregator.ReasonFor(Sample.Item(1, "DISCONTINUED", 0m, 0)));
    }

    [Fact]
    public void InventoryAggregator_ReasonFor_Sample_Item_1_TOOLS_0m_0_is_Quantity_is_zero()
    {
        Assert.Equal("Quantity is zero", InventoryAggregator.ReasonFor(Sample.Item(1, "TOOLS", 0m, 0)));
    }

    [Fact]
    public void InventoryAggregator_ReasonFor_Sample_Item_1_TOOLS_1m_1_is_null()
    {
        Assert.Null(InventoryAggregator.ReasonFor(Sample.Item(1, "TOOLS", 1m, 1)));
    }

    [Fact]
    public void InventoryAggregator_ReasonFor_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => InventoryAggregator.ReasonFor(null!));
    }

    [Fact]
    public void New_InventoryAggregator_Summarize_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new InventoryAggregator().Summarize(null!));
    }
}
