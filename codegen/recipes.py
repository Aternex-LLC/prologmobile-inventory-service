import argparse
import pathlib
import re
import sys
from dataclasses import dataclass, field

ROOT = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))

import pseudocode_to_csharp as converter

VALUE_TYPES = {"int", "long", "decimal", "DateTimeOffset"}
SUFFIX = {"int": "", "long": "L", "decimal": "m"}
STEP = {"int": "1", "long": "1L", "decimal": "0.01m"}


class RecipeError(Exception):
    pass


@dataclass
class Rule:
    name: str
    type: str
    required: bool = False
    trim: bool = False
    not_blank: bool = False
    minimum: str | None = None
    maximum: str | None = None
    utc: bool = False

    @property
    def wire(self):
        return self.name[0].lower() + self.name[1:]


@dataclass
class Recipe:
    kind: str
    settings: dict = field(default_factory=dict)
    rules: list = field(default_factory=list)


def parse(text):
    lines = [line.rstrip() for line in text.splitlines() if line.strip()]
    if not lines or not lines[0].startswith("RECIPE "):
        raise RecipeError("a recipe starts with RECIPE <kind>")
    recipe = Recipe(lines[0].split(" ", 1)[1].strip())
    for number, line in enumerate(lines[1:], 2):
        keyword, _, rest = line.partition(" ")
        if keyword == "FIELD":
            recipe.rules.append(parse_rule(rest, number))
        elif keyword.isupper() and rest:
            recipe.settings[keyword] = rest.strip()
        else:
            raise RecipeError(f"line {number}: unknown recipe line {line!r}")
    return recipe


def parse_rule(text, number):
    words = text.split()
    if len(words) < 2:
        raise RecipeError(f"line {number}: FIELD <Name> <type> <rules>")
    rule = Rule(words[0], words[1])
    if rule.type not in VALUE_TYPES | {"string"}:
        raise RecipeError(f"line {number}: type {rule.type} is not supported (string, {', '.join(sorted(VALUE_TYPES))})")
    rest = words[2:]
    while rest:
        word = rest.pop(0)
        if word == "REQUIRED":
            rule.required = True
        elif word == "TRIM" and rule.type == "string":
            rule.trim = True
        elif word == "NOTBLANK" and rule.type == "string":
            rule.not_blank = True
        elif word in ("MIN", "MAX") and rule.type in SUFFIX and rest:
            setattr(rule, "minimum" if word == "MIN" else "maximum", rest.pop(0))
        elif word == "UTC" and rule.type == "DateTimeOffset":
            rule.utc = True
        else:
            raise RecipeError(f"line {number}: rule {word!r} does not apply to {rule.name} ({rule.type})")
    if not rule.required:
        raise RecipeError(f"line {number}: only REQUIRED fields are supported so far")
    return rule


def literal(rule, value):
    return f"{value}{SUFFIX[rule.type]}"


def nullable(rule):
    return f"{rule.type}?"


def bound_member(rule, which):
    keyword = "CONST" if rule.type in ("int", "long") else "FIELD"
    static = "" if keyword == "CONST" else "static readonly "
    value = rule.minimum if which == "Min" else rule.maximum
    return f"{keyword} public {static}{rule.type} {which}{rule.name} = {literal(rule, value)}"


def check_body(rule):
    access = f"record.{rule.name}"
    lines = [f"  IF {access} is null RETURN \"{rule.wire} is missing\""]
    if rule.not_blank:
        lines.append(f"  RETURN string.IsNullOrWhiteSpace({access}) ? \"{rule.wire} is blank\" : null")
    elif rule.minimum is not None and rule.maximum is not None:
        lines.append(f"  RETURN {access} < Min{rule.name} || {access} > Max{rule.name} ? \"{rule.wire} is outside {rule.minimum} to {rule.maximum}\" : null")
    elif rule.minimum is not None:
        lines.append(f"  RETURN {access} < Min{rule.name} ? \"{rule.wire} is below {rule.minimum}\" : null")
    elif rule.maximum is not None:
        lines.append(f"  RETURN {access} > Max{rule.name} ? \"{rule.wire} is above {rule.maximum}\" : null")
    elif rule.utc:
        lines.append(f"  RETURN {access}.Value.Offset == TimeSpan.Zero ? null : \"{rule.wire} is not UTC\"")
    else:
        lines.append("  RETURN null")
    return lines


def item_value(rule):
    if rule.type == "string":
        return f"record.{rule.name}!.Trim()" if rule.trim else f"record.{rule.name}!"
    return f"record.{rule.name}!.Value"


def sample(rule):
    if rule.type == "string":
        return f"\"Sample {rule.name}\""
    if rule.type == "DateTimeOffset":
        return "new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)"
    value = rule.minimum if rule.minimum is not None else "1"
    return literal(rule, value)


def validated_record(recipe):
    s = recipe.settings
    for key in ("NAMESPACE", "FOLDER", "TESTS", "ITEM", "SOURCE", "CHECK", "VALIDATOR", "KEY"):
        if key not in s:
            raise RecipeError(f"validated-record needs {key}")
    rules = recipe.rules
    key = next((r for r in rules if r.name == s["KEY"]), None)
    if key is None or key.type not in ("int", "long"):
        raise RecipeError("KEY must name an int or long FIELD")
    ns, folder, tests_ns = s["NAMESPACE"], s["FOLDER"], s["TESTS"]
    tests_folder = s.get("TESTFOLDER", tests_ns)
    item, source, check, validator = s["ITEM"], s["SOURCE"], s["CHECK"], s["VALIDATOR"]
    parts = [
        f"FILE {folder}/{source}.cs\nNAMESPACE {ns}\nRECORD public sealed {source}("
        + ", ".join(f"{nullable(r)} {r.name}" for r in rules) + ")",
        f"FILE {folder}/{item}.cs\nNAMESPACE {ns}\nRECORD public sealed {item}("
        + ", ".join(f"{r.type} {r.name}" for r in rules) + ")",
        f"FILE {folder}/{check}.cs\nNAMESPACE {ns}\nRECORD public sealed {check}({item}? Item, string? Problem)",
    ]
    lines = [f"FILE {folder}/{validator}.cs", f"NAMESPACE {ns}", f"CLASS public static {validator}"]
    for r in rules:
        if r.minimum is not None:
            lines.append(bound_member(r, "Min"))
        if r.maximum is not None:
            lines.append(bound_member(r, "Max"))
    lines.append(f"FIELD private static readonly Func<{source}, string?>[] Rules = [" + ", ".join(f"Invalid{r.name}" for r in rules) + "]")
    lines += [f"METHOD public static {check} Check({source} record)", "  NOTNULL record",
              "  FOREACH var rule in Rules", "    LET problem = rule(record)",
              f"    IF problem is not null RETURN new {check}(null, $\"record {{Describe(record)}}: {{problem}}\")",
              "  END", f"  RETURN new {check}(new {item}(" + ", ".join(item_value(r) for r in rules) + "), null)",
              f"METHOD private static string Describe({source} record)",
              f"  RETURN record.{key.name}?.ToString(CultureInfo.InvariantCulture) ?? \"without {key.wire}\""]
    for r in rules:
        lines.append(f"METHOD private static string? Invalid{r.name}({source} record)")
        lines += check_body(r)
    parts.append("\n".join(lines))
    parts.append(validated_record_tests(recipe, tests_ns, tests_folder, ns))
    return "\n".join(parts) + "\n"


def validated_record_tests(recipe, tests_ns, tests_folder, ns):
    s, rules = recipe.settings, recipe.rules
    item, source, validator, key = s["ITEM"], s["SOURCE"], s["VALIDATOR"], s["KEY"]
    t = [f"FILE {tests_folder}/{validator}Tests.cs", f"USING {ns}", f"NAMESPACE {tests_ns}",
         f"CLASS public sealed {validator}Tests",
         f"METHOD private static {source} Valid()",
         f"  RETURN new {source}(" + ", ".join(sample(r) for r in rules) + ")",
         "ATTR Fact", "METHOD public void Valid_record_becomes_the_item()",
         f"  LET check = {validator}.Check(Valid())",
         f"  DO Assert.Equal(new {item}(" + ", ".join(sample(r) for r in rules) + "), check.Item)",
         "  DO Assert.Null(check.Problem)",
         "ATTR Fact", "METHOD public void Null_record_throws()",
         f"  DO Assert.Throws<ArgumentNullException>(() => {validator}.Check(null!))"]
    for r in rules:
        t += ["ATTR Fact", f"METHOD public void Missing_{r.wire}_is_rejected()",
              f"  LET check = {validator}.Check(Valid() with {{ {r.name} = null }})",
              "  DO Assert.Null(check.Item)"]
        if r.name == key:
            t.append(f"  DO Assert.Equal(\"record without {r.wire}: {r.wire} is missing\", check.Problem)")
        else:
            t.append(f"  DO Assert.Equal($\"record {{Valid().{key}}}: {r.wire} is missing\", check.Problem)")
        if r.not_blank:
            t += ["ATTR Theory", "ATTR InlineData(\"\")", "ATTR InlineData(\"   \")", "ATTR InlineData(\"\\t\")",
                  f"METHOD public void Blank_{r.wire}_is_rejected(string value)",
                  f"  DO Assert.EndsWith(\"{r.wire} is blank\", {validator}.Check(Valid() with {{ {r.name} = value }}).Problem)"]
        if r.trim:
            t += ["ATTR Fact", f"METHOD public void {r.name}_is_trimmed()",
                  f"  DO Assert.Equal(\"value\", {validator}.Check(Valid() with {{ {r.name} = \"  value \" }}).Item!.{r.name})"]
        for which, bound, outside in (("Min", r.minimum, "-"), ("Max", r.maximum, "+")):
            if bound is None:
                continue
            t += ["ATTR Fact", f"METHOD public void {r.name}_at_its_{which.lower()}imum_is_accepted()",
                  f"  DO Assert.NotNull({validator}.Check(Valid() with {{ {r.name} = {validator}.{which}{r.name} }}).Item)",
                  "ATTR Fact", f"METHOD public void {r.name}_past_its_{which.lower()}imum_is_rejected()",
                  f"  DO Assert.Null({validator}.Check(Valid() with {{ {r.name} = {validator}.{which}{r.name} {outside} {STEP[r.type]} }}).Item)"]
            t += ["ATTR Fact", f"METHOD public void {r.name}_{which.lower()}imum_is_{bound}()",
                  f"  DO Assert.Equal({literal(r, bound)}, {validator}.{which}{r.name})"]
        if r.utc:
            t += ["ATTR Fact", f"METHOD public void {r.name}_not_in_utc_is_rejected()",
                  f"  LET check = {validator}.Check(Valid() with {{ {r.name} = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromHours(1)) }})",
                  f"  DO Assert.EndsWith(\"{r.wire} is not UTC\", check.Problem)"]
    return "\n".join(t)


RECIPES = {"validated-record": validated_record}


def expand(text):
    recipe = parse(text)
    if recipe.kind not in RECIPES:
        raise RecipeError(f"unknown recipe {recipe.kind!r}; known: {', '.join(sorted(RECIPES))}")
    return RECIPES[recipe.kind](recipe)


def main():
    parser = argparse.ArgumentParser(description="Expand a recipe into pseudocode and generate its C# under --root.")
    parser.add_argument("recipe")
    parser.add_argument("--root", help="write the generated types under this project folder")
    args = parser.parse_args()
    try:
        text = expand(pathlib.Path(args.recipe).read_text())
        if args.root:
            for path in converter.write_types(args.root, text):
                print(f"wrote {path}")
        else:
            sys.stdout.write(text)
    except (RecipeError, converter.FormatError) as error:
        print(f"RECIPE ERROR: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
