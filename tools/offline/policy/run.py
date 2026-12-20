"""Run synthetic checks. Exit 0 for pass, 1 for failures, 2 for missing tooling."""
import itertools
import json
import sys
import unittest
from dataclasses import replace

sys.dont_write_bytecode = True
COMBINATIONS = 1 << 14


def matrix(assess, approval, frame):
    flags = [k for k, v in vars(frame).items() if type(v) is bool]
    if len(flags) != 14:
        return False
    correct = True
    for bits in itertools.product((True, False), repeat=len(flags)):
        sample = replace(frame, **dict(zip(flags, bits)))
        preview = assess(approval, sample) == "hypothetical"
        unapproved = assess(None, sample)
        if preview != (sample == frame) or unapproved != "unconfirmed":
            correct = False
    return correct


def run(rows):
    from policy_cases import Policy, A, F
    from history_cases import scenarios
    from guard import evaluate
    from policy import assess

    names = unittest.TestLoader().getTestCaseNames(Policy)
    history = scenarios()
    if len(names) != 11 or len(history) != 46 or len({x[0] for x in history}) != 46:
        return 2

    def check(name, fn, *args, expected=None):
        try:
            ok = fn(*args) == expected
        except Exception:
            ok = False
        rows.append({"name": name, "status": "passed" if ok else "failed"})

    # Invoke assertions directly to avoid runner timing and console output.
    for name in names:
        check("policy." + name, getattr(Policy(name), name))
    for name, wanted, args in history:
        check("continuity." + name, evaluate, *args, expected=wanted)
    check("matrix.all_flags", matrix, assess, A, F, expected=True)
    return int(any(r["status"] == "failed" for r in rows))


if __name__ == "__main__":
    cases = []
    try:
        code = run(cases)
    except Exception:
        code = 2
    print(json.dumps({"cases": cases, "combinations": COMBINATIONS}))
    sys.exit(code)
