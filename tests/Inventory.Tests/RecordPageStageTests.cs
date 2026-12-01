using Inventory.Api;

namespace Inventory.Tests;

public sealed class RecordPageStageTests
{
    [Fact]
    public void New_RecordPageStage_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new RecordPageStage(null!));
    }

    [Fact]
    public void New_RecordPageStage_new_Dictionary_int_SourceRecord_AdmitAll_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new RecordPageStage(new Dictionary<int, SourceRecord>()).AdmitAll(null!));
    }

    [Fact]
    public void Repeated_raw_categories_share_the_normalized_string()
    {
        var categories = new Dictionary<string, string>(StringComparer.Ordinal);
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord>(), categories);
        Assert.Null(stage.AdmitAll(Sample.Page(1, 2, 1, 2, Sample.Valid(1) with { Category = " tools " }, Sample.Valid(2) with { Category = " tools " })));
        Assert.Equal(2, stage.Items.Count);
        Assert.Equal("TOOLS", stage.Items[0].Category);
        Assert.Equal("TOOLS", stage.Items[1].Category);
        Assert.True(ReferenceEquals(stage.Items[0].Category, stage.Items[1].Category));
        Assert.Equal(new CollectFailed(Problem.InvalidRecord, 2, 3, 0), stage.AdmitAll(Sample.Page(2, 1, 2, 1, Sample.Valid(3) with { Category = null })));
        Assert.Equal(new CollectFailed(Problem.InvalidRecord, 3, 0, 0), stage.AdmitAll(Sample.Page(3, 1, 3, 1, Sample.Valid(3) with { Id = 0 })));
        Assert.True(ReferenceEquals(categories[" tools "], stage.Items[0].Category));
    }

    [Fact]
    public void Empty_existing_dictionary_accepts_an_empty_page()
    {
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord>());
        Assert.Null(stage.AdmitAll(Sample.Page(1, 1, 0, 0)));
        Assert.Empty(stage.Items);
    }

    [Fact]
    public void Staged_views_are_cached()
    {
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord>());
        Assert.True(ReferenceEquals(stage.Items, stage.Items));
        Assert.True(ReferenceEquals(stage.Seen, stage.Seen));
    }

    [Fact]
    public void Staged_items_cannot_be_mutated_through_the_view()
    {
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord>());
        Assert.Null(stage.AdmitAll(Sample.Page(1, 1, 1, 1, Sample.Valid(1))));
        Assert.Throws<NotSupportedException>(() => ((IList<InventoryItem>)stage.Items).Clear());
        Assert.Equal(1, stage.Items.Single().Id);
    }

    [Fact]
    public void Staged_records_cannot_be_mutated_through_the_view()
    {
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord>());
        Assert.Null(stage.AdmitAll(Sample.Page(1, 1, 1, 1, Sample.Valid(1))));
        Assert.Throws<NotSupportedException>(() => ((IDictionary<int, SourceRecord>)stage.Seen).Clear());
        Assert.True(stage.Seen.ContainsKey(1));
    }

    [Fact]
    public void Exact_repeats_in_existing_and_staged_records_are_ignored()
    {
        var existing = Sample.Valid(1);
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord> { [1] = existing });
        var added = Sample.Valid(2);
        Assert.Null(stage.AdmitAll(Sample.Page(3, 3, 3, 2, existing with { }, added, added with { })));
        Assert.Equal(new[] { 2 }, stage.Items.Select(item => item.Id).ToArray());
        Assert.Equal(new[] { 2 }, stage.Seen.Keys.ToArray());
        Assert.Equal(added, stage.Seen[2]);
    }

    [Fact]
    public void A_conflicting_existing_copy_stops_admission_and_retains_prior_stage_state()
    {
        var existing = Sample.Valid(1);
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord> { [1] = existing });
        var added = Sample.Valid(2);
        Assert.Equal(new CollectFailed(Problem.ConflictingRecord, 4, 1, 0), stage.AdmitAll(Sample.Page(4, 3, 4, 3, added, existing with { Name = "Changed" }, Sample.Valid(3))));
        Assert.Equal(new[] { 2 }, stage.Items.Select(item => item.Id).ToArray());
        Assert.Equal(new[] { 2 }, stage.Seen.Keys.ToArray());
        Assert.Equal(added, stage.Seen[2]);
    }

    [Fact]
    public void A_scale_conflict_with_an_existing_copy_is_refused()
    {
        var existing = Sample.Valid(2) with { Price = 123.0m };
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord> { [2] = existing });
        Assert.Equal(new CollectFailed(Problem.ConflictingRecord, 5, 2, 0), stage.AdmitAll(Sample.Page(5, 2, 5, 1, existing with { Price = 123.00m })));
        Assert.Empty(stage.Items);
    }

    [Fact]
    public void A_conflicting_staged_copy_is_refused()
    {
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord>());
        var added = Sample.Valid(2) with { Price = 1.0m };
        Assert.Equal(new CollectFailed(Problem.ConflictingRecord, 5, 2, 0), stage.AdmitAll(Sample.Page(5, 2, 5, 1, added, added with { Price = 1.00m })));
        Assert.Equal(new[] { 2 }, stage.Items.Select(item => item.Id).ToArray());
        Assert.Equal(new[] { 2 }, stage.Seen.Keys.ToArray());
        Assert.Equal(added, stage.Seen[2]);
    }

    [Fact]
    public void An_invalid_record_stops_admission_and_retains_prior_stage_state()
    {
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord>());
        var added = Sample.Valid(2);
        Assert.Equal(new CollectFailed(Problem.InvalidRecord, 6, 3, 0), stage.AdmitAll(Sample.Page(6, 3, 6, 3, added, Sample.Valid(3) with { Name = " " }, Sample.Valid(4))));
        Assert.Equal(new[] { 2 }, stage.Items.Select(item => item.Id).ToArray());
        Assert.Equal(new[] { 2 }, stage.Seen.Keys.ToArray());
        Assert.Equal(added, stage.Seen[2]);
    }

    [Fact]
    public void A_record_with_a_missing_id_is_invalid()
    {
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord>());
        Assert.Equal(new CollectFailed(Problem.InvalidRecord, 7, 0, 0), stage.AdmitAll(Sample.Page(7, 1, 7, 1, Sample.Valid(1) with { Id = null })));
    }

    [Fact]
    public void A_copy_that_differs_only_in_spacing_is_a_conflict()
    {
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord>());
        stage.AdmitAll(Sample.Page(1, 2, 2, 3, Sample.Valid(1), Sample.Valid(2)));
        Assert.Equal(new CollectFailed(Problem.ConflictingRecord, 2, 2, 0), stage.AdmitAll(Sample.Page(2, 2, 2, 3, Sample.Valid(2) with { Name = " Item 2" }, Sample.Valid(3))));
    }

    [Fact]
    public void A_copy_whose_price_has_a_different_scale_is_a_conflict()
    {
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord>());
        stage.AdmitAll(Sample.Page(1, 2, 2, 3, Sample.Valid(1), Sample.Valid(2) with { Price = 1.0m }));
        Assert.Equal(new CollectFailed(Problem.ConflictingRecord, 2, 2, 0), stage.AdmitAll(Sample.Page(2, 2, 2, 3, Sample.Valid(2) with { Price = 1.00m }, Sample.Valid(3))));
    }

    [Fact]
    public void A_copy_with_the_same_instant_written_differently_is_a_conflict()
    {
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord>());
        stage.AdmitAll(Sample.Page(1, 2, 2, 3, Sample.Valid(1), Sample.Valid(2)));
        Assert.Equal(new CollectFailed(Problem.ConflictingRecord, 2, 2, 0), stage.AdmitAll(Sample.Page(2, 2, 2, 3, Sample.Valid(2) with { LastUpdated = "2026-10-15T14:30:00+00:00" }, Sample.Valid(3))));
    }

    [Fact]
    public void A_bad_record_is_refused_as_soon_as_its_page_arrives()
    {
        var stage = new RecordPageStage(new Dictionary<int, SourceRecord>());
        Assert.Equal(new CollectFailed(Problem.InvalidRecord, 1, 2, 0), stage.AdmitAll(Sample.Page(1, 2, 2, 3, Sample.Valid(1), Sample.Valid(2) with { Name = " " })));
    }
}
