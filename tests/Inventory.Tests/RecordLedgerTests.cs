using Inventory.Api;

namespace Inventory.Tests;

public sealed class RecordLedgerTests
{
    [Fact]
    public void New_RecordLedger_minus_1_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RecordLedger(-1));
    }

    [Fact]
    public void New_RecordLedger_25001_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RecordLedger(25001));
    }

    [Fact]
    public void Ledger_capacity_boundaries_are_accepted()
    {
        Assert.Empty(((Collected)new RecordLedger(0).Finish(0, 0)).Items);
        Assert.Empty(((Collected)new RecordLedger(25000).Finish(0, 0)).Items);
    }

    [Fact]
    public void New_RecordLedger_Admit_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new RecordLedger().Admit(null!));
    }

    [Fact]
    public void Releasing_raw_records_discards_duplicate_tracking()
    {
        var control = new RecordLedger();
        Assert.Null(control.Admit(Sample.Page(1, 1, 2, 2, Sample.Valid(1))));
        Assert.Equal(new CollectFailed(Problem.ConflictingRecord, 2, 1, 0), control.Admit(Sample.Page(2, 1, 2, 2, Sample.Valid(1) with { Name = "Changed" })));
        var ledger = new RecordLedger();
        Assert.Null(ledger.Admit(Sample.Page(1, 1, 2, 2, Sample.Valid(1))));
        ledger.FinishCrawl(1, 1);
        Assert.Null(ledger.Admit(Sample.Page(2, 1, 2, 2, Sample.Valid(1) with { Name = "Changed" })));
        Assert.Equal(new[] { 1, 1 }, ((Collected)ledger.Finish(2, 2)).Items.Select(item => item.Id).ToArray());
        var identical = new RecordLedger();
        Assert.Null(identical.Admit(Sample.Page(1, 1, 1, 1, Sample.Valid(1))));
        identical.FinishCrawl(1, 1);
        Assert.Null(identical.Admit(Sample.Page(2, 1, 2, 2, Sample.Valid(1))));
        Assert.Equal(new[] { 1, 1 }, ((Collected)identical.Finish(2, 2)).Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public void Checked_admission_accepts_an_empty_catalog_with_zero_pages()
    {
        var ledger = new RecordLedger();
        var page = Sample.Page(1, 2, 0, 0);
        Assert.Null(ledger.Admit(page));
        Assert.Null(ledger.Admit(page));
        Assert.Empty(((Collected)ledger.Finish(0, 0)).Items);
    }

    [Fact]
    public void Checked_admission_rejects_an_excess_count_without_committing()
    {
        var ledger = new RecordLedger();
        Assert.Equal(new CollectFailed(Problem.CountMismatch, 1, 0, 0), ledger.Admit(Sample.Page(1, 2, 1, 1, Sample.Valid(1), Sample.Valid(2))));
        Assert.Empty(((Collected)ledger.Finish(0, 1)).Items);
        Assert.Null(ledger.Admit(Sample.Page(1, 2, 1, 2, Sample.Valid(1) with { Name = "Changed" }, Sample.Valid(2))));
        Assert.Null(ledger.Admit(Sample.Page(1, 2, 1, 2)));
    }

    [Fact]
    public void Checked_admission_rejects_an_unreachable_total_without_committing()
    {
        var ledger = new RecordLedger();
        Assert.Equal(new CollectFailed(Problem.CountMismatch, 1, 0, 0), ledger.Admit(Sample.Page(1, 2, 2, 4, Sample.Valid(1))));
        Assert.Empty(((Collected)ledger.Finish(0, 1)).Items);
        Assert.Null(ledger.Admit(Sample.Page(1, 2, 2, 3, Sample.Valid(1))));
        Assert.Null(ledger.Admit(Sample.Page(1, 2, 2, 3)));
        Assert.Null(ledger.Admit(Sample.Page(1, 2, 2, 2)));
    }

    [Fact]
    public void Count_problem_checks_committed_records_against_both_limits()
    {
        var ledger = new RecordLedger();
        ledger.Admit(Sample.Page(1, 2, 2, 2, Sample.Valid(1), Sample.Valid(2)));
        Assert.Equal(new CollectFailed(Problem.CountMismatch, 1, 0, 0), ledger.Admit(Sample.Page(1, 2, 2, 1)));
        Assert.Null(ledger.Admit(Sample.Page(1, 2, 2, 2)));
        Assert.Equal(new CollectFailed(Problem.CountMismatch, 1, 0, 0), ledger.Admit(Sample.Page(1, 2, 2, 5)));
        Assert.Null(ledger.Admit(Sample.Page(1, 2, 2, 4)));
    }

    [Fact]
    public void A_page_that_repeats_the_last_record_of_the_previous_page_is_accepted()
    {
        var ledger = new RecordLedger();
        Assert.Null(ledger.Admit(Sample.Page(1, 2, 3, 5, Sample.Valid(1), Sample.Valid(2))));
        Assert.Null(ledger.Admit(Sample.Page(2, 2, 3, 5, Sample.Valid(2), Sample.Valid(3), Sample.Valid(4))));
        Assert.Null(ledger.Admit(Sample.Page(3, 2, 3, 5, Sample.Valid(5))));
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, ((Collected)ledger.Finish(5, 3)).Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public void Checked_admission_limits_new_records_without_committing_a_rejected_page()
    {
        var ledger = new RecordLedger();
        Assert.Null(ledger.Admit(Sample.Page(1, 2, 2, 4, Sample.Valid(1), Sample.Valid(2))));
        Assert.Equal(new CollectFailed(Problem.PageMismatch, 2, 0, 0), ledger.Admit(Sample.Page(2, 2, 2, 5, Sample.Valid(2), Sample.Valid(3), Sample.Valid(4), Sample.Valid(5))));
        Assert.Equal(new[] { 1, 2 }, ((Collected)ledger.Finish(2, 2)).Items.Select(item => item.Id).ToArray());
        Assert.Null(ledger.Admit(Sample.Page(2, 2, 2, 4, Sample.Valid(2), Sample.Valid(3) with { Name = "Changed" }, Sample.Valid(4))));
        Assert.Equal(new[] { 1, 2, 3, 4 }, ((Collected)ledger.Finish(4, 2)).Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public void A_page_bringing_more_new_records_than_its_size_is_refused()
    {
        var ledger = new RecordLedger();
        Assert.Equal(new CollectFailed(Problem.PageMismatch, 1, 0, 0), ledger.Admit(Sample.Page(1, 2, 2, 3, Sample.Valid(1), Sample.Valid(2), Sample.Valid(3))));
    }

    [Fact]
    public void A_short_count_is_reported_at_the_last_page()
    {
        var ledger = new RecordLedger();
        ledger.Admit(Sample.Page(1, 2, 2, 4, Sample.Valid(1), Sample.Valid(2)));
        Assert.Equal(new CollectFailed(Problem.CountMismatch, 2, 0, 0), ledger.Finish(4, 2));
    }

    [Fact]
    public void An_excess_count_is_rejected_at_admission()
    {
        var ledger = new RecordLedger();
        Assert.Equal(new CollectFailed(Problem.CountMismatch, 1, 0, 0), ledger.Admit(Sample.Page(1, 2, 1, 1, Sample.Valid(1), Sample.Valid(2))));
        Assert.Equal(new CollectFailed(Problem.CountMismatch, 1, 0, 0), ledger.Finish(1, 1));
    }

    [Fact]
    public void A_record_repeated_within_one_page_counts_once()
    {
        var ledger = new RecordLedger();
        Assert.Null(ledger.Admit(Sample.Page(1, 3, 1, 2, Sample.Valid(1), Sample.Valid(1), Sample.Valid(2))));
        Assert.Equal(new[] { 1, 2 }, ((Collected)ledger.Finish(2, 1)).Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public void A_rejected_page_does_not_change_the_ledger()
    {
        var ledger = new RecordLedger();
        ledger.Admit(Sample.Page(1, 2, 2, 3, Sample.Valid(1)));
        Assert.True(ledger.Admit(Sample.Page(2, 2, 2, 3, Sample.Valid(2), Sample.Valid(3) with { Name = " " })) is not null);
        Assert.Equal(new CollectFailed(Problem.PageMismatch, 2, 0, 0), ledger.Admit(Sample.Page(2, 1, 2, 3, Sample.Valid(2), Sample.Valid(3))));
        Assert.Equal(new[] { 1 }, ((Collected)ledger.Finish(1, 2)).Items.Select(item => item.Id).ToArray());
        Assert.Null(ledger.Admit(Sample.Page(2, 2, 2, 2, Sample.Valid(2) with { Name = "Changed" })));
    }

    [Fact]
    public void Finished_items_are_immutable_and_stable_after_further_admission()
    {
        var ledger = new RecordLedger();
        Assert.Null(ledger.Admit(Sample.Page(1, 2, 2, 2, Sample.Valid(1))));
        var finished = ((Collected)ledger.Finish(1, 1)).Items;
        Assert.Throws<NotSupportedException>(() => ((IList<InventoryItem>)finished).Clear());
        Assert.Null(ledger.Admit(Sample.Page(2, 2, 2, 2, Sample.Valid(2))));
        Assert.Equal(new[] { 1 }, finished.Select(item => item.Id).ToArray());
        Assert.Equal(2, ((Collected)ledger.Finish(2, 2)).Items.Count);
    }

    [Fact]
    public void An_empty_page_does_not_copy_the_accumulated_snapshot()
    {
        var ledger = new RecordLedger();
        for (var page = 0; page < 80; page++)
        {
            Assert.Null(ledger.Admit(Sample.Page(page + 1, 25, 80, 2000, Enumerable.Range(page * 25 + 1, 25).Select(Sample.Valid).ToArray())));
        }

        var empty = Sample.Page(81, 25, 81, 2000);
        Assert.Null(ledger.Admit(empty));
        var before = GC.GetAllocatedBytesForCurrentThread();
        var admission = ledger.Admit(empty);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Null(admission);
        Assert.True(allocated < 16384);
        Assert.Equal(2000, ((Collected)ledger.Finish(2000, 81)).Items.Count);
    }

    [Fact]
    public void An_empty_page_does_not_copy_a_large_accumulated_snapshot()
    {
        var ledger = new RecordLedger();
        for (var page = 0; page < 160; page++)
        {
            Assert.Null(ledger.Admit(Sample.Page(page + 1, 25, 160, 4000, Enumerable.Range(page * 25 + 1, 25).Select(Sample.Valid).ToArray())));
        }

        Assert.Equal(4000, ((Collected)ledger.Finish(4000, 160)).Items.Count);
        var empty = Sample.Page(161, 25, 161, 4000);
        Assert.Null(ledger.Admit(empty));
        var before = GC.GetAllocatedBytesForCurrentThread();
        var admission = ledger.Admit(empty);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Null(admission);
        Assert.True(allocated < 16384);
        Assert.Equal(4000, ((Collected)ledger.Finish(4000, 161)).Items.Count);
    }

    [Fact]
    public void An_empty_page_is_rejected_when_the_reported_count_is_unreachable()
    {
        var ledger = new RecordLedger();
        Assert.Null(ledger.Admit(Sample.Page(1, 2, 1, 2, Sample.Valid(1), Sample.Valid(2))));
        Assert.Equal(new CollectFailed(Problem.CountMismatch, 2, 0, 0), ledger.Admit(Sample.Page(2, 2, 2, 5)));
        Assert.Equal(2, ((Collected)ledger.Finish(2, 2)).Items.Count);
    }

    [Fact]
    public void Capacity_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RecordLedger((25000) + 1));
        Assert.True(Record.Exception(() => new RecordLedger(25000)) is null);
    }
}
