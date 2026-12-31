import copy
import json
import tempfile
import unittest
from pathlib import Path

from check_coverage import coverage, evaluate, unique_object


class CoverageTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.project = self.root / "src/Wzc.Sample"
        self.project.mkdir(parents=True)
        (self.project / "Wzc.Sample.csproj").touch()
        self.source = self.project / "Example.cs"
        self.source.touch()
        self.method = {
            "Lines": {str(line): 1 for line in range(1, 21)},
            "Branches": [
                {"Line": i + 1, "Offset": 1, "EndOffset": 2, "Path": 0, "Ordinal": i, "Hits": 1}
                for i in range(20)
            ],
        }
        self.report = {"Wzc.Sample.dll": {str(self.source): {"Example": {"Run": self.method}}}}

    def test_passes_at_threshold(self):
        self.method["Lines"]["1"] = 0
        self.method["Branches"][0]["Hits"] = 0
        values = coverage(self.root, self.report)
        self.assertEqual(values["aggregate"], (19, 20, 19, 20))
        self.assertTrue(evaluate(values))

    def test_rejects_low_lines_or_branches(self):
        for dimension in ("Lines", "Branches"):
            with self.subTest(dimension=dimension):
                report = copy.deepcopy(self.report)
                method = report["Wzc.Sample.dll"][str(self.source)]["Example"]["Run"]
                if dimension == "Lines":
                    method["Lines"]["1"] = method["Lines"]["2"] = 0
                else:
                    method["Branches"][0]["Hits"] = method["Branches"][1]["Hits"] = 0
                self.assertFalse(evaluate(coverage(self.root, report)))

    def test_rejects_missing_or_unexpected_module(self):
        for report in ({}, {"Unknown.dll": self.report["Wzc.Sample.dll"]}):
            with self.assertRaises(ValueError):
                coverage(self.root, report)

    def test_rejects_missing_source(self):
        (self.project / "Unmeasured.cs").touch()
        with self.assertRaises(ValueError):
            coverage(self.root, self.report)

    def test_rejects_empty_denominator(self):
        self.method["Branches"] = []
        with self.assertRaises(ValueError):
            coverage(self.root, self.report)

    def test_rejects_malformed_and_duplicate_counts(self):
        self.method["Lines"]["1"] = -1
        with self.assertRaises(ValueError):
            coverage(self.root, self.report)
        with self.assertRaises(ValueError):
            json.loads('{"a":1,"a":2}', object_pairs_hook=unique_object)

    def test_rejects_duplicate_branch(self):
        self.method["Branches"].append(self.method["Branches"][0])
        with self.assertRaises(ValueError):
            coverage(self.root, self.report)

    def test_rejects_component_even_when_aggregate_passes(self):
        values = {"A": (10, 20, 20, 20), "B": (980, 980, 980, 980),
                  "aggregate": (990, 1000, 1000, 1000)}
        self.assertFalse(evaluate(values))


if __name__ == "__main__":
    unittest.main()

