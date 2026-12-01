using Inventory.Api;

namespace Inventory.Tests;

public sealed class PageRulesTests
{
    [Fact]
    public void PageRules_ExpectedPages_1_0_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PageRules.ExpectedPages(1, 0));
    }

    [Fact]
    public void PageRules_ExpectedPages_1_minus_1_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PageRules.ExpectedPages(1, -1));
    }

    [Fact]
    public void PageRules_ExpectedPages_1_1_is_1()
    {
        Assert.Equal(1, PageRules.ExpectedPages(1, 1));
    }

    [Fact]
    public void PageRules_ExpectedPages_0_20_is_0()
    {
        Assert.Equal(0, PageRules.ExpectedPages(0, 20));
    }

    [Fact]
    public void PageRules_ExpectedPages_157_20_is_8()
    {
        Assert.Equal(8, PageRules.ExpectedPages(157, 20));
    }

    [Fact]
    public void PageRules_ExpectedPages_160_20_is_8()
    {
        Assert.Equal(8, PageRules.ExpectedPages(160, 20));
    }

    [Fact]
    public void PageRules_ExpectedPages_161_20_is_9()
    {
        Assert.Equal(9, PageRules.ExpectedPages(161, 20));
    }

    [Fact]
    public void PageRules_ExpectedPages_int_MaxValue_25_is_85899346()
    {
        Assert.Equal(85899346, PageRules.ExpectedPages(int.MaxValue, 25));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_2_3_Sample_Valid_1_Sample_Valid_2_2_is_null()
    {
        Assert.Null(PageRules.FirstPageProblem(Sample.Page(1, 2, 2, 3, Sample.Valid(1), Sample.Valid(2)), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_0_0_2_is_null()
    {
        Assert.Null(PageRules.FirstPageProblem(Sample.Page(1, 2, 0, 0), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_1_1_Sample_Valid_1_2_is_null()
    {
        Assert.Null(PageRules.FirstPageProblem(Sample.Page(1, 2, 1, 1, Sample.Valid(1)), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_2_2_2_3_Sample_Valid_1_Sample_Valid_2_2_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.FirstPageProblem(Sample.Page(2, 2, 2, 3, Sample.Valid(1), Sample.Valid(2)), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_3_1_3_Sample_Valid_1_Sample_Valid_2_Sample_Valid_3_2_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.FirstPageProblem(Sample.Page(1, 3, 1, 3, Sample.Valid(1), Sample.Valid(2), Sample.Valid(3)), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_0_minus_1_2_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.FirstPageProblem(Sample.Page(1, 2, 0, -1), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_1_minus_1_2_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.FirstPageProblem(Sample.Page(1, 2, 1, -1), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_1_3_Sample_Valid_1_Sample_Valid_2_2_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.FirstPageProblem(Sample.Page(1, 2, 1, 3, Sample.Valid(1), Sample.Valid(2)), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_4_3_Sample_Valid_1_Sample_Valid_2_2_is_null()
    {
        Assert.Null(PageRules.FirstPageProblem(Sample.Page(1, 2, 4, 3, Sample.Valid(1), Sample.Valid(2)), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_3_1_Sample_Valid_1_2_is_null()
    {
        Assert.Null(PageRules.FirstPageProblem(Sample.Page(1, 2, 3, 1, Sample.Valid(1)), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_1_0_2_is_null()
    {
        Assert.Null(PageRules.FirstPageProblem(Sample.Page(1, 2, 1, 0), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_2_0_2_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.FirstPageProblem(Sample.Page(1, 2, 2, 0), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_0_0_0_0_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.FirstPageProblem(Sample.Page(1, 0, 0, 0), 0));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_0_0_0_1_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.FirstPageProblem(Sample.Page(1, 0, 0, 0), 1));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_1_1_1_Sample_Valid_1_0_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.FirstPageProblem(Sample.Page(1, 1, 1, 1, Sample.Valid(1)), 0));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_26_1_1_Sample_Valid_1_25_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.FirstPageProblem(Sample.Page(1, 26, 1, 1, Sample.Valid(1)), 25));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_1_1_1_Sample_Valid_1_1_is_null()
    {
        Assert.Null(PageRules.FirstPageProblem(Sample.Page(1, 1, 1, 1, Sample.Valid(1)), 1));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_25_1_1_Sample_Valid_1_25_is_null()
    {
        Assert.Null(PageRules.FirstPageProblem(Sample.Page(1, 25, 1, 1, Sample.Valid(1)), 25));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_26_1_1_Sample_Valid_1_26_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.FirstPageProblem(Sample.Page(1, 26, 1, 1, Sample.Valid(1)), 26));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_minus_1_3_Sample_Valid_1_Sample_Valid_2_2_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.FirstPageProblem(Sample.Page(1, 2, -1, 3, Sample.Valid(1), Sample.Valid(2)), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_2_3_Sample_Valid_1_Sample_Valid_2_Sample_Valid_3_2_is_null()
    {
        Assert.Null(PageRules.FirstPageProblem(Sample.Page(1, 2, 2, 3, Sample.Valid(1), Sample.Valid(2), Sample.Valid(3)), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_Sample_Page_1_2_2_3_Sample_Valid_1_2_is_null()
    {
        Assert.Null(PageRules.FirstPageProblem(Sample.Page(1, 2, 2, 3, Sample.Valid(1)), 2));
    }

    [Fact]
    public void PageRules_NextPageProblem_Sample_Page_2_2_2_3_Sample_Valid_3_Sample_Page_1_2_2_3_2_is_null()
    {
        Assert.Null(PageRules.NextPageProblem(Sample.Page(2, 2, 2, 3, Sample.Valid(3)), Sample.Page(1, 2, 2, 3), 2));
    }

    [Fact]
    public void PageRules_NextPageProblem_Sample_Page_1_2_2_3_Sample_Valid_3_Sample_Page_1_2_2_3_2_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.NextPageProblem(Sample.Page(1, 2, 2, 3, Sample.Valid(3)), Sample.Page(1, 2, 2, 3), 2));
    }

    [Fact]
    public void PageRules_NextPageProblem_Sample_Page_2_3_2_3_Sample_Valid_3_Sample_Page_1_2_2_3_2_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.NextPageProblem(Sample.Page(2, 3, 2, 3, Sample.Valid(3)), Sample.Page(1, 2, 2, 3), 2));
    }

    [Fact]
    public void PageRules_NextPageProblem_Sample_Page_2_2_3_3_Sample_Valid_3_Sample_Page_1_2_2_3_2_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.NextPageProblem(Sample.Page(2, 2, 3, 3, Sample.Valid(3)), Sample.Page(1, 2, 2, 3), 2));
    }

    [Fact]
    public void PageRules_NextPageProblem_Sample_Page_2_2_2_4_Sample_Valid_3_Sample_Page_1_2_2_3_2_is_Problem_PageMismatch()
    {
        Assert.Equal(Problem.PageMismatch, PageRules.NextPageProblem(Sample.Page(2, 2, 2, 4, Sample.Valid(3)), Sample.Page(1, 2, 2, 3), 2));
    }

    [Fact]
    public void PageRules_NextPageProblem_Sample_Page_2_2_2_3_Sample_Valid_2_Sample_Valid_3_Sample_Valid_4_Sample_Page_1_2_2_3_2_is_null()
    {
        Assert.Null(PageRules.NextPageProblem(Sample.Page(2, 2, 2, 3, Sample.Valid(2), Sample.Valid(3), Sample.Valid(4)), Sample.Page(1, 2, 2, 3), 2));
    }

    [Fact]
    public void PageRules_NextPageProblem_Sample_Page_2_2_2_3_Sample_Page_1_2_2_3_2_is_null()
    {
        Assert.Null(PageRules.NextPageProblem(Sample.Page(2, 2, 2, 3), Sample.Page(1, 2, 2, 3), 2));
    }

    [Fact]
    public void PageRules_FirstPageProblem_null_2_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => PageRules.FirstPageProblem(null!, 2));
    }

    [Fact]
    public void PageRules_NextPageProblem_null_Sample_Page_1_2_2_3_2_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => PageRules.NextPageProblem(null!, Sample.Page(1, 2, 2, 3), 2));
    }

    [Fact]
    public void PageRules_NextPageProblem_Sample_Page_1_2_2_3_null_2_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => PageRules.NextPageProblem(Sample.Page(1, 2, 2, 3), null!, 2));
    }

    [Fact]
    public void PageSize_limits_hold_on_both_sides()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PageRules.ExpectedPages(1, 0));
        Assert.True(Record.Exception(() => PageRules.ExpectedPages(1, 1)) is null);
    }
}
