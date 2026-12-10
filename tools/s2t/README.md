# 簡轉繁腳本

把 C# 原始碼裡的中文字串（字串常值）由簡體轉成臺灣繁體，識別字與註解不動。

用途：從原作者的倉庫抓新版本後，重新產生繁體版的字串。

```
pip install opencc-python-reimplemented
python tools/s2t/s2t.py .            # 只檢查，列出會變更的檔案數
python tools/s2t/s2t.py . --apply    # 實際寫入
```

- 使用 OpenCC 的 `s2twp` 設定（含臺灣慣用詞）。
- 只轉換字串常值；轉換前後會比對「去掉字串內容後的程式骨架」，不一致的檔案會跳過並列出。
- `bin`、`obj`、`Costura64` 目錄會略過。
- `.resx` 檔不在這支腳本的處理範圍，需另外轉換 `<value>` 內的文字。
