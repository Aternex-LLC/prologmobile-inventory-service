using System.ComponentModel.DataAnnotations;
using Inventory.Mock;

namespace Inventory.Tests;

public sealed class MockOptionsTests
{
    [Fact]
    public void MockOptions_ValidFaultPages_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => MockOptions.ValidFaultPages(null!));
    }

    [Fact]
    public void MockOptions_ValidFaultPage_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => MockOptions.ValidFaultPage(null!));
    }

    [Fact]
    public void Null_fault_page_part_is_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => MockOptions.ValidFaultPage(null!));
    }

    [Fact]
    public void MockOptions_SplitFaultPages_null_StringSplitOptions_None_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => MockOptions.SplitFaultPages(null!, StringSplitOptions.None));
    }

    [Fact]
    public void Empty_input_passes_the_fault_page_helper_null_guards()
    {
        Assert.True(MockOptions.ValidFaultPages(""));
        Assert.False(MockOptions.ValidFaultPage(""));
        Assert.Equal(new[] { "" }, MockOptions.SplitFaultPages("", StringSplitOptions.None));
    }

    [Fact]
    public void Split_fault_pages_returns_a_read_only_sequence()
    {
        var pages = MockOptions.SplitFaultPages("", StringSplitOptions.None);
        Assert.Equal(new[] { "" }, pages);
        Assert.Throws<NotSupportedException>(() => ((IList<string>)pages).Add("1"));
    }

    [Fact]
    public void Fault_page_lists_allow_blank_or_canonical_entries_but_reject_empty_entries()
    {
        Assert.True(MockOptions.ValidFaultPages(""));
        Assert.True(MockOptions.ValidFaultPages("  \t"));
        Assert.True(MockOptions.ValidFaultPages("1"));
        Assert.True(MockOptions.ValidFaultPages("1, 2"));
        Assert.False(MockOptions.ValidFaultPages("1,"));
        Assert.False(MockOptions.ValidFaultPages("1,,2"));
        Assert.False(MockOptions.ValidFaultPages(",1"));
    }

    [Fact]
    public void Fault_page_entries_accept_only_canonical_positive_int_values()
    {
        Assert.True(MockOptions.ValidFaultPage("1"));
        Assert.True(MockOptions.ValidFaultPage("2147483647"));
        Assert.False(MockOptions.ValidFaultPage("0"));
        Assert.False(MockOptions.ValidFaultPage("2147483648"));
        Assert.False(MockOptions.ValidFaultPage("+1"));
        Assert.False(MockOptions.ValidFaultPage("-1"));
        Assert.False(MockOptions.ValidFaultPage("01"));
    }

    [Fact]
    public void Default_api_key_is_empty_and_invalid()
    {
        var options = new MockOptions();
        Assert.Equal("", options.ApiKey);
        Assert.False(Validator.TryValidateObject(options, new ValidationContext(options), null, true));
    }

    [Fact]
    public void Fault_page_properties_are_validated_directly()
    {
        var valid = new MockOptions { ApiKey = "k", FailPages = "1, 2", FailOncePages = "" };
        var invalidAlways = new MockOptions { ApiKey = "k", FailPages = "1,typo" };
        var invalidOnce = new MockOptions { ApiKey = "k", FailOncePages = "2,0" };
        var nullPages = new MockOptions { ApiKey = "k", FailPages = null! };
        Assert.True(Validator.TryValidateObject(valid, new ValidationContext(valid), null, true));
        Assert.False(Validator.TryValidateObject(invalidAlways, new ValidationContext(invalidAlways), null, true));
        Assert.False(Validator.TryValidateObject(invalidOnce, new ValidationContext(invalidOnce), null, true));
        Assert.False(Validator.TryValidateObject(nullPages, new ValidationContext(nullPages), null, true));
    }

    [Fact]
    public void Record_count_boundary_values_are_valid()
    {
        var zero = new MockOptions { RecordCount = 0, ApiKey = "k" };
        var maximum = new MockOptions { RecordCount = 1000000, ApiKey = "k" };
        Assert.True(System.ComponentModel.DataAnnotations.Validator.TryValidateObject(zero, new System.ComponentModel.DataAnnotations.ValidationContext(zero), null, true));
        Assert.True(System.ComponentModel.DataAnnotations.Validator.TryValidateObject(maximum, new System.ComponentModel.DataAnnotations.ValidationContext(maximum), null, true));
    }

    [Fact]
    public void A_record_count_above_the_maximum_is_invalid()
    {
        var aboveMaximum = new MockOptions { RecordCount = 1000001, ApiKey = "k" };
        Assert.False(Validator.TryValidateObject(aboveMaximum, new ValidationContext(aboveMaximum), null, true));
    }

    [Fact]
    public void A_negative_record_count_is_invalid()
    {
        var negative = new MockOptions { RecordCount = -1, ApiKey = "k" };
        Assert.False(System.ComponentModel.DataAnnotations.Validator.TryValidateObject(negative, new System.ComponentModel.DataAnnotations.ValidationContext(negative), null, true));
    }

    [Fact]
    public void Null_key_and_header_are_invalid()
    {
        var missingKey = new MockOptions { ApiKey = null! };
        var missingHeader = new MockOptions { ApiKey = "k", ApiKeyHeader = null! };
        Assert.False(System.ComponentModel.DataAnnotations.Validator.TryValidateObject(missingKey, new System.ComponentModel.DataAnnotations.ValidationContext(missingKey), null, true));
        Assert.False(System.ComponentModel.DataAnnotations.Validator.TryValidateObject(missingHeader, new System.ComponentModel.DataAnnotations.ValidationContext(missingHeader), null, true));
    }

    [Fact]
    public void A_single_line_api_key_is_valid()
    {
        var options = new MockOptions { ApiKey = "a b" };
        Assert.True(System.ComponentModel.DataAnnotations.Validator.TryValidateObject(options, new System.ComponentModel.DataAnnotations.ValidationContext(options), null, true));
        foreach (var key in new[] { "", " ", "a\rb", "a\nb" })
        {
            var invalid = new MockOptions { ApiKey = key };
            Assert.False(Validator.TryValidateObject(invalid, new ValidationContext(invalid), null, true));
        }
    }
}
