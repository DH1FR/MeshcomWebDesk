using MeshcomWebDesk.Helpers;

namespace MeshcomWebDesk.Tests.Helpers;

public class TemplateExpressionsTests
{
    private static ExpressionVariableResolver Vars(params (string Name, object? Value)[] vars)
    {
        var map = vars.ToDictionary(v => v.Name, v => v.Value, StringComparer.OrdinalIgnoreCase);
        return (string name, out object? value) =>
        {
            value = null;
            return map.TryGetValue(name, out value);
        };
    }

    [Fact]
    public void Text_without_a_block_is_returned_unchanged()
    {
        Assert.Equal("Hallo {callsign}", TemplateExpressions.Expand("Hallo {callsign}", Vars()));
    }

    [Theory]
    [InlineData(1.0, "Glatteis")]
    [InlineData(10.0, "")]
    public void If_chooses_the_branch_from_a_variable(double temp, string expected)
    {
        var result = TemplateExpressions.Expand("{=if({node-temp} < 3, 'Glatteis', '')}", Vars(("node-temp", temp)));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Block_is_replaced_inside_surrounding_text()
    {
        var result = TemplateExpressions.Expand("T={= {t} * 2 } °C", Vars(("t", 4.0)));
        Assert.Equal("T=8 °C", result);
    }

    [Fact]
    public void Numbers_are_formatted_culture_independent_without_trailing_zeros()
    {
        Assert.Equal("2.5", TemplateExpressions.Expand("{=5 / 2}", Vars()));
        Assert.Equal("3", TemplateExpressions.Expand("{=1.5 * 2}", Vars()));
    }

    [Fact]
    public void Has_is_false_for_a_variable_without_value_and_true_otherwise()
    {
        var text = "{=if(has({batt}), 'ok', 'n/a')}";
        Assert.Equal("n/a", TemplateExpressions.Expand(text, Vars(("batt", null))));
        Assert.Equal("ok",  TemplateExpressions.Expand(text, Vars(("batt", 80.0))));
        Assert.Equal("n/a", TemplateExpressions.Expand(text, Vars(("batt", ""))));
    }

    [Fact]
    public void Braces_inside_quoted_text_are_left_alone_for_the_later_variable_expansion()
    {
        var result = TemplateExpressions.Expand("{=if(true, 'Akku von {callsign}', '')}", Vars());
        Assert.Equal("Akku von {callsign}", result);
    }

    [Fact]
    public void Variable_value_cannot_change_the_expression()
    {
        // A callsign/name that looks like an expression is only ever a value.
        var result = TemplateExpressions.Expand("{={name}}", Vars(("name", "1 + 1")));
        Assert.Equal("1 + 1", result);
    }

    [Fact]
    public void Failed_block_becomes_empty_and_is_reported()
    {
        var errors = new List<(string Expr, string Reason)>();
        var result = TemplateExpressions.Expand("a{=nope({x})}b", Vars(("x", 1.0)), (e, r) => errors.Add((e, r)));

        Assert.Equal("ab", result);
        var err = Assert.Single(errors);
        Assert.Equal("nope({x})", err.Expr);
    }

    [Fact]
    public void Unknown_variable_is_reported()
    {
        var errors = new List<string>();
        var result = TemplateExpressions.Expand("{={missing}}", Vars(), (_, r) => errors.Add(r));

        Assert.Equal("", result);
        Assert.Contains("unknown variable {missing}", Assert.Single(errors));
    }

    [Fact]
    public void Block_without_closing_brace_is_left_as_it_is()
    {
        Assert.Equal("x {=1 + 1", TemplateExpressions.Expand("x {=1 + 1", Vars()));
    }

    [Fact]
    public void Multiple_blocks_are_all_replaced()
    {
        Assert.Equal("2 and 4", TemplateExpressions.Expand("{=1+1} and {=2*2}", Vars()));
    }

    [Fact]
    public void Line_breaks_in_the_template_become_single_blanks()
    {
        var result = TemplateExpressions.Expand("{=if(true,\n    'a',\n    'b')}\nnext", Vars());
        Assert.Equal("a next", result);
    }

    [Fact]
    public void Too_long_expression_is_rejected()
    {
        var body = new string('1', TemplateExpressions.MaxExpressionLength + 1);
        var errors = new List<string>();
        Assert.Equal("", TemplateExpressions.Expand("{=" + body + "}", Vars(), (_, r) => errors.Add(r)));
        Assert.Single(errors);
    }

    [Fact]
    public void Check_returns_nothing_for_valid_blocks()
    {
        Assert.Empty(TemplateExpressions.Check("{=if({t} < 3, 'x', '')}", Vars(("t", 1.0))));
    }

    [Fact]
    public void Check_reports_unknown_variable_syntax_error_and_missing_brace()
    {
        Assert.Single(TemplateExpressions.Check("{={nope}}", Vars()));
        Assert.Single(TemplateExpressions.Check("{=1 +}", Vars()));
        Assert.Single(TemplateExpressions.Check("{=1 + 1", Vars()));
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("one line", "one line")]
    [InlineData("a\r\n   b", "a b")]
    [InlineData("\n a \n", "a")]
    public void NormalizeLineBreaks_makes_one_line(string? input, string expected)
    {
        Assert.Equal(expected, TemplateExpressions.NormalizeLineBreaks(input));
    }

    [Theory]
    [InlineData("{=1}", true)]
    [InlineData("{callsign}", false)]
    [InlineData(null, false)]
    public void ContainsExpression_detects_blocks(string? text, bool expected)
    {
        Assert.Equal(expected, TemplateExpressions.ContainsExpression(text));
    }
}
