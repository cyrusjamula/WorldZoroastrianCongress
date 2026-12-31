"""Fail-closed verifier for the fresh Coverlet JSON report of the checked-out source."""
import argparse
import json
import sys
from pathlib import Path

FLOOR = 95


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        require(key not in result, "Duplicate JSON key")
        result[key] = value
    return result


def coverage(root, report):
    root = root.resolve()
    projects = {}
    for project in (root / "src").rglob("*.csproj"):
        key = project.stem + ".dll"
        require(key not in projects, "Duplicate source assembly")
        # Production source is every checked-in C# file under the project; no blanket exclusions.
        sources = {
            file.resolve()
            for file in project.parent.rglob("*.cs")
            if not {"bin", "obj"}.intersection(file.relative_to(project.parent).parts)
        }
        require(sources, f"No production source in {key}")
        projects[key] = sources
    require(projects, "No source projects")
    require(isinstance(report, dict) and set(report) == set(projects),
            "Missing or unexpected coverage modules")

    results = {}
    for assembly, documents in report.items():
        require(isinstance(documents, dict) and documents, f"No documents: {assembly}")
        reported = set()
        lines = {}
        branches = {}
        for filename, classes in documents.items():
            path = (root / filename).resolve()
            require(path in projects[assembly] and path not in reported,
                    f"Unexpected or duplicate source: {assembly}")
            reported.add(path)
            require(isinstance(classes, dict) and classes, "Empty class inventory")
            for class_name, methods in classes.items():
                require(isinstance(methods, dict) and methods, "Empty method inventory")
                for method_name, method in methods.items():
                    require(isinstance(method, dict), "Invalid method")
                    method_lines = method.get("Lines")
                    method_branches = method.get("Branches")
                    require(isinstance(method_lines, dict) and isinstance(method_branches, list),
                            "Invalid coverage shape")
                    for number, hits in method_lines.items():
                        require(number.isascii() and number.isdecimal() and int(number) > 0
                                and type(hits) is int and hits >= 0, "Invalid line")
                        key = (path, int(number))
                        lines[key] = max(lines.get(key, 0), hits)
                    for branch in method_branches:
                        require(isinstance(branch, dict), "Invalid branch")
                        fields = [branch.get(field) for field in
                                  ("Line", "Offset", "EndOffset", "Path", "Ordinal", "Hits")]
                        require(all(type(value) is int and value >= 0 for value in fields)
                                and fields[0] > 0, "Invalid branch")
                        key = (path, class_name, method_name, *fields[:-1])
                        require(key not in branches, "Duplicate branch")
                        branches[key] = fields[-1]
        require(reported == projects[assembly], f"Missing source files: {assembly}")
        require(lines and branches, f"Missing line/branch denominator: {assembly}")
        results[assembly] = (sum(hits > 0 for hits in lines.values()), len(lines),
                             sum(hits > 0 for hits in branches.values()), len(branches))
    results["aggregate"] = tuple(map(sum, zip(*results.values())))
    return results


def evaluate(results):
    passed = True
    for name, (covered_lines, total_lines, covered_branches, total_branches) in results.items():
        print(f"{name}: lines {covered_lines}/{total_lines} ({100*covered_lines/total_lines:.2f}%); "
              f"branches {covered_branches}/{total_branches} ({100*covered_branches/total_branches:.2f}%)")
        passed &= (covered_lines * 100 >= FLOOR * total_lines and
                   covered_branches * 100 >= FLOOR * total_branches)
    return passed


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("report", type=Path)
    parser.add_argument("--root", type=Path, default=Path.cwd())
    args = parser.parse_args()
    try:
        report = json.loads(args.report.read_text(encoding="utf-8"), object_pairs_hook=unique_object)
        return 0 if evaluate(coverage(args.root, report)) else 1
    except (OSError, ValueError, TypeError, AttributeError) as error:
        print(f"Coverage rejected: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())

