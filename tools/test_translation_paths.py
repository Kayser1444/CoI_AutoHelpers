"""Regression tests for mixed native/legacy translation file naming."""
import contextlib
import importlib.util
import io
import json
from pathlib import Path
import tempfile
import unittest

spec = importlib.util.spec_from_file_location('translate', Path(__file__).with_name('translate.py'))
translate = importlib.util.module_from_spec(spec)
spec.loader.exec_module(translate)


class TranslationPaths(unittest.TestCase):
    def test_native_work_order_apply_and_sync(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            (root / 'src').mkdir()
            (root / 'src/Example.Localization.cs').write_text(
                'Loc.Str("ExampleMod.Message", "Message", "Context");', encoding='utf-8')
            directory = root / 'translations'
            directory.mkdir()
            for name, value in [('en.json', 'Message'), ('pt_BR.json', 'Mensagem'), ('zh_Hans.json', '消息')]:
                (directory / name).write_text(json.dumps([['ExampleMod.Message', value]]), encoding='utf-8')
            self.assertEqual(translate.translation_path(directory, 'pt').name, 'pt_BR.json')
            self.assertEqual(translate.translation_path(directory, 'zh').name, 'zh_Hans.json')
            (directory / 'source.json').write_text('{"metadata":{}}', encoding='utf-8')
            (directory / 'template.json').write_text('[]', encoding='utf-8')
            work = root / 'work-order.json'
            work.write_text(json.dumps({'keys': {'ExampleMod.Message': {'pt': 'Atualizada'}}}), encoding='utf-8')
            with contextlib.redirect_stdout(io.StringIO()):
                translate.cmd_apply(root, work)
                translate.cmd_sync(root)
                translate.cmd_extract(root, root / 'pending.json')
                translate.cmd_status(root)
            self.assertEqual(translate.load_translation_json(directory / 'pt_BR.json')[0][1], 'Atualizada')
            self.assertEqual(translate.load_translation_json(directory / 'zh_Hans.json')[0][1], '消息')
            pending = json.loads((root / 'pending.json').read_text(encoding='utf-8'))
            self.assertNotIn('pt', pending.get('keys', {}).get('ExampleMod.Message', {}))
            self.assertNotIn('zh', pending.get('keys', {}).get('ExampleMod.Message', {}))
            self.assertFalse((directory / 'pt.json').exists())
            self.assertFalse((directory / 'zh.json').exists())
            self.assertEqual(json.loads((directory / 'source.json').read_text()), {'metadata': {}})
            self.assertEqual((directory / 'template.json').read_text(), '[]')

    def test_unicode_source_extraction_and_sync(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            (root / 'src').mkdir()
            source = root / 'src/Example.Localization.cs'
            source.write_text(r'Loc.Str("ExampleMod.Symbols", "UTF-8: å; escapes: \u221e \u21ba \u2013 \u2014 \U0001f332", "Context");', encoding='utf-8')
            directory = root / 'translations'
            directory.mkdir()
            (directory / 'en.json').write_text('[]', encoding='utf-8')
            with contextlib.redirect_stdout(io.StringIO()):
                translate.cmd_sync(root)
            self.assertEqual(translate.load_translation_json(directory / 'en.json')[0][1],
                             "UTF-8: å; escapes: ∞ ↺ – — 🌲")

    def test_legacy_files_and_ambiguity(self):
        with tempfile.TemporaryDirectory() as temp:
            directory = Path(temp)
            for lang, native in [('pt', 'pt_BR.json'), ('zh', 'zh_Hans.json')]:
                legacy = directory / f'{lang}.json'
                legacy.write_text('[]', encoding='utf-8')
                self.assertEqual(translate.translation_path(directory, lang), legacy)
                (directory / native).write_text('[]', encoding='utf-8')
                with self.assertRaisesRegex(ValueError, 'Ambiguous locale'):
                    translate.translation_path(directory, lang)


if __name__ == '__main__':
    unittest.main()
