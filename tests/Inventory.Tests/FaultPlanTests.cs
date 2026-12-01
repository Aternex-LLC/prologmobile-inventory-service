using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Linq;
using Inventory.Mock;
using Microsoft.Extensions.Options;

namespace Inventory.Tests;

public sealed class FaultPlanTests
{
    [Fact]
    public void Null_fault_plan_pages_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => FaultPlan.ParsePages(null!));
    }

    [Fact]
    public void A_configured_once_page_fails_then_succeeds()
    {
        var plan = new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions { FailOncePages = "4" }));
        Assert.True(plan.ShouldFail(4));
        Assert.False(plan.ShouldFail(4));
    }

    [Fact]
    public void A_page_listed_to_fail_once_fails_only_the_first_time()
    {
        var plan = new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions { FailOncePages = "1, 3" }));
        Assert.True(plan.ShouldFail(3));
        Assert.False(plan.ShouldFail(3));
        Assert.False(plan.ShouldFail(2));
    }

    [Fact]
    public void A_page_listed_to_fail_always_and_once_fails_every_time()
    {
        var plan = new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions { FailPages = "2", FailOncePages = "2" }));
        Assert.True(plan.ShouldFail(2));
        Assert.True(plan.ShouldFail(2));
        Assert.False(plan.ShouldFail(1));
    }

    [Fact]
    public void Fault_page_boundaries_work_in_both_lists()
    {
        var always = new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions { FailPages = "0,-1,2147483647" }));
        var once = new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions { FailOncePages = "0,-1,2147483647" }));
        Assert.True(always.ShouldFail(0));
        Assert.True(always.ShouldFail(0));
        Assert.True(always.ShouldFail(-1));
        Assert.True(always.ShouldFail(-1));
        Assert.True(always.ShouldFail(int.MaxValue));
        Assert.True(always.ShouldFail(int.MaxValue));
        Assert.False(always.ShouldFail(1));
        Assert.True(once.ShouldFail(0));
        Assert.False(once.ShouldFail(0));
        Assert.True(once.ShouldFail(-1));
        Assert.False(once.ShouldFail(-1));
        Assert.True(once.ShouldFail(int.MaxValue));
        Assert.False(once.ShouldFail(int.MaxValue));
        Assert.False(once.ShouldFail(1));
    }

    [Fact]
    public void Blank_fault_page_lists_do_not_fail_any_page()
    {
        var plan = new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions { FailPages = " , ", FailOncePages = " , " }));
        Assert.False(plan.ShouldFail(0));
        Assert.False(plan.ShouldFail(-1));
        Assert.False(plan.ShouldFail(1));
        Assert.False(plan.ShouldFail(int.MaxValue));
    }

    [Fact]
    public async Task Concurrent_first_calls_fail_once_per_pageAsync()
    {
        var plan = new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions { FailOncePages = string.Join(",", Enumerable.Range(1, 200)) }));
        using var barrier = new System.Threading.Barrier(8);
        var workers = Enumerable.Range(0, 8).Select(_ => Task.Factory.StartNew(() => Enumerable.Range(1, 200).Select(page => (Ready: barrier.SignalAndWait(TimeSpan.FromSeconds(10)), Failed: plan.ShouldFail(page), Finished: barrier.SignalAndWait(TimeSpan.FromSeconds(10)))).ToArray(), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();
        var results = await Task.WhenAll(workers).WaitAsync(TimeSpan.FromSeconds(30));
        Assert.True(results.All(worker => worker.All(result => result.Ready && result.Finished)));
        Assert.True(Enumerable.Range(1, 200).All(page => results.Count(worker => worker[page - 1].Failed) == 1));
        Assert.False(plan.ShouldFail(1));
    }

    [Fact]
    public void Each_page_listed_to_fail_once_fails_independently()
    {
        var plan = new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions { FailOncePages = "1, 3" }));
        Assert.True(plan.ShouldFail(3));
        Assert.True(plan.ShouldFail(1));
        Assert.False(plan.ShouldFail(3));
        Assert.False(plan.ShouldFail(1));
    }

    [Fact]
    public void A_page_listed_to_fail_always_fails_every_time()
    {
        var plan = new FaultPlan(Microsoft.Extensions.Options.Options.Create(new MockOptions { FailPages = "2" }));
        Assert.True(plan.ShouldFail(2));
        Assert.True(plan.ShouldFail(2));
        Assert.True(plan.ShouldFail(2));
        Assert.False(plan.ShouldFail(1));
    }

    [Fact]
    public void FaultPlan_ParsePages_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => FaultPlan.ParsePages(null!));
    }

    [Fact]
    public void FaultPlan_ParsePages_1_3_SetEquals_new_1_3_is_true()
    {
        Assert.True(FaultPlan.ParsePages("1, 3").SetEquals(new[] { 1, 3 }));
    }

    [Fact]
    public void Empty_and_whitespace_page_lists_parse_to_empty_sets()
    {
        Assert.Empty(FaultPlan.ParsePages(""));
        Assert.Empty(FaultPlan.ParsePages("  \t"));
    }

    [Fact]
    public void Parsed_fault_pages_are_immutable()
    {
        var pages = FaultPlan.ParsePages("1, 3");
        var set = (ISet<int>)pages;
        Assert.Throws<NotSupportedException>(() => set.Add(2));
        Assert.Throws<NotSupportedException>(() => set.Remove(1));
        Assert.True(pages.SetEquals(new[] { 1, 3 }));
    }

    [Fact]
    public void Parsed_membership_case_1()
    {
        Assert.DoesNotContain(1, (IReadOnlySet<int>)FaultPlan.ParsePages(""));
    }

    [Fact]
    public void Parsed_membership_case_2()
    {
        Assert.Contains(5, (IReadOnlySet<int>)FaultPlan.ParsePages("4,5"));
    }

    [Fact]
    public void Parsed_membership_case_3()
    {
        Assert.Contains(1, (IReadOnlySet<int>)FaultPlan.ParsePages("01"));
    }

    [Fact]
    public void Parsed_membership_case_4()
    {
        Assert.Contains(1, (IReadOnlySet<int>)FaultPlan.ParsePages("+1,-2"));
    }

    [Fact]
    public void Parsed_membership_case_5()
    {
        Assert.Contains(-2, (IReadOnlySet<int>)FaultPlan.ParsePages("+1,-2"));
    }

    [Fact]
    public void Parsed_membership_case_6()
    {
        Assert.Contains(int.MaxValue, (IReadOnlySet<int>)FaultPlan.ParsePages("2147483647,-2147483648"));
    }

    [Fact]
    public void Parsed_membership_case_7()
    {
        Assert.Contains(int.MinValue, (IReadOnlySet<int>)FaultPlan.ParsePages("2147483647,-2147483648"));
    }

    [Fact]
    public void FaultPlan_ParsePages_1_invalid_Contains_1_throws_FormatException()
    {
        Assert.Throws<FormatException>(() => FaultPlan.ParsePages("1,invalid").Contains(1));
    }

    [Fact]
    public void FaultPlan_ParsePages_2147483648_Contains_1_throws_OverflowException()
    {
        Assert.Throws<OverflowException>(() => FaultPlan.ParsePages("2147483648").Contains(1));
    }

    [Fact]
    public void FaultPlan_ParsePages_minus_2147483649_Contains_1_throws_OverflowException()
    {
        Assert.Throws<OverflowException>(() => FaultPlan.ParsePages("-2147483649").Contains(1));
    }

    [Fact]
    public void Parsed_membership_case_8()
    {
        Assert.DoesNotContain(1, (IReadOnlySet<int>)FaultPlan.ParsePages("12"));
    }

    [Fact]
    public void Parsed_membership_case_9()
    {
        Assert.DoesNotContain(1, (IReadOnlySet<int>)FaultPlan.ParsePages("21"));
    }

    [Fact]
    public void Parsed_membership_case_10()
    {
        Assert.Contains(1, (IReadOnlySet<int>)FaultPlan.ParsePages("12, 1, 21"));
    }

    [Fact]
    public void New_FaultPlan_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new FaultPlan(null!));
    }

    [Fact]
    public void FaultPlan_ParsePages_null_Contains_1_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => FaultPlan.ParsePages(null!).Contains(1));
    }
}
