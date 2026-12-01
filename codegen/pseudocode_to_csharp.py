import argparse
import concurrent.futures
import json
import subprocess
import os
import pathlib
import re
import sys
from dataclasses import dataclass, field

TEMPLATES = pathlib.Path(__file__).resolve().parent / "templates"
MAX_COMPLEXITY = 4
MODIFIERS = {"public", "internal", "private", "protected", "sealed", "static", "abstract", "partial", "readonly",
             "file", "unsafe", "ref", "new"}
TYPE_KINDS = {"CLASS": "class", "STRUCT": "struct", "INTERFACE": "interface", "RECORD": "record", "ENUM": "enum",
              "DELEGATE": "delegate"}
MEMBER_KEYWORDS = {"CONST", "FIELD", "CTOR", "EVENT", "PROP", "METHOD", "VALUE", "INJECT", "OPTIONS"}
MEMBER_ORDER = ["CONST", "FIELD", "CTOR", "EVENT", "PROP", "METHOD", "EXTENSION", "VALUE"]
COMPACT = {"CONST", "FIELD", "VALUE"}
LOG_LEVELS = {"Trace", "Debug", "Information", "Warning", "Error", "Critical"}
ACCESSOR = re.compile(r"^((?:private|protected|internal)(?: (?:private|protected|internal))? )?(GET|SET|INIT)$")
SLOT_LINE = re.compile(r"^(\s*)\{\{(\w+)\}\}$")
SLOT = re.compile(r"\{\{(\w+)\}\}")
SINGLE_IF = re.compile(r"^(.+?) (THROW|RETURN|BREAK|CONTINUE|SET|DO)(?: (.+))?$")
RAW_STRING = re.compile(r'[$@]*"""[\s\S]*?"""')
STRING_LITERAL = re.compile(r'[$@]*"(?:[^"\\]|\\.)*"')
BRANCH_OPERATORS = re.compile(r"&&|\|\||\?\?(?!=)|\?[.\[]| \? ")
TYPED_LEFT = re.compile(r"^[\w<>\[\],.?() ]+\s+\w+$")
TERMINATORS = {"RETURN", "THROW", "BREAK", "CONTINUE"}
GUARDS = {
    "NOT NULL": "terms/guard-not-null", "NOT EMPTY": "terms/guard-not-empty", "NOT NEGATIVE": "terms/guard-not-negative",
    "POSITIVE": "terms/guard-positive", "NOT ZERO": "terms/guard-not-zero", "DEFINED": "terms/guard-defined",
    "NOT CANCELLED": "terms/guard-not-cancelled", "NOT DISPOSED": "terms/guard-not-disposed",
}


KNOWN_NAMESPACES = {
    "Microsoft.AspNetCore.Http": ["HttpRequest", "HttpContext", "DefaultHttpContext", "IResult", "Results", "IStatusCodeHttpResult", "StatusCodes"],
    "Microsoft.AspNetCore.Http.HttpResults": ["Ok", "ProblemHttpResult", "NotFound", "BadRequest", "JsonHttpResult", "NoContent", "Created"],
    "Microsoft.Extensions.Logging.Abstractions": ["NullLogger", "NullLoggerFactory"],
    "Microsoft.Extensions.Time.Testing": ["FakeTimeProvider"],
    "Microsoft.Extensions.Logging": ["ILogger", "ILoggerFactory", "LogLevel", "LoggerMessage", "EventId"],
    "Microsoft.Extensions.Options": ["IOptions", "IOptionsMonitor", "IOptionsSnapshot", "Options"],
    "System.Net.Http.Json": ["GetFromJsonAsync", "ReadFromJsonAsync", "PostAsJsonAsync", "PutAsJsonAsync", "JsonContent"],
    "System.Runtime.CompilerServices": ["EnumeratorCancellation", "CallerMemberName", "CallerArgumentExpression"],
    "System.Collections.Frozen": ["FrozenDictionary", "FrozenSet", "ToFrozenDictionary", "ToFrozenSet"],
    "System.Collections.Immutable": ["ImmutableArray", "ImmutableList", "ImmutableDictionary", "ImmutableHashSet"],
    "System.Collections.Concurrent": ["ConcurrentDictionary", "ConcurrentQueue", "ConcurrentBag", "BlockingCollection"],
    "System.Diagnostics.CodeAnalysis": ["NotNullWhen", "MaybeNullWhen", "MemberNotNull", "DoesNotReturn"],
    "System.Diagnostics": ["Stopwatch", "DebuggerDisplay", "Activity", "ActivitySource"],
    "System.Globalization": ["CultureInfo", "NumberStyles", "DateTimeStyles"],
    "System.Text": ["Encoding", "StringBuilder"],
    "System.Text.RegularExpressions": ["Regex", "GeneratedRegex", "RegexOptions"],
    "System.Text.Json": ["JsonSerializer", "JsonSerializerOptions", "JsonElement", "JsonDocument"],
    "System.Text.Json.Serialization": ["JsonPropertyName", "JsonIgnore", "JsonConverter", "JsonStringEnumConverter"],
    "System.Net": ["HttpStatusCode", "IPAddress"],
    "System.Threading.Channels": ["Channel", "ChannelReader", "ChannelWriter"],
    "Microsoft.Extensions.Time.Testing": ["FakeTimeProvider"],
    "Microsoft.AspNetCore.Mvc.Testing": ["WebApplicationFactory", "WebApplicationFactoryClientOptions"],
    "Microsoft.Extensions.Logging.Abstractions": ["NullLogger", "NullLoggerFactory"],
    "Microsoft.AspNetCore.Diagnostics": ["IExceptionHandler"],
    "Microsoft.Extensions.Hosting": ["BackgroundService", "IHostedService"],
    "Microsoft.Extensions.DependencyInjection.Extensions": ["TryAddSingleton", "TryAddScoped", "TryAddTransient"],
    "Microsoft.AspNetCore.Mvc": ["ProblemDetails", "ValidationProblemDetails"],
    "System.ComponentModel.DataAnnotations": ["Required", "RequiredAttribute", "RangeAttribute", "RegularExpression",
                                              "RegularExpressionAttribute", "StringLength", "MinLength", "MaxLength",
                                              "Url", "EmailAddress", "ValidationContext", "ValidationResult", "Validator"],
    "Microsoft.Extensions.Diagnostics.HealthChecks": ["IHealthCheck", "HealthCheckResult", "HealthCheckContext",
                                                      "HealthStatus"],
    "Polly": ["PredicateBuilder", "Outcome", "ResiliencePipelineBuilder", "ResiliencePipeline"],
    "Polly.Retry": ["RetryPredicateArguments", "RetryStrategyOptions", "OnRetryArguments"],
    "Polly.Timeout": ["TimeoutRejectedException", "TimeoutStrategyOptions"],
    "Polly.RateLimiting": ["RateLimiterRejectedException", "RateLimiterStrategyOptions"],
    "Polly.CircuitBreaker": ["CircuitBreakerPredicateArguments", "BrokenCircuitException", "CircuitBreakerStrategyOptions"],
    "Microsoft.Extensions.Http.Resilience": ["HttpRetryStrategyOptions", "HttpCircuitBreakerStrategyOptions",
                                             "HttpTimeoutStrategyOptions", "HttpRateLimiterStrategyOptions",
                                             "ResilienceHandlerContext", "HttpClientResiliencePredicates"],
    "System.Threading.RateLimiting": ["SlidingWindowRateLimiter", "SlidingWindowRateLimiterOptions",
                                      "FixedWindowRateLimiter", "TokenBucketRateLimiter", "ConcurrencyLimiter",
                                      "QueueProcessingOrder", "RateLimitLease"],
}
KNOWN_TYPES = {name: namespace for namespace, names in KNOWN_NAMESPACES.items() for name in names}
WORD = re.compile(r"\b[A-Z]\w*\b")


def known_usings(text, project_types=None):
    known = {**KNOWN_TYPES, **(project_types or {})}
    return {known[word] for word in WORD.findall(strip_strings(text)) if word in known}


NEVER_CONST = {"TimeSpan", "DateTime", "DateTimeOffset", "DateOnly", "TimeOnly", "Guid", "Uri"}


class FormatError(Exception):
    pass


def fill(template_name, **slots):
    text = (TEMPLATES / f"{template_name}.template").read_text().rstrip("\n")
    lines = []
    for line in text.split("\n"):
        own_line = SLOT_LINE.match(line)
        if own_line:
            indent, name = own_line.groups()
            value = slots[name]
            if value == "":
                continue
            lines.extend(f"{indent}{part}" if part else "" for part in value.split("\n"))
        else:
            lines.append(SLOT.sub(lambda m: slots[m.group(1)], line))
    return "\n".join(lines)


@dataclass
class Simple:
    kind: str
    text: str


@dataclass
class Term:
    template: str
    slots: dict
    branches: int = 0
    block: bool = False


@dataclass
class SwitchExpression:
    kind: str
    subject: str
    arms: list = field(default_factory=list)
    suffix: str = ""


@dataclass
class Lambda:
    kind: str
    head: str
    body: list = field(default_factory=list)
    suffix: str = ""


@dataclass
class IfChain:
    branches: list = field(default_factory=list)
    otherwise: list | None = None


@dataclass
class Loop:
    kind: str
    header: str
    body: list = field(default_factory=list)


@dataclass
class Try:
    body: list = field(default_factory=list)
    catches: list = field(default_factory=list)
    final: list | None = None


@dataclass
class Switch:
    subject: str
    sections: list = field(default_factory=list)


@dataclass
class Member:
    kind: str
    text: str
    attributes: list
    steps: list = field(default_factory=list)
    line: int = 0
    children: list = field(default_factory=list)
    separator: str = ""


@dataclass
class Context:
    type_name: str = ""
    token: str | None = None
    usings: set = field(default_factory=set)
    log_messages: dict = field(default_factory=dict)


def strip_strings(text):
    return STRING_LITERAL.sub('""', RAW_STRING.sub('""', text))


def require(condition, number, message):
    if not condition:
        raise FormatError(f"line {number}: {message}")


def parse_guard(rest, number):
    value, _, condition = rest.partition(" ")
    if condition in GUARDS:
        return Term(GUARDS[condition], {"value": value}, branches=int(condition == "DEFINED"), block=condition == "DEFINED")
    if condition.startswith("AT LEAST "):
        return Term("terms/guard-at-least", {"value": value, "limit": condition[len("AT LEAST "):]})
    if condition.startswith("AT MOST "):
        return Term("terms/guard-at-most", {"value": value, "limit": condition[len("AT MOST "):]})
    if condition.startswith("IN ") and ".." in condition:
        low, high = condition[len("IN "):].split("..", 1)
        return Term("terms/guard-in", {"value": value, "low": low.strip(), "high": high.strip()})
    raise FormatError(f"line {number}: unknown GUARD {rest!r}")


def parse_http(rest, number, context):
    require(context.token, number, "HTTP needs a CancellationToken parameter on the method")
    verb, _, rest = rest.partition(" ")
    target, _, read = rest.partition(" AS ")
    read_type, _, name = read.partition(" INTO ")
    slots = {"token": context.token, "type": read_type.strip(), "name": name.strip()}
    if verb in ("GET", "DELETE"):
        slots["uri"] = target.strip()
    elif verb in ("POST", "PUT"):
        uri, _, body = target.partition(" JSON ")
        require(body, number, f"HTTP {verb} needs '<uri> JSON <body>'")
        slots.update(uri=uri.strip(), body=body.strip(), send="PostAsJsonAsync" if verb == "POST" else "PutAsJsonAsync")
    else:
        raise FormatError(f"line {number}: unknown HTTP verb {verb!r}")
    require(bool(read_type) == bool(name), number, "HTTP reads need both 'AS <Type>' and 'INTO <name>'")
    if verb == "GET":
        require(name, number, "HTTP GET needs 'AS <Type> INTO <name>'")
    if name or verb in ("POST", "PUT"):
        context.usings.add("System.Net.Http.Json")
    template = {"GET": "terms/http-get-json", "DELETE": "terms/http-delete"}.get(verb)
    if verb in ("POST", "PUT"):
        template = "terms/http-send-json-read" if name else "terms/http-send-json"
    if verb == "DELETE" and name:
        raise FormatError(f"line {number}: HTTP DELETE does not read a body")
    return Term(template, slots)


LOG_LINE = re.compile(r'^(\w+) (\w+) ("(?:[^"\\]|\\.)*")(?: \((.*)\))?$')


def parse_log(rest, number, context):
    match = LOG_LINE.match(rest)
    require(match, number, 'LOG is \'LOG <Level> <Name> "<template>" (<type> <name>, ...)\'')
    level, name, template, parameters = match.groups()
    require(level in LOG_LEVELS, number, f"LOG level must be one of {', '.join(sorted(LOG_LEVELS))}")
    declarations, arguments = [], []
    for parameter in split_parameters((parameters or "").strip()):
        declaration, _, value = parameter.partition("=")
        declarations.append(declaration.strip())
        arguments.append(value.strip() or declaration.split()[-1])
    names = {d.split()[-1].lower() for d in declarations if d.split()[0] != "Exception"}
    for hole in re.findall(r"\{(\w+)", template):
        require(hole.lower() in names, number, f"LOG {name}: the template's {{{hole}}} needs a parameter named {hole[0].lower() + hole[1:]}")
    parameters = ", ".join(declarations)
    message = (level, template, parameters)
    previous = context.log_messages.setdefault(name, message)
    require(previous == message, number, f"LOG {name} is already defined differently")
    context.usings.add("Microsoft.Extensions.Logging")
    return Term("terms/log", {"name": name, "arguments": ", ".join(arguments)})


def split_parameters(text):
    parts, depth, current = [], 0, ""
    for char in text:
        depth += {"(": 1, "<": 1, "[": 1, ")": -1, ">": -1, "]": -1}.get(char, 0)
        if char == "," and depth == 0:
            parts.append(current)
            current = ""
        else:
            current += char
    return [p.strip() for p in parts + [current] if p.strip()]


def parse_steps(raw_steps, label, context=None):
    context = context or Context()
    root = []
    stack = [(None, root)]
    openers = []

    def open_block(node, body, number, line):
        stack[-1][1].append(node)
        stack.append((node, body))
        openers.append((number, line))

    for number, line in raw_steps:
        keyword, _, rest = line.partition(" ")
        if line.startswith("END") and line[3:4] in (")", "]", ",", ";"):
            keyword, rest = "END", line[3:]
        node, body = stack[-1]
        if isinstance(node, SwitchExpression) and keyword not in ("CASE", "END"):
            raise FormatError(f"line {number}: only CASE lines belong in a switch expression")
        if keyword == "END":
            require(node is not None, number, f"END without an open block in {label}")
            if isinstance(node, Loop) and node.kind == "DO":
                require(rest.startswith("WHILE "), number, "a DO block ends with 'END WHILE <condition>'")
                node.header = rest[len("WHILE "):]
            elif isinstance(node, (SwitchExpression, Lambda)):
                node.suffix = rest
            else:
                require(not rest, number, "only a DO block ends with 'END WHILE <condition>', and only a lambda or switch expression takes text after END")
            stack.pop()
            openers.pop()
        elif line.startswith("ELSE IF "):
            require(isinstance(node, IfChain) and node.otherwise is None, number, "ELSE IF without IF")
            node.branches.append((line[len("ELSE IF "):], []))
            stack[-1] = (node, node.branches[-1][1])
        elif keyword == "ELSE":
            require(isinstance(node, IfChain) and node.otherwise is None and not rest, number, "ELSE without IF")
            node.otherwise = []
            stack[-1] = (node, node.otherwise)
        elif keyword == "CATCH":
            require(isinstance(node, Try) and node.final is None, number, "CATCH without TRY")
            declaration, _, condition = rest.partition(" WHEN ")
            if rest.startswith("WHEN "):
                declaration, condition = "", rest[len("WHEN "):]
            node.catches.append((declaration.strip(), condition.strip(), []))
            stack[-1] = (node, node.catches[-1][2])
        elif keyword == "FINALLY":
            require(isinstance(node, Try) and node.final is None, number, "FINALLY without TRY")
            node.final = []
            stack[-1] = (node, node.final)
        elif keyword in ("CASE", "DEFAULT") and isinstance(node, SwitchExpression):
            require(keyword == "CASE" and " => " in rest, number, "a switch expression arm is 'CASE <pattern> => <value>'")
            node.arms.append(rest.replace(" WHEN ", " when "))
        elif keyword in ("CASE", "DEFAULT"):
            require(isinstance(node, Switch), number, f"{keyword} without SWITCH")
            label_text = "default" if keyword == "DEFAULT" else rest.replace(" WHEN ", " when ")
            require(keyword == "DEFAULT" or rest, number, "CASE needs a pattern")
            if node.sections and not node.sections[-1][1]:
                node.sections[-1][0].append(label_text)
            else:
                node.sections.append(([label_text], []))
            stack[-1] = (node, node.sections[-1][1])
        elif keyword == "IF":
            single = SINGLE_IF.match(rest)
            if single:
                condition, verb, value = single.groups()
                body.append(IfChain([(condition, [Simple(verb, value or "")])]))
            else:
                chain = IfChain([(rest, [])])
                open_block(chain, chain.branches[0][1], number, line)
        elif keyword in ("FOREACH", "FOR", "WHILE", "LOCK", "LOCAL"):
            require(rest, number, f"{keyword} needs a header")
            loop = Loop(keyword, rest)
            open_block(loop, loop.body, number, line)
        elif line == "DO" or line in ("CHECKED", "UNCHECKED"):
            loop = Loop(line, "")
            open_block(loop, loop.body, number, line)
        elif keyword == "AWAIT" and rest.startswith("FOREACH "):
            loop = Loop("AWAIT FOREACH", rest[len("FOREACH "):])
            open_block(loop, loop.body, number, line)
        elif keyword == "AWAIT" and rest.startswith("USING "):
            body.append(Simple("AWAIT USING", rest[len("USING "):]))
        elif keyword == "TRY":
            attempt = Try()
            open_block(attempt, attempt.body, number, line)
        elif keyword == "SWITCH":
            require(rest, number, "SWITCH needs an expression")
            switch = Switch(rest)
            open_block(switch, [], number, line)
        elif keyword in ("RETURN", "LET", "SET", "DO", "AWAIT") and rest.endswith("=>"):
            lambda_node = Lambda(keyword, rest)
            open_block(lambda_node, lambda_node.body, number, line)
        elif keyword in ("RETURN", "LET", "SET") and rest.endswith(" switch"):
            expression = SwitchExpression(keyword, rest[: -len(" switch")])
            open_block(expression, [], number, line)
        elif keyword == "GUARD":
            body.append(parse_guard(rest, number))
        elif keyword == "LOG":
            body.append(parse_log(rest, number, context))
        elif keyword == "HTTP":
            body.append(parse_http(rest, number, context))
        elif keyword == "EXPECT" and rest:
            body.append(parse_expect(rest, number))
        elif keyword == "YIELD" and rest == "BREAK":
            body.append(Simple("YIELD BREAK", ""))
        elif keyword in ("NOTNULL", "SET", "LET", "USING", "DO", "AWAIT", "YIELD") and rest:
            body.append(Simple(keyword, rest))
        elif keyword in ("RETURN", "BREAK", "CONTINUE", "THROW"):
            body.append(Simple(keyword, rest))
        else:
            raise FormatError(f"line {number}: unknown step {line!r} in {label}")
    if openers:
        number, line = openers[-1]
        raise FormatError(f"line {number}: {line!r} in {label} has no END")
    return root


def walk_texts(nodes):
    for node in nodes:
        if isinstance(node, Simple):
            yield 0, node.text
        elif isinstance(node, Term):
            yield node.branches, " ".join(str(v) for v in node.slots.values())
        elif isinstance(node, SwitchExpression):
            yield 0, node.subject
            for arm in node.arms:
                yield 0, arm
        elif isinstance(node, Lambda):
            yield 0, node.head
            yield from walk_texts(node.body)
        elif isinstance(node, IfChain):
            for condition, body in node.branches:
                yield 1, condition
                yield from walk_texts(body)
            yield from walk_texts(node.otherwise or [])
        elif isinstance(node, Loop):
            yield int(node.kind in ("FOREACH", "FOR", "WHILE", "DO", "AWAIT FOREACH")), node.header
            yield from walk_texts(node.body)
        elif isinstance(node, Switch):
            yield 0, node.subject
            for labels, body in node.sections:
                yield len(labels), " ".join(labels)
                yield from walk_texts(body)
        else:
            yield from walk_texts(node.body)
            for _, condition, body in node.catches:
                yield 0, condition
                yield from walk_texts(body)
            yield from walk_texts(node.final or [])


def complexity(nodes, extra_text=""):
    total = 1 + len(BRANCH_OPERATORS.findall(strip_strings(extra_text)))
    for branches, text in walk_texts(nodes):
        total += branches + len(BRANCH_OPERATORS.findall(strip_strings(text)))
    return total


SIMPLE_TEMPLATES = {
    "NOTNULL": ("steps/not-null", "parameter"), "SET": ("steps/set", "assignment"),
    "USING": ("steps/using", "assignment"), "AWAIT USING": ("steps/await-using", "assignment"),
    "DO": ("steps/do", "statement"), "AWAIT": ("steps/await", "expression"), "YIELD": ("steps/yield", "expression"),
}


def render_simple(node, expression=None):
    text = node.text if expression is None else expression
    if node.kind in SIMPLE_TEMPLATES:
        name, slot = SIMPLE_TEMPLATES[node.kind]
        return fill(name, **{slot: text})
    if node.kind == "LET":
        left = text.split("=", 1)[0].strip()
        typed = not left.startswith("(") and " " in left and TYPED_LEFT.match(left)
        return fill("steps/let-typed" if typed else "steps/let", assignment=text)
    if node.kind == "RETURN":
        return fill("steps/return", expression=text) if text else fill("steps/return-void")
    if node.kind == "THROW":
        return fill("steps/throw", expression=text) if text else fill("steps/rethrow")
    if node.kind == "YIELD BREAK":
        return fill("steps/yield-break")
    return fill(f"steps/{node.kind.lower()}")


def switch_expression_text(node):
    return fill("steps/switch-expression", subject=node.subject, arms="\n".join(f"{arm}," for arm in node.arms)) + node.suffix


def lambda_text(node):
    return node.head + "\n" + fill("steps/lambda-body", body=render_body(node.body)) + node.suffix


def render_term(node):
    if node.template == "terms/guard-in":
        slots = node.slots
        return "\n".join([fill("terms/guard-at-least", value=slots["value"], limit=slots["low"]),
                          fill("terms/guard-at-most", value=slots["value"], limit=slots["high"])])
    return fill(node.template, **node.slots)


LOOP_TEMPLATES = {"FOREACH": ("steps/foreach", "header"), "FOR": ("steps/for", "header"),
                  "WHILE": ("steps/while", "condition"), "LOCK": ("steps/lock", "expression"),
                  "AWAIT FOREACH": ("steps/await-foreach", "header"), "DO": ("steps/do-while", "condition")}


def render_block(node):
    if isinstance(node, IfChain):
        parts = [fill("steps/if" if i == 0 else "steps/else-if", condition=condition, body=render_body(body))
                 for i, (condition, body) in enumerate(node.branches)]
        if node.otherwise is not None:
            parts.append(fill("steps/else", body=render_body(node.otherwise)))
        return "\n".join(parts)
    if isinstance(node, Loop):
        if node.kind in ("CHECKED", "UNCHECKED"):
            return fill(f"steps/{node.kind.lower()}", body=render_body(node.body))
        if node.kind == "LOCAL":
            return render_callable(node.header, node.body, "steps/local-function", "steps/local-function-expression")
        name, slot = LOOP_TEMPLATES[node.kind]
        header = node.header
        if node.kind in ("FOREACH", "AWAIT FOREACH") and re.match(r"^\w+ in ", header):
            header = f"var {header}"
        return fill(name, **{slot: header, "body": render_body(node.body)})
    if isinstance(node, Switch):
        sections = []
        for labels, body in node.sections:
            body = list(body)
            if not body or not (isinstance(body[-1], Simple) and body[-1].kind in TERMINATORS):
                body.append(Simple("BREAK", ""))
            label_lines = "\n".join(fill("steps/case-default") if l == "default" else fill("steps/case", pattern=l)
                                    for l in labels)
            sections.append(fill("steps/switch-section", labels=label_lines, body=render_body(body)))
        return fill("steps/switch", expression=node.subject, sections="\n".join(sections))
    parts = [fill("steps/try", body=render_body(node.body))]
    for declaration, condition, body in node.catches:
        filter_text = f" when ({condition})" if condition else ""
        template = "steps/catch" if declaration else "steps/catch-all"
        parts.append(fill(template, declaration=declaration, filter=filter_text, body=render_body(body)))
    if node.final is not None:
        parts.append(fill("steps/finally", body=render_body(node.final)))
    return "\n".join(parts)


def is_block(node):
    return isinstance(node, (IfChain, Loop, Try, Switch)) or (isinstance(node, Term) and node.block)


def render_node(node):
    if isinstance(node, Simple):
        return render_simple(node)
    if isinstance(node, Term):
        return render_term(node)
    if isinstance(node, SwitchExpression):
        return render_simple(Simple(node.kind, ""), switch_expression_text(node))
    if isinstance(node, Lambda):
        return render_simple(Simple(node.kind, node.head), lambda_text(node))
    return render_block(node)


def render_body(nodes):
    chunks = []
    for i, node in enumerate(nodes):
        if isinstance(node, Loop) and node.kind == "LOCAL" and chunks:
            chunks.append("")
        chunks.append(render_node(node))
        if is_block(node) and i < len(nodes) - 1:
            chunks.append("")
    return "\n".join(chunks)


def parameter_list(signature):
    depth, angle = 0, 0
    for index, char in enumerate(signature):
        if char == "<" and index > 0 and (signature[index - 1].isalnum() or signature[index - 1] == "_"):
            angle += 1
        elif char == ">" and angle > 0:
            angle -= 1
        if char == "(" and depth == 0 and angle == 0 and index > 0 and not signature[index - 1].isspace():
            close, inner = index, 0
            for close in range(index, len(signature)):
                inner += {"(": 1, ")": -1}.get(signature[close], 0)
                if inner == 0:
                    break
            return index, close
        depth += {"(": 1, ")": -1, "<": 1, ">": -1}.get(char, 0) if char in "()" else 0
    raise FormatError(f"no parameter list in {signature!r}")


def split_constraints(signature):
    _, close = parameter_list(signature)
    head, tail = signature[: close + 1], signature[close + 1:]
    clauses = [c.strip() for c in re.split(r"\s+where\s+", tail) if c.strip()]
    return head + "".join(f"\n    where {c}" for c in clauses)


def render_callable(signature, steps, block_template, expression_template, attributes=""):
    signature = split_constraints(signature)
    if len(steps) == 1 and isinstance(steps[0], Simple) and steps[0].kind == "RETURN" and steps[0].text:
        return fill(expression_template, attributes=attributes, signature=signature, expression=steps[0].text)
    if len(steps) == 1 and isinstance(steps[0], SwitchExpression) and steps[0].kind == "RETURN":
        return fill(expression_template, attributes=attributes, signature=signature,
                    expression=switch_expression_text(steps[0]))
    return fill(block_template, attributes=attributes, signature=signature, body=render_body(steps))


def attributes_text(attributes):
    return "\n".join(f"[{a}]" for a in attributes)


def split_signature(signature):
    open_index, _ = parameter_list(signature)
    tokens = signature[:open_index].split()
    name = re.sub(r"<.*$", "", tokens[-1])
    skipped = MODIFIERS | {"async", "override", "virtual", "extern", "required", "implicit", "explicit"}
    return name, " ".join(t for t in tokens[:-1] if t not in skipped), "async" in tokens[:-1]


def check_async_name(signature, number):
    name, return_type, is_async = split_signature(signature)
    returns_task = re.match(r"(Task|ValueTask)\b", return_type) is not None
    if name == "Main":
        return
    if (returns_task or is_async) and not name.endswith("Async"):
        raise FormatError(f"line {number}: {name} returns a task, so its name must end in Async")
    if not (returns_task or is_async) and name.endswith("Async"):
        raise FormatError(f"line {number}: {name} does not return a task, so its name must not end in Async")


def check_complexity(label, score):
    if score > MAX_COMPLEXITY:
        raise FormatError(f"{label} has complexity {score}, above {MAX_COMPLEXITY}")


def token_parameter(signature):
    match = re.search(r"\bCancellationToken\s+(\w+)", signature)
    return match.group(1) if match else None


def render_accessors(member, context):
    sections, current = [], None
    for number, line in member.steps:
        accessor = ACCESSOR.match(line)
        if accessor:
            current = [accessor.group(1) or "", accessor.group(2).lower(), [], number]
            sections.append(current)
        else:
            require(current is not None, number, "a property body starts with GET, SET or INIT")
            current[2].append((number, line))
    rendered = []
    for access, name, raw, _ in sections:
        label = f"{member.text} {name}"
        steps = parse_steps(raw, label, context)
        check_complexity(label, complexity(steps))
        accessor = f"{access}{name}"
        if not steps:
            rendered.append(fill("members/accessor-auto", accessor=accessor))
        elif len(steps) == 1 and isinstance(steps[0], Simple) and steps[0].kind in ("RETURN", "SET", "DO") and steps[0].text:
            rendered.append(fill("members/accessor-expression", accessor=accessor, expression=steps[0].text))
        else:
            rendered.append(fill("members/accessor", accessor=accessor, body=render_body(steps)))
    return fill("members/property-with-accessors", attributes=attributes_text(member.attributes),
                declaration=member.text, accessors="\n".join(rendered))


def render_member(member, context, type_kind):
    attrs = attributes_text(member.attributes)
    text = member.text
    if member.kind == "CONST":
        access, declaration = text.split(" ", 1)
        const_type = declaration.split()[0]
        if const_type.rstrip("?") in NEVER_CONST:
            raise FormatError(f"line {member.line}: a {const_type} cannot be const; write FIELD {access} static readonly {declaration}")
        return fill("members/constant", attributes=attrs, access=access, declaration=declaration)
    if member.kind == "FIELD":
        return fill("members/field", attributes=attrs, declaration=text)
    if member.kind == "EVENT":
        words = text.split()
        modifiers = []
        while words and words[0] in MODIFIERS | {"virtual", "override", "abstract"}:
            modifiers.append(words.pop(0))
        return fill("members/event", attributes=attrs, modifiers=" ".join(modifiers), declaration=" ".join(words))
    if member.kind == "PROP":
        if member.steps:
            return render_accessors(member, context)
        _, _, expression = text.partition("=>")
        check_complexity(text.split("=>")[0].strip(), complexity([], expression))
        template = "members/property-accessors" if text.rstrip().endswith("}") else "members/property-expression"
        return fill(template, attributes=attrs, declaration=text)
    if member.kind == "VALUE":
        name, _, value = (part.strip() for part in text.partition("="))
        return fill("members/enum-value", attributes=attrs, name=name, value=value, separator=member.separator)
    if member.kind == "EXTENSION":
        children = "\n\n".join(render_member(child, context, "EXTENSION") for child in member.children)
        return fill("members/extension", receiver=text, members=children)
    if member.kind == "CTOR":
        return render_constructor(member, context, attrs)
    check_async_name(text, member.line)
    name = split_signature(text)[0]
    if not member.steps:
        if type_kind != "INTERFACE" and not re.search(r"\b(abstract|partial|extern)\b", text):
            raise FormatError(f"line {member.line}: {name} has no steps")
        return fill("members/method-declaration", attributes=attrs, signature=split_constraints(text))
    method_context = Context(context.type_name, token_parameter(text), context.usings, context.log_messages)
    steps = parse_steps(member.steps, name, method_context)
    check_complexity(name, complexity(steps))
    return render_callable(text, steps, "members/method", "members/method-expression", attrs)


def render_constructor(member, context, attrs):
    access, _, rest = member.text.partition("(")
    depth, end = 1, 0
    for end, char in enumerate(rest):
        depth += {"(": 1, ")": -1}.get(char, 0)
        if depth == 0:
            break
    parameters, initializer = rest[:end], rest[end + 1:].strip().lstrip(":").strip()
    label = f"constructor {context.type_name}"
    steps = parse_steps(member.steps, label, Context(context.type_name, token_parameter(parameters), context.usings,
                                                     context.log_messages))
    check_complexity(label, complexity(steps))
    if not steps and not initializer:
        raise FormatError(f"line {member.line}: constructor {context.type_name} has no steps")
    slots = dict(attributes=attrs, access=access.strip(), name=context.type_name, parameters=parameters,
                 body=render_body(steps))
    if initializer:
        return fill("members/constructor-chained", initializer=initializer, **slots)
    return fill("members/constructor", **slots)


def apply_injections(members, type_name, usings):
    injected = []
    for member in members:
        if member.kind == "INJECT":
            parameter_type, name = member.text.rsplit(" ", 1)
            injected.append((parameter_type, parameter_type, name, name))
        elif member.kind == "OPTIONS":
            options_type, name = member.text.rsplit(" ", 1)
            injected.append((options_type, f"IOptions<{options_type}>", name, f"{name}.Value"))
            usings.add("Microsoft.Extensions.Options")
    if not injected:
        return members
    fields = [Member("FIELD", f"private readonly {field_type} _{name}", [], line=0) for field_type, _, name, _ in injected]
    parameters = ", ".join(f"{parameter_type} {name}" for _, parameter_type, name, _ in injected)
    steps = [(0, f"NOTNULL {name}") for _, _, name, _ in injected]
    steps += [(0, f"SET _{name} = {value}") for _, _, name, value in injected]
    others = [m for m in members if m.kind not in ("INJECT", "OPTIONS")]
    constructors = [m for m in others if m.kind == "CTOR" and not m.text.startswith("static ")]
    if len(constructors) > 1:
        raise FormatError("INJECT and OPTIONS need at most one constructor to join")
    if constructors:
        target = constructors[0]
        access, _, rest = target.text.partition("(")
        joined = f"{parameters}, {rest}" if not rest.startswith(")") else f"{parameters}{rest}"
        target.text = f"{access.strip()} ({joined}"
        target.steps = steps + target.steps
    else:
        others.append(Member("CTOR", f"public ({parameters})", [], steps=steps, line=0))
    return fields + others


@dataclass
class TestCase:
    name: str
    steps: list = field(default_factory=list)


@dataclass
class TestSpec:
    subject: str | None = None
    location: tuple | None = None
    cases: list = field(default_factory=list)


def case_name(text, taken):
    text = re.sub(r"\bsubject\.", "", text).replace("==", " is ").replace("!=", " is not ")
    text = re.sub(r"(?<![\w)\]\s])-(?=\d)|(?<=[(,=\s])-(?=\d)", " minus ", text)
    words = re.sub(r"[^A-Za-z0-9]+", "_", text).strip("_")
    name = words[:1].upper() + words[1:] if words[:1].isalpha() else f"Example_{words}"
    base, number = name, 2
    while name in taken:
        name, number = f"{base}_{number}", number + 1
    taken.add(name)
    return name


PLACEHOLDER = re.compile(r"(?<![\w.])_(?!\w)")


def boundaries(condition):
    if condition == "NOT NULL":
        return ["null!"], []
    if condition == "POSITIVE":
        return ["0"], ["1"]
    if condition == "NOT NEGATIVE":
        return ["-1"], ["0"]
    if condition.startswith("AT LEAST "):
        limit = condition[len("AT LEAST "):].strip()
        return [f"({limit}) - 1"], [limit]
    if condition.startswith("AT MOST "):
        limit = condition[len("AT MOST "):].strip()
        return [f"({limit}) + 1"], [limit]
    if condition.startswith("IN ") and ".." in condition:
        low, high = (part.strip() for part in condition[len("IN "):].split("..", 1))
        return [f"({low}) - 1", f"({high}) + 1"], [low, high]
    return None


def limit_case(name, expression, condition, number):
    found = boundaries(condition)
    require(found is not None, number, f"LIMITS needs a range GUARD on its value; the guard is {condition!r}")
    rejected, accepted = found
    exception = "ArgumentNullException" if condition == "NOT NULL" else "ArgumentOutOfRangeException"
    steps = [(number, f"EXPECT {exception} FROM {PLACEHOLDER.sub(value, expression)}") for value in rejected]
    steps += [(number, f"EXPECT await Record.ExceptionAsync(async () => {call}) is null" if call.startswith("await ") else f"EXPECT Record.Exception(() => {call}) is null")
              for call in (PLACEHOLDER.sub(value, expression) for value in accepted)]
    return TestCase(name, steps)


def split_tests(text):
    spec, out, current, taken = TestSpec(), [], None, set()
    guards, limits = {}, []
    for number, raw in enumerate(text.splitlines(), 1):
        line = raw.rstrip()
        if raw.startswith(" ") and line.strip().startswith("GUARD "):
            value, _, condition = line.strip()[len("GUARD "):].partition(" ")
            guards.setdefault(value, condition)
        elif raw.startswith(" ") and line.strip().startswith("NOTNULL "):
            guards.setdefault(line.strip()[len("NOTNULL "):].strip(), "NOT NULL")
        if current is not None and raw.startswith(" ") and line.strip():
            current.steps.append((number, line.strip()))
            out.append("")
            continue
        current = None
        keyword, _, rest = line.partition(" ")
        rest = rest.strip()
        if keyword == "SUBJECT" and rest:
            spec.subject = rest
        elif keyword == "TESTS" and len(rest.split()) == 2:
            spec.location = tuple(rest.split())
        elif keyword == "EXAMPLE" and rest:
            spec.cases.append(TestCase(case_name(rest, taken), [(number, f"EXPECT {rest}")]))
        elif keyword == "THROWS" and len(rest.split(" ", 1)) == 2:
            exception, call = rest.split(" ", 1)
            spec.cases.append(TestCase(case_name(f"{call} throws {exception}", taken), [(number, f"EXPECT {exception} FROM {call}")]))
        elif keyword == "LIMITS" and len(rest.split(" ", 1)) == 2:
            value, expression = rest.split(" ", 1)
            require(PLACEHOLDER.search(expression), number, "LIMITS needs _ where the guarded value goes")
            limits.append((value, expression, number))
        elif keyword == "FACT" and rest:
            require(re.fullmatch(r"[A-Za-z_]\w*", rest), number, "FACT needs a method name")
            taken.add(rest)
            current = TestCase(rest)
            spec.cases.append(current)
        else:
            out.append(raw)
            continue
        out.append("")
    for value, expression, number in limits:
        require(value in guards, number, f"LIMITS {value}: no GUARD on {value} in this type")
        name = case_name(f"{re.sub(r'\\W+', '_', value).strip('_')} limits hold on both sides", taken)
        spec.cases.append(limit_case(name, expression, guards[value], number))
    return "\n".join(out), spec


def top_level_split(text, separator):
    depth, quote = 0, False
    for index in range(len(text) - 1, -1, -1):
        char = text[index]
        if char == '"' and (index == 0 or text[index - 1] != "\\"):
            quote = not quote
        elif not quote:
            depth += {")": 1, "]": 1, "}": 1, "(": -1, "[": -1, "{": -1}.get(char, 0)
        if not quote and depth == 0 and index <= len(text) - len(separator) and text.startswith(separator, index):
            return text[:index].strip(), text[index + len(separator):].strip()
    return None


def parse_expect(rest, number):
    throws = re.match(r"^([A-Z][\w.<>]*) FROM (.+)$", rest)
    if throws:
        exception, call = throws.groups()
        if call.startswith("await "):
            return Term("tests/expect-throws-async", {"type": exception, "call": call[len("await "):]})
        return Term("tests/expect-throws", {"type": exception, "call": call})
    for separator, template in ((" == ", "tests/expect-equal"), (" != ", "tests/expect-not-equal")):
        parts = top_level_split(rest, separator)
        if parts:
            actual, expected = parts
            if template == "tests/expect-equal" and expected in ("null", "true", "false"):
                return Term(f"tests/expect-{expected}", {"actual": actual})
            return Term(template, {"actual": actual, "expected": expected})
    return Term("tests/expect-true", {"actual": rest})


def parse(text):
    text, _ = split_tests(text)
    usings, namespace, type_line, path = [], None, None, None
    members, pending_attributes, extension = [], [], None
    for number, raw in enumerate(text.splitlines(), 1):
        line = raw.rstrip()
        if not line.strip():
            continue
        if "//" in strip_strings(line) or "/*" in strip_strings(line):
            raise FormatError(f"line {number}: comments are not allowed")
        if line[0] == " ":
            owner = (extension.children if extension else members)
            if not owner or owner[-1].kind not in ("CTOR", "METHOD", "PROP"):
                raise FormatError(f"line {number}: a step must follow CTOR, METHOD or a PROP with GET, SET or INIT")
            if line.strip().startswith(".") and owner[-1].steps:
                previous_number, previous = owner[-1].steps[-1]
                owner[-1].steps[-1] = (previous_number, previous + line.strip())
                continue
            owner[-1].steps.append((number, line.strip()))
            continue
        keyword, _, rest = line.partition(" ")
        rest = rest.strip()
        if keyword == "where" and rest:
            owner = (extension.children if extension else members)
            if owner and owner[-1].kind == "METHOD":
                owner[-1].text += f" where {rest}"
            elif type_line and not members:
                type_line = (type_line[0], f"{type_line[1]} where {rest}", type_line[2])
            else:
                raise FormatError(f"line {number}: a where line follows a type or METHOD line")
            continue
        if keyword == "FILE":
            path = rest
        elif keyword == "USING":
            usings.append(rest)
        elif keyword == "NAMESPACE":
            namespace = rest
        elif keyword == "ATTR":
            pending_attributes.append(rest)
        elif keyword in TYPE_KINDS:
            if type_line:
                raise FormatError(f"line {number}: one type per file")
            type_line = (keyword, rest, pending_attributes)
            pending_attributes = []
        elif keyword == "EXTENSION":
            require(type_line and extension is None, number, "EXTENSION belongs inside a static class and cannot nest")
            extension = Member("EXTENSION", rest, [], line=number)
            members.append(extension)
        elif keyword == "END" and not rest and extension is not None:
            extension = None
        elif keyword == "LOGGER" and not rest:
            require(type_line, number, "members must follow the type line")
            members.append(Member("INJECT", "", pending_attributes, line=number))
            pending_attributes = []
        elif keyword in MEMBER_KEYWORDS and rest:
            if not type_line:
                raise FormatError(f"line {number}: members must follow the type line")
            member = Member(keyword, rest, pending_attributes, line=number)
            (extension.children if extension else members).append(member)
            pending_attributes = []
        else:
            raise FormatError(f"line {number}: unknown declaration {line!r}")
    if extension is not None:
        raise FormatError(f"line {extension.line}: EXTENSION has no END")
    if not namespace or not type_line:
        raise FormatError("NAMESPACE and a type line (CLASS, STRUCT, INTERFACE, RECORD, ENUM or DELEGATE) are required")
    return path, usings, namespace, type_line, members


def sort_usings(usings):
    return sorted(set(usings), key=lambda u: (not (u == "System" or u.startswith("System.")), u))


@dataclass
class TypeInfo:
    path: str | None
    usings: list
    namespace: str
    kind: str
    attributes: list
    modifiers: list
    rest: str
    name_part: str
    constraints: list
    type_name: str
    members: list
    context: Context


def read_type(text):
    path, usings, namespace, (kind, declaration, attributes), members = parse(text)
    words = declaration.split()
    modifiers = []
    while words and words[0] in MODIFIERS:
        modifiers.append(words.pop(0))
    rest = " ".join(words)
    name_part, *constraints = re.split(r"\s+where\s+", rest)
    name_match = re.match(r"(?:(?:struct|class) )?([A-Za-z_]\w*)", name_part if kind != "DELEGATE" else rest.split("(")[0].split()[-1])
    type_name = name_match.group(1)
    context = Context(type_name)
    for member in members:
        if member.kind == "INJECT" and not member.text:
            member.text = f"ILogger<{type_name}> logger"
            context.usings.add("Microsoft.Extensions.Logging")
    members = apply_injections(members, type_name, context.usings)
    return TypeInfo(path, usings, namespace, kind, attributes, modifiers, rest, name_part, constraints, type_name,
                    members, context)


def check_injections_used(text):
    production = split_tests(text)[0]
    used = "\n".join(line for line in production.splitlines() if not line.startswith("INJECT "))
    for match in re.finditer(r"^INJECT\s+.*?(\w+)\s*$", production, re.M):
        name = match.group(1)
        if not re.search(rf"\b_{name}\b", used):
            raise FormatError(f"INJECT {name} is never used; use _{name} or remove it")


INTERNAL_FOLDERS = []


def assembly_internal(path, test_class=False):
    return not test_class and any(str(path or "").startswith(folder + "/") for folder in INTERNAL_FOLDERS)


def internal_folders(root):
    root = pathlib.Path(root)
    folders = []
    for project in sorted(root.glob("src/*/*.csproj")):
        text = project.read_text()
        if "Microsoft.NET.Sdk.Web" in text or "<OutputType>Exe</OutputType>" in text:
            folders.append(project.parent.relative_to(root).as_posix())
    location = project_location(root)
    if location:
        folders.append(location[0])
    return folders


def generate(text, project_types=None, test_class=False):
    info = read_type(text)
    path, usings, namespace, kind, attributes = info.path, info.usings, info.namespace, info.kind, info.attributes
    modifiers, rest, name_part, constraints, members, context = (info.modifiers, info.rest, info.name_part,
                                                                  info.constraints, info.members, info.context)
    if assembly_internal(path, test_class):
        modifiers = ["internal" if word == "public" else word for word in modifiers]
    if kind == "DELEGATE":
        require(not members, 0, "a DELEGATE has no members")
        type_text = fill("types/delegate", attributes=attributes_text(attributes),
                         declaration=f"{' '.join(modifiers)} delegate {rest}".strip())
    else:
        values = [m for m in members if m.kind == "VALUE"]
        for i, value in enumerate(values):
            value.separator = "," if i < len(values) - 1 else ""
        groups = []
        for member_kind in MEMBER_ORDER:
            rendered = [render_member(m, context, kind) for m in members if m.kind == member_kind]
            if rendered:
                groups.append("\n".join(rendered) if member_kind in COMPACT else "\n\n".join(rendered))
        if context.log_messages:
            groups.append("\n\n".join(fill("members/log-message", level=level, name=name, template=template,
                                             parameters=parameters)
                                        for name, (level, template, parameters) in context.log_messages.items()))
            if "partial" not in modifiers:
                modifiers = [*modifiers, "partial"]
        slots = dict(attributes=attributes_text(attributes), modifiers=" ".join(modifiers), name=name_part,
                     constraints="\n".join(f"    where {c}" for c in constraints), members="\n\n".join(groups))
        template = "types/record-without-members" if kind == "RECORD" and not members else f"types/{TYPE_KINDS[kind]}"
        type_text = fill(template, **slots)
    found = (context.usings | known_usings(split_tests(text)[0], project_types)) - {namespace}
    using_text = "".join(f"using {u};\n" for u in sort_usings(usings + sorted(found)))
    return path, fill("file/file", usings=using_text, namespace=namespace, type=type_text) + "\n"


def split_files(text):
    files, current = [], []
    for line in text.splitlines():
        if line.startswith("FILE ") and current:
            files.append("\n".join(current))
            current = []
        current.append(line)
    if current:
        files.append("\n".join(current))
    return files


def project_types(root):
    found = {}
    root = pathlib.Path(root)
    if not root.exists():
        return found
    for source in sorted(root.rglob("*.pseudocode")):
        parts = set(source.relative_to(root).parts)
        contract = ".library" in parts and "contracts" in parts
        if parts & {"bin", "obj"} or (".library" in parts and not contract) or (hidden(source, root) and not contract):
            continue
        for part in split_files(source.read_text()):
            try:
                info = read_type(part)
            except FormatError:
                continue
            found.setdefault(info.type_name, set()).add(info.namespace)
    return found


def unambiguous(found):
    return {name: next(iter(spaces)) for name, spaces in found.items() if len(spaces) == 1}


def contract_name(interface):
    stem = interface[1:] if len(interface) > 1 and interface[0] == "I" and interface[1].isupper() else interface
    return f"{stem}Contract"


def bases_of(info):
    depth = 0
    for index, char in enumerate(info.name_part):
        depth += {"(": 1, "<": 1, ")": -1, ">": -1}.get(char, 0)
        if char == ":" and depth == 0:
            return [re.sub(r"<.*$", "", b.strip()) for b in info.name_part[index + 1:].split(",")]
    return []


def contracts_in(parts, location):
    found = {}
    for part in parts:
        info, (_, spec) = read_type(part), split_tests(part)
        if info.kind == "INTERFACE" and spec.cases:
            found[info.type_name] = (contract_name(info.type_name), (spec.location or location or (None, None))[1])
    return found


def case_lines(case, subject_line):
    is_async = any(re.search(r"\bawait\b", step, re.I) for _, step in case.steps)
    name = case.name if not is_async or case.name.endswith("Async") else f"{case.name}Async"
    lines = ["ATTR Fact", f"METHOD public {'async Task' if is_async else 'void'} {name}()"]
    if subject_line and any(re.search(r"\bsubject\b", step) for _, step in case.steps):
        lines.append(f"  LET subject = {subject_line}")
    return lines + [f"  {step}" for _, step in case.steps]


HTTP_LEVEL = re.compile(r"\b(Start\w*Async|WebApplication|HttpClient|TestServer)\b")


def over_http(case):
    return any(HTTP_LEVEL.search(strip_strings(step)) for _, step in case.steps)


def test_sources(text, contracts, location):
    info, (_, spec) = read_type(text), split_tests(text)
    folder, namespace = spec.location or location or (None, None)
    implemented = [b for b in bases_of(info) if b in contracts]
    if not spec.cases and not implemented:
        return []
    if folder is None:
        raise FormatError(f"{info.type_name} has tests; give a TESTS <folder> <namespace> line or a pseudocode.json")
    head = [*(f"USING {u}" for u in info.usings), f"USING {info.namespace}", f"NAMESPACE {namespace}"]
    sources = []
    if spec.cases and info.kind == "INTERFACE":
        name = contract_name(info.type_name)
        lines = [f"FILE {folder}/{name}.cs", *head, f"CLASS public abstract {name}",
                 f"METHOD protected abstract {info.type_name} CreateSubject()"]
        for case in spec.cases:
            lines += case_lines(case, "CreateSubject()")
        sources.append("\n".join(lines))
    elif spec.cases:
        for suffix, cases in (("Tests", [c for c in spec.cases if not over_http(c)]), ("HttpTests", [c for c in spec.cases if over_http(c)])):
            if cases:
                lines = [f"FILE {folder}/{info.type_name}{suffix}.cs", *head, f"CLASS public sealed {info.type_name}{suffix}"]
                for case in cases:
                    lines += case_lines(case, spec.subject)
                sources.append("\n".join(lines))
    for interface in implemented:
        require(spec.subject, 0, f"{info.type_name} implements {interface}, which has contract tests: give it a SUBJECT line")
        contract, contract_namespace = contracts[interface]
        name = f"{info.type_name}{contract}Tests"
        using = [f"USING {contract_namespace}"] if contract_namespace and contract_namespace != namespace else []
        sources.append("\n".join([f"FILE {folder}/{name}.cs", *head, *using, f"CLASS public sealed {name} : {contract}",
                                   f"METHOD protected override {interface} CreateSubject()", f"  RETURN {spec.subject}"]))
    return sources


def generate_all(text, project_types=None, contracts=None, location=None):
    contracts = {**contracts_in([text], location), **(contracts or {})}
    outputs = [generate(text, project_types)]
    for source in test_sources(text, contracts, location):
        outputs.append(generate(source, project_types, test_class=True))
    return outputs


def project_location(root):
    config = pathlib.Path(root) / "pseudocode.json"
    if not config.exists():
        return None
    tests = json.loads(config.read_text()).get("tests", {})
    return (tests["folder"], tests["namespace"]) if "folder" in tests and "namespace" in tests else None


def pseudocode_folder(root):
    config = pathlib.Path(root) / "pseudocode.json"
    return json.loads(config.read_text()).get("pseudocode") if config.exists() else None


def pseudocode_path(root, path):
    root = pathlib.Path(root)
    folder = pseudocode_folder(root)
    path = pathlib.Path(path).with_suffix(".pseudocode")
    return root / folder / path if folder else root / path


def source_path(root, path):
    root = pathlib.Path(root)
    path = pathlib.Path(path)
    folder = pseudocode_folder(root)
    if folder and path.is_relative_to(root / folder):
        return root / path.relative_to(root / folder).with_suffix(".cs")
    return path.with_suffix(".cs")


def project_sources(root):
    root = pathlib.Path(root)
    if not root.exists():
        return []
    return [source for source in sorted(root.rglob("*.pseudocode")) if not hidden(source, root) and not set(source.relative_to(root).parts) & {"bin", "obj"}]


def write_types(root, text):
    return write_all(root, [text])


def write_project(root, errors=None):
    sources = sorted((pathlib.Path(root) / "pseudocode").rglob("*.pseudocode"))
    found = [] if errors is None else errors
    written = write_all(root, [source.read_text() for source in sources], found)
    if errors is not None:
        errors[:] = [(sources[index], error) for index, error in found]
    remove_stale_tests(root, sources, written)


def remove_stale_tests(root, sources, written):
    folder = (project_location(root) or (None, None))[0]
    if folder is None:
        return
    kept = {pathlib.PurePosixPath(path).as_posix() for path in written}
    names = {read_type(part).type_name for source in sources for part in split_files(source.read_text())}
    for name in names:
        for suffix in ("Tests", "HttpTests"):
            path = f"{folder}/{name}{suffix}.cs"
            if path not in kept:
                (pathlib.Path(root) / path).unlink(missing_ok=True)


def write_all(root, texts, errors=None):
    INTERNAL_FOLDERS[:] = internal_folders(root)
    found = project_types(root)
    groups = []
    for index, text in enumerate(texts):
        try:
            parts = split_files(text)
            infos = [read_type(part) for part in parts]
        except FormatError as error:
            if errors is None:
                raise
            errors.append((index, error))
            groups.append([])
            continue
        groups.append(parts)
        for info in infos:
            found.setdefault(info.type_name, set()).add(info.namespace)
    known = unambiguous(found)
    location = project_location(root)
    contracts = contracts_in([piece for s in project_sources(root) for piece in split_files(s.read_text())] + [part for parts in groups for part in parts], location)
    written = []
    for index, parts in enumerate(groups):
        try:
            outputs = [(part, generate_all(part, known, contracts, location)) for part in parts]
            for _, generated in outputs:
                if any(not path for path, _ in generated):
                    raise FormatError("writing under a root needs a FILE line for every type")
            clash_with_other_sources(root, outputs)
        except FormatError as error:
            if errors is None:
                raise
            errors.append((index, error))
            continue
        for part, generated in outputs:
            for index, (path, code) in enumerate(generated):
                target = pathlib.Path(root) / path
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_text(code)
                if index == 0:
                    source = pseudocode_path(root, path)
                    source.parent.mkdir(parents=True, exist_ok=True)
                    source.write_text(part.rstrip() + "\n")
                written.append(path)
    return written


def clash_with_other_sources(root, outputs):
    mine = {generated[0][0] for _, generated in outputs}
    claimed = {path: generated[0][0] for _, generated in outputs for path, _ in generated[1:]}
    if not claimed:
        return
    folder = (project_location(root) or (None, None))[0]
    for source in project_sources(root):
        text = source.read_text()
        first = text.split("\n", 1)[0]
        owner = first[5:].strip() if first.startswith("FILE ") else str(source_path(root, source).relative_to(root))
        if owner in mine or folder is None or not re.search(r"^(FACT|EXAMPLE|THROWS|THEORY) ", text, re.M):
            continue
        for source_text in test_sources(split_files(text)[0], {}, project_location(root)):
            path = source_text.split("\n", 1)[0][len("FILE "):].strip()
            if path in claimed:
                raise FormatError(f"{claimed[path]} and {owner} both write {path}; give one of the types another name")


def project_folders(root):
    return [p.parent for p in root.rglob("*.csproj") if not hidden(p, root)]


def hidden(path, root):
    parts = pathlib.Path(path).relative_to(root).parts[:-1]
    return any(part.startswith(".") for part in parts) or parts[:1] in (("analyzers",), ("codegen",))


def is_excluded(path, root, folders):
    if hidden(path, root):
        return True
    return any(path.is_relative_to(folder / output) for folder in [root, *folders] + list(root.iterdir()) for output in ("bin", "obj"))


def compiled_files(project):
    result = subprocess.run(["dotnet", "msbuild", str(project), "-nologo", "-getItem:Compile"], capture_output=True, text=True)
    if result.returncode != 0:
        return None
    return [pathlib.Path(item["FullPath"]).resolve() for item in json.loads(result.stdout)["Items"]["Compile"]]


def package_root():
    return pathlib.Path(os.environ.get("NUGET_PACKAGES") or pathlib.Path.home() / ".nuget" / "packages").resolve()


def unmapped_sources(root, generated):
    root = pathlib.Path(root).resolve()
    folders = project_folders(root)
    problems = [f"{path}: no pseudocode generates this file" for path in sorted(root.rglob("*.cs"))
                if path not in generated and not is_excluded(path, root, folders)]
    for build_file in sorted(p for pattern in ("*.csproj", "*.props", "*.targets") for p in root.rglob(pattern)):
        if not is_excluded(build_file, root, folders) and re.search(r"<(Target|Import)\b", build_file.read_text()):
            problems.append(f"{build_file}: Target and Import are not allowed; they can add code that no pseudocode generates")
    projects = sorted(p for folder in folders for p in folder.glob("*.csproj"))
    with concurrent.futures.ThreadPoolExecutor(max_workers=max(1, len(projects))) as pool:
        listed = list(pool.map(compiled_files, projects))
    for project, compiled in zip(projects, listed):
        if compiled is None:
            problems.append(f"{project}: its compiled files could not be listed")
            continue
        problems += [f"{project} compiles {path.name}, which no pseudocode generates" for path in compiled
                     if path not in generated and not path.is_relative_to(package_root()) and not path.is_relative_to(project.parent / "obj")]
    return problems


def find_drift(root):
    INTERNAL_FOLDERS[:] = internal_folders(root)
    drift = []
    generated_paths = set()
    known = unambiguous(project_types(root))
    location = project_location(root)
    sources = project_sources(root)
    contracts = contracts_in([piece for s in sources for piece in split_files(s.read_text())], location)
    folder = pseudocode_folder(root)
    for source in sources:
        if folder and not source.is_relative_to(pathlib.Path(root) / folder):
            drift.append(f"{source}: pseudocode outside {folder}/")
            continue
        pieces = split_files(source.read_text())
        targets = [pathlib.Path(root) / read_type(piece).path for piece in pieces]
        if len(pieces) > 1 or targets[0] != source_path(root, source):
            for piece, target in zip(pieces, targets):
                beside = pseudocode_path(root, target.relative_to(root))
                if not beside.exists() or beside.read_text().strip() != piece.strip():
                    drift.append(f"{source}: its {target.name} differs from {beside}; regenerate it or update the plan")
            continue
        generated = generate_all(source.read_text(), known, contracts, location)
        if pathlib.Path(root) / generated[0][0] != source_path(root, source):
            drift.append(f"{source}: FILE {generated[0][0]} is not the .cs it maps to")
            continue
        for path, code in generated:
            target = pathlib.Path(root) / path
            generated_paths.add(target.resolve())
            if not target.exists():
                drift.append(f"{target}: missing")
            elif target.read_text() != code:
                drift.append(f"{target}: differs from what its pseudocode generates")
    return drift + unmapped_sources(root, generated_paths)


def main():
    parser = argparse.ArgumentParser(description="Turn pseudocode into C# files using the templates.")
    parser.add_argument("pseudocode", nargs="?", help="pseudocode file; several types may be given, each starting with FILE")
    parser.add_argument("--root", help="write each type to <root>/<FILE path>, with its pseudocode beside it")
    parser.add_argument("--check", action="store_true", help="fail if any .cs under --root differs from its pseudocode")
    args = parser.parse_args()
    try:
        if args.check:
            drift = find_drift(args.root)
            for line in drift:
                print(f"DRIFT: {line}", file=sys.stderr)
            return 1 if drift else 0
        text = pathlib.Path(args.pseudocode).read_text()
        if args.root:
            write_types(args.root, text)
        else:
            sys.stdout.write("".join(generate(part)[1] for part in split_files(text)))
    except FormatError as error:
        print(f"FORMAT ERROR: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
