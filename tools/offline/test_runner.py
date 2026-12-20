"""Synthetic checks for result classification. No game, .NET or network required."""
import json
from pathlib import Path
import tempfile
import unittest
from xml.etree import ElementTree as ET

from acceptance import parse_trx, parse_suite, verdict, fingerprint, write_text, verify_saved
from report import render


def sample(outcomes=('Passed', 'Passed')):
    root = ET.Element('TestRun', xmlns='http://microsoft.com/schemas/VisualStudio/TeamTest/2010')
    defs = ET.SubElement(root, 'TestDefinitions')
    results = ET.SubElement(root, 'Results')
    failures = outcomes.count('Failed')
    summary = ET.SubElement(root, 'ResultSummary', outcome='Failed' if failures else 'Completed')
    ET.SubElement(summary, 'Counters', total=str(len(outcomes)), executed=str(len(outcomes)),
                  passed=str(outcomes.count('Passed')), failed=str(failures), notExecuted='0')
    for i, outcome in enumerate(outcomes):
        label = f'Test.{i}'
        test = ET.SubElement(defs, 'UnitTest', id=str(i), name=label)
        ET.SubElement(test, 'Execution', id=f'e{i}')
        ET.SubElement(test, 'TestMethod', name='Test', className='Sample')
        ET.SubElement(results, 'UnitTestResult', testId=str(i), testName=label, executionId=f'e{i}', outcome=outcome)
    return ET.tostring(root)


class RunnerTests(unittest.TestCase):
    def test_trx_pass_and_real_failure(self):
        self.assertEqual(len(parse_trx(sample(), 0)), 2)
        self.assertEqual(parse_trx(sample(('Passed', 'Failed')), 1)[1]['status'], 'failed')

    def test_reject_empty_partial_stale_or_duplicate_results(self):
        good = sample()
        for data, code in [(sample(()), 0), (good, 1), (sample(('Failed',)), 0),
                           (sample(('NotExecuted',)), 0), (good[:-10], 0),
                           (good.replace(b'testId="1"', b'testId="0"'), 0),
                           (good.replace(b'executionId="e1"', b'executionId="e0"'), 0),
                           (good.replace(b'total="2"', b'total="9"'), 0),
                           (good.replace(b'Completed', b'Aborted'), 0)]:
            with self.subTest(data=data[-160:], code=code):
                with self.assertRaises(ValueError):
                    parse_trx(data, code)

    def test_extra_suite_rejects_duplicate_or_missing_checks(self):
        item = {'name':'one', 'status':'passed'}
        for rows in ([], [item, item], [item, {'name':'two','status':'skipped'}]):
            with self.assertRaises(ValueError):
                parse_suite(json.dumps({'cases':rows}), 0, 2)

    def test_exit_code_reflects_all_stages(self):
        data = json.dumps({'cases':[{'name':'sample','status':'failed'}]})
        failed = parse_suite(data, 1, 1)
        self.assertEqual(verdict([{'cases':failed}], []), 1)
        self.assertEqual(verdict([{'cases':failed}], ['aborted']), 2)
        self.assertEqual(verdict([], []), 2)
        with self.assertRaises(ValueError):
            parse_suite(data, 0, 1)

    def test_source_change_invalidates_result_and_generated_files_are_ignored(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            src = root/'Simulant.Tests'
            src.mkdir()
            f = src/'test.cs'
            f.write_text('original')
            before = fingerprint(root)
            (src/'obj').mkdir()
            (src/'obj'/'junk.cs').write_text('generated')
            self.assertEqual(fingerprint(root), before)
            f.write_text('changed')
            self.assertNotEqual(fingerprint(root), before)

    def test_render_escapes_names_errors_and_rejects_mismatched_summary(self):
        data = dict(run='sample', started='test', elapsed=1, source='1'*64, code=2,
                    issues=['<img onerror=x>'], suites=[dict(title='suite', seconds=1,
                    cases=[dict(name='<script>alert(1)</script>', status='failed')])])
        doc = render(data)
        self.assertNotIn('<script>alert', doc)
        self.assertNotIn('<img onerror', doc)
        self.assertIn('未完成', doc)
        with tempfile.TemporaryDirectory() as tmp:
            dest=Path(tmp)
            data['code']=0
            write_text(dest/'result.json', json.dumps(data))
            write_text(dest/'index.html', doc)
            with self.assertRaises(ValueError):
                verify_saved(dest, data['source'])


if __name__ == '__main__':
    unittest.main()
