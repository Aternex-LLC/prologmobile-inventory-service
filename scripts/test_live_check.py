import importlib.util
import os
import pathlib
import tempfile
import unittest
from unittest import mock

SPEC = importlib.util.spec_from_file_location("live_check", pathlib.Path(__file__).with_name("live_check.py"))
live_check = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(live_check)


class Settings(unittest.TestCase):
    def test_env_file_fills_only_unset_settings_and_skips_comments(self):
        with tempfile.TemporaryDirectory() as name:
            path = pathlib.Path(name) / ".env"
            path.write_text("# comment\nUpstream__BaseUrl=https://example.test/\nUpstream__ApiKey=from-file\n\nnot a setting\n")
            with mock.patch.dict(os.environ, {"Upstream__ApiKey": "from-environment"}, clear=True):
                live_check.load_env(path)
                self.assertEqual("https://example.test/", os.environ["Upstream__BaseUrl"])
                self.assertEqual("from-environment", os.environ["Upstream__ApiKey"])
                self.assertNotIn("# comment", os.environ)

    def test_a_missing_env_file_changes_nothing(self):
        with tempfile.TemporaryDirectory() as name, mock.patch.dict(os.environ, {}, clear=True):
            live_check.load_env(pathlib.Path(name) / ".env")
            self.assertEqual({}, dict(os.environ))


class Build(unittest.TestCase):
    def test_an_existing_release_build_is_used_without_building(self):
        with tempfile.TemporaryDirectory() as name:
            service = pathlib.Path(name) / "Inventory.Api.dll"
            service.write_text("")
            with mock.patch.object(live_check, "SERVICE", service), mock.patch.object(live_check.subprocess, "run") as run:
                self.assertTrue(live_check.ensure_built())
            run.assert_not_called()

    def test_a_missing_release_build_is_generated_and_built_first(self):
        with tempfile.TemporaryDirectory() as name:
            service = pathlib.Path(name) / "Inventory.Api.dll"
            def build(command, **kwargs):
                if command[0] == "dotnet":
                    service.write_text("")
                return mock.Mock(returncode=0, stdout="", stderr="")
            with mock.patch.object(live_check, "SERVICE", service), mock.patch.object(live_check.subprocess, "run", side_effect=build) as run:
                self.assertTrue(live_check.ensure_built())
            self.assertEqual(["bash", "dotnet"], [call.args[0][0] for call in run.call_args_list])

    def test_a_failed_build_stops_the_check(self):
        with tempfile.TemporaryDirectory() as name:
            with mock.patch.object(live_check, "SERVICE", pathlib.Path(name) / "missing.dll"), \
                    mock.patch.object(live_check.subprocess, "run", return_value=mock.Mock(returncode=1, stdout="error CS0103", stderr="")), \
                    mock.patch("builtins.print"):
                self.assertFalse(live_check.ensure_built())


if __name__ == "__main__":
    unittest.main()
