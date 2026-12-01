import json
import pathlib
import sys
import tempfile
import unittest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))

import pseudocode_to_csharp as generator

TYPE = """FILE src/Shop.Api/Cart.cs
NAMESPACE Shop.Api
CLASS public sealed Cart
METHOD public static int Count()
  RETURN 1
EXAMPLE Cart.Count() == 1
"""


class InternalTypes(unittest.TestCase):
    def project(self, folder: pathlib.Path, sdk: str) -> None:
        (folder / "src" / "Shop.Api").mkdir(parents=True)
        (folder / "src" / "Shop.Api" / "Shop.Api.csproj").write_text(f'<Project Sdk="{sdk}" />\n')
        (folder / "tests" / "Shop.Tests").mkdir(parents=True)
        (folder / "pseudocode.json").write_text(json.dumps({"pseudocode": "pseudocode", "tests": {"folder": "tests/Shop.Tests", "namespace": "Shop.Tests"}}))

    def test_an_app_projects_types_are_internal_and_its_generated_test_class_stays_public(self):
        with tempfile.TemporaryDirectory() as folder:
            root = pathlib.Path(folder)
            self.project(root, "Microsoft.NET.Sdk.Web")
            generator.write_types(root, TYPE)
            self.assertIn("internal sealed class Cart", (root / "src/Shop.Api/Cart.cs").read_text())
            self.assertIn("public sealed class CartTests", (root / "tests/Shop.Tests/CartTests.cs").read_text())
            self.assertEqual([], generator.find_drift(root))

    def test_a_class_library_keeps_its_public_types(self):
        with tempfile.TemporaryDirectory() as folder:
            root = pathlib.Path(folder)
            self.project(root, "Microsoft.NET.Sdk")
            generator.write_types(root, TYPE)
            self.assertIn("public sealed class Cart", (root / "src/Shop.Api/Cart.cs").read_text())


if __name__ == "__main__":
    unittest.main()
