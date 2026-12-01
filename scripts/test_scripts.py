import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parents[1]


class CoverageGateTests(unittest.TestCase):
    def setUp(self):
        scratch = tempfile.TemporaryDirectory()
        self.addCleanup(scratch.cleanup)
        self.directory = Path(scratch.name)

    def report(self, package="Inventory.Api", hits="1", condition=None):
        root = ElementTree.Element("coverage")
        package_node = ElementTree.SubElement(root, "package", name=package)
        cls = ElementTree.SubElement(package_node, "class", filename="Program.cs")
        lines = ElementTree.SubElement(cls, "lines")
        line = ElementTree.SubElement(lines, "line", hits=hits)
        if condition is not None:
            line.set("condition-coverage", condition)
        folder = self.directory / "result"
        folder.mkdir()
        ElementTree.ElementTree(root).write(folder / "coverage.cobertura.xml")

    def run_gate(self, expected_code, expected_output, *options):
        result = subprocess.run(
            [sys.executable, ROOT / "scripts/coverage_gate.py", self.directory, *options],
            capture_output=True, text=True,
        )
        self.assertEqual(result.returncode, expected_code, result.stdout + result.stderr)
        self.assertIn(expected_output, result.stdout)

    def test_pass(self):
        self.report()
        self.run_gate(0, "COVERAGE GATE PASSED")

    def test_missed_line(self):
        self.report(hits="0")
        self.run_gate(1, "lines 0/1")

    def test_missed_branch(self):
        self.report(condition="50% (1/2)")
        self.run_gate(1, "branches 1/2")

    def test_missing_package(self):
        self.report(package="Missing")
        self.run_gate(1, "missing:")

    def test_only_the_changed_files_are_gated_on_a_pull_request(self):
        self.report(hits="0")
        self.run_gate(1, "COVERAGE GATE FAILED", "--files=src/Inventory.Api/Program.cs")
        self.run_gate(0, "lines 0/0", "--files=src/Inventory.Api/Other.cs")

    def test_no_report(self):
        self.run_gate(1, "no coverage report")


class AffectedTests(unittest.TestCase):
    def scope(self, files, tests=None):
        sys.path.insert(0, str(ROOT / "scripts"))
        import affected
        return affected.scope(files, tests or {})

    def test_docs_only_needs_no_tests(self):
        self.assertEqual("none", self.scope(["README.md", "docs/a.md"])["mode"])

    def test_a_changed_type_runs_the_tests_that_name_it_and_gates_its_coverage(self):
        result = self.scope(["pseudocode/src/Inventory.Api/Cart.pseudocode", "src/Inventory.Api/Cart.cs"],
                            {"tests/Inventory.Tests/CartTests.cs": "new Cart()", "tests/Inventory.Tests/OrderTests.cs": "new Order()", "tests/Inventory.Tests/Checkout.cs": "Cart.Total"})
        self.assertEqual("diff", result["mode"])
        self.assertEqual("FullyQualifiedName~.CartTests|FullyQualifiedName~.Checkout", result["filter"])
        self.assertEqual("src/Inventory.Api/Cart.cs", result["files"])

    def test_anything_outside_code_and_tests_runs_everything(self):
        for path in ("Directory.Build.props", "src/Inventory.Api/Inventory.Api.csproj", "codegen/pseudocode_to_csharp.py", ".github/workflows/ci.yml"):
            self.assertEqual("full", self.scope([path, "src/Inventory.Api/Cart.cs"])["mode"], path)

    def test_code_no_test_names_runs_everything(self):
        self.assertEqual("full", self.scope(["src/Inventory.Api/Cart.cs"], {"tests/Inventory.Tests/OrderTests.cs": "new Order()"})["mode"])


class ClientLeakCheckTests(unittest.TestCase):
    def setUp(self):
        scratch = tempfile.TemporaryDirectory()
        self.addCleanup(scratch.cleanup)
        self.directory = Path(scratch.name)
        scripts = self.directory / "scripts"
        scripts.mkdir()
        shutil.copy(ROOT / "scripts/client-leak-terms.txt", scripts)
        subprocess.run(["git", "init", "-q"], cwd=self.directory, check=True)

    def run_check(self, path, contents, expected_code):
        file = self.directory / path
        file.parent.mkdir(parents=True, exist_ok=True)
        file.write_text(contents, encoding="utf-8")
        subprocess.run(["git", "add", "-A"], cwd=self.directory, check=True)
        result = subprocess.run(
            [sys.executable, ROOT / "scripts/client_leak_check.py"],
            cwd=self.directory, capture_output=True, text=True,
        )
        self.assertEqual(result.returncode, expected_code, result.stdout + result.stderr)
        status = "FAILED" if expected_code else "PASSED"
        self.assertIn(f"CLIENT LEAK CHECK {status}", result.stdout)
        return result.stdout

    def test_clean_repo(self):
        self.run_check("notes.txt", "Release checklist\n", 0)

    def test_term(self):
        term = "Previous" + " Build"
        output = self.run_check("notes.txt", f"Release checklist\n{term}\n", 1)
        self.assertIn("notes.txt:2:", output)

    def test_todo_path(self):
        output = self.run_check("todo/notes.txt", "Release checklist\n", 1)
        self.assertIn("todo/notes.txt:0:", output)

    def test_binary_file_is_not_read_as_text(self):
        term = "8" + "hr"
        (self.directory / "report.pdf").write_bytes(b"%PDF\0" + term.encode())
        self.run_check("notes.txt", "Release checklist\n", 0)

    def test_todo_file(self):
        output = self.run_check("notes.todo", "Release checklist\n", 1)
        self.assertIn("notes.todo:0:", output)


class AuditGate(unittest.TestCase):
    def test_the_audit_fails_when_the_listing_fails_or_finds_a_vulnerable_package(self):
        scripts = Path(__file__).resolve().parent
        (ROOT / ".localdev").mkdir(exist_ok=True)
        for listing, code, expected in (("echo 'restore failed' >&2", 1, 1),
                                        ("echo \"Project 'Api' has the following vulnerable packages\"", 0, 1),
                                        ("echo 'The given project has no vulnerable packages'", 0, 0)):
            with tempfile.TemporaryDirectory(dir=ROOT / ".localdev") as folder:
                stub = Path(folder) / "bin"
                stub.mkdir()
                (stub / "dotnet").write_text(f"#!/usr/bin/env bash\n{listing}\nexit {code}\n")
                (stub / "dotnet").chmod(0o755)
                env = {"PATH": f"{stub}:/usr/bin:/bin", "HOME": folder}
                result = subprocess.run(["bash", str(scripts / "ci_audit.sh")], cwd=folder, env=env, capture_output=True, text=True)
                self.assertEqual(expected, result.returncode, listing)


class BackgroundChecks(unittest.TestCase):
    def test_a_background_check_reports_its_own_exit_code_and_output(self):
        scripts = Path(__file__).resolve().parent
        with tempfile.TemporaryDirectory() as folder:
            for name, code in (("failing", 7), ("passing", 0)):
                subprocess.run(["bash", str(scripts / "ci_background.sh"), name, "python3", "-c", f"print('{name} ran'); raise SystemExit({code})"], cwd=folder, check=True)
            for name, code in (("failing", 7), ("passing", 0)):
                waited = subprocess.run(["bash", str(scripts / "ci_wait.sh"), name], cwd=folder, capture_output=True, text=True)
                self.assertEqual(code, waited.returncode)
                self.assertIn(f"{name} ran", waited.stdout)
