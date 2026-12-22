import { useEffect, useMemo, useState } from 'react';
import { BookOpen, Check, Copy, Download, ExternalLink, FileText, Printer, Search, Sparkles } from 'lucide-react';

interface HelpDetailSection {
  heading: string;
  body: string;
}

interface HelpTopic {
  id: string;
  numberLabel: string;
  title: string;
  shortTitle: string;
  keywords: string;
  quickSummary: string;
  quickSteps: string[];
  quickTips: string[];
  detailedSections: HelpDetailSection[];
}

interface ManualResponse {
  version: string;
  credits: {
    creator: string;
    developer: string;
    contactHandle: string;
    contactUrl: string;
    updateRepo: string;
  };
  topics: HelpTopic[];
}

type ViewMode = 'quick' | 'detail' | 'all';

function escapeHtml(text: string): string {
  return text
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function buildPrintableHtml(manual: ManualResponse): string {
  const tocItems = manual.topics
    .map(
      (t) =>
        `<li><a href="#${escapeHtml(t.id)}">${escapeHtml(
          t.numberLabel ? `${t.numberLabel} ${t.shortTitle}` : t.shortTitle
        )}</a></li>`
    )
    .join('\n');

  const chapters = manual.topics
    .map((t) => {
      const steps =
        t.quickSteps.length > 0
          ? `<ol>${t.quickSteps.map((s) => `<li>${escapeHtml(s)}</li>`).join('')}</ol>`
          : '';
      const tips =
        t.quickTips.length > 0
          ? `<div class="tips">${t.quickTips.map((tip) => `<div>・${escapeHtml(tip)}</div>`).join('')}</div>`
          : '';
      const details = t.detailedSections
        .map(
          (sec) =>
            `<div class="detail-block"><h3>${escapeHtml(sec.heading)}</h3><p>${escapeHtml(sec.body)}</p></div>`
        )
        .join('');
      return `
        <section class="chapter" id="${escapeHtml(t.id)}">
          <h2>${escapeHtml(t.numberLabel ? `${t.numberLabel} ${t.title}` : t.title)}</h2>
          <div class="quick-box">
            <h3>簡易ヘルプ（要点・すぐわかる手順）</h3>
            <p>${escapeHtml(t.quickSummary)}</p>
            ${steps}
            ${tips}
          </div>
          ${details}
        </section>`;
    })
    .join('\n');

  return `<!DOCTYPE html>
<html lang="ja">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>PhotoTools 完全マニュアル説明書 (v${escapeHtml(manual.version)})</title>
<style>
  body { margin:0; font-family:'Yu Gothic UI','Meiryo',sans-serif; background:#f8fafc; color:#0f172a; line-height:1.75; }
  .topbar { background:#1e293b; color:#fff; padding:18px 28px; display:flex; justify-content:space-between; flex-wrap:wrap; gap:12px; }
  .topbar h1 { margin:0; font-size:20px; }
  .topbar .meta { font-size:13px; color:#cbd5e1; }
  .layout { display:grid; grid-template-columns:260px 1fr; max-width:1280px; margin:0 auto; }
  nav { background:#fff; border-right:1px solid #e2e8f0; padding:18px 14px; }
  nav ul { list-style:none; margin:0; padding:0; }
  nav a { display:block; padding:6px 8px; color:#0f172a; text-decoration:none; font-size:13px; border-radius:4px; }
  nav a:hover { background:#eff6ff; color:#1d4ed8; }
  main { padding:24px 32px 60px; }
  section.chapter { background:#fff; border:1px solid #e2e8f0; border-radius:8px; padding:22px 26px; margin-bottom:20px; }
  section.chapter h2 { margin:0 0 12px; font-size:19px; border-bottom:2px solid #1d4ed8; padding-bottom:6px; }
  .quick-box { background:#eff6ff; border-left:4px solid #1d4ed8; padding:14px 18px; border-radius:6px; margin:12px 0 18px; }
  .quick-box h3 { margin:0 0 6px; font-size:15px; color:#1e40af; }
  .quick-box ol { margin:6px 0 8px 20px; padding:0; }
  .tips { font-size:13px; color:#334155; margin-top:6px; }
  .detail-block { margin-top:14px; }
  .detail-block h3 { margin:0 0 6px; font-size:15px; color:#1e293b; }
  .detail-block p { margin:0; white-space:pre-line; font-size:14px; }
  @media print { nav { display:none; } .layout { display:block; } }
</style>
</head>
<body>
<div class="topbar">
  <h1>PhotoTools 簡易ガイド ＆ 詳細マニュアル説明書</h1>
  <div class="meta">Version ${escapeHtml(manual.version)} ｜ 考案: ${escapeHtml(manual.credits.creator)} ｜ 開発: ${escapeHtml(manual.credits.developer)} ｜ お問合せ: ${escapeHtml(manual.credits.contactHandle)}</div>
</div>
<div class="layout">
  <nav><ul>${tocItems}</ul></nav>
  <main>${chapters}</main>
</div>
</body>
</html>`;
}

export default function ManualViewerTab() {
  const [manual, setManual] = useState<ManualResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [query, setQuery] = useState('');
  const [selectedId, setSelectedId] = useState('overview');
  const [viewMode, setViewMode] = useState<ViewMode>('quick');
  const [copiedHandle, setCopiedHandle] = useState(false);

  useEffect(() => {
    let active = true;
    const load = async () => {
      try {
        setLoading(true);
        const res = await fetch('/api/manual');
        if (!res.ok) throw new Error(`説明書の読み込みに失敗しました (${res.status})`);
        const data = (await res.json()) as ManualResponse;
        if (!active) return;
        setManual(data);
        if (data.topics.length > 0) {
          setSelectedId(data.topics[0].id);
        }
      } catch (err) {
        if (!active) return;
        setError(err instanceof Error ? err.message : '説明書の読み込みに失敗しました。');
      } finally {
        if (active) setLoading(false);
      }
    };
    load();
    return () => {
      active = false;
    };
  }, []);

  const filteredTopics = useMemo(() => {
    if (!manual) return [];
    const tokens = query
      .trim()
      .toLowerCase()
      .split(/[\s\u3000]+/)
      .filter(Boolean);
    if (tokens.length === 0) return manual.topics;

    return manual.topics.filter((t) => {
      const hay = [
        t.title,
        t.shortTitle,
        t.keywords,
        t.quickSummary,
        ...t.quickSteps,
        ...t.quickTips,
        ...t.detailedSections.flatMap((s) => [s.heading, s.body]),
      ]
        .join('\n')
        .toLowerCase();
      return tokens.every((tk) => hay.includes(tk));
    });
  }, [manual, query]);

  const activeTopic = useMemo(() => {
    if (filteredTopics.length === 0) return null;
    return filteredTopics.find((t) => t.id === selectedId) ?? filteredTopics[0];
  }, [filteredTopics, selectedId]);

  const handleDownloadHtml = () => {
    if (!manual) return;
    const html = buildPrintableHtml(manual);
    const blob = new Blob([html], { type: 'text/html;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `PhotoTools_Manual_v${manual.version}.html`;
    document.body.appendChild(a);
    a.click();
    window.setTimeout(() => {
      a.remove();
      URL.revokeObjectURL(url);
    }, 30000);
  };

  const handleCopyHandle = async () => {
    if (!manual) return;
    try {
      await navigator.clipboard.writeText(manual.credits.contactHandle);
      setCopiedHandle(true);
      window.setTimeout(() => setCopiedHandle(false), 2000);
    } catch {
      // ignore
    }
  };

  if (loading) {
    return (
      <div className="bg-white border border-slate-200 p-6 text-sm text-slate-600">
        説明書を読み込んでいます...
      </div>
    );
  }

  if (error || !manual) {
    return (
      <div className="bg-red-50 border border-red-200 p-4 text-sm text-red-800">
        {error ?? '説明書データを取得できませんでした。'}
      </div>
    );
  }

  return (
    <div className="space-y-4">
      <div className="bg-slate-900 text-white px-5 py-4 flex flex-wrap items-center justify-between gap-4">
        <div>
          <div className="flex items-center gap-2">
            <BookOpen className="w-5 h-5 text-sky-400" />
            <h1 className="text-base font-bold">
              PhotoTools 簡易ヘルプ ＆ 詳細マニュアル説明書 (v{manual.version})
            </h1>
          </div>
          <p className="text-xs text-slate-300 mt-1">
            Windows版アプリ内蔵の「ヘルプセンター（F1 / ? ヘルプ）」と同じ全{manual.topics.length}章の内容をここからそのまま閲覧・検索・HTML保存できます。
          </p>
        </div>

        <div className="flex items-center gap-2 flex-wrap">
          <button
            type="button"
            onClick={handleDownloadHtml}
            className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-semibold bg-teal-600 hover:bg-teal-500 text-white transition-colors"
          >
            <Download className="w-3.5 h-3.5" />
            <span>HTML説明書を保存</span>
          </button>
          <button
            type="button"
            onClick={() => window.print()}
            className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-semibold bg-slate-700 hover:bg-slate-600 text-white transition-colors"
          >
            <Printer className="w-3.5 h-3.5" />
            <span>印刷</span>
          </button>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4 items-start">
        <aside className="lg:col-span-4 xl:col-span-3 bg-white border border-slate-200 p-3 space-y-3 lg:sticky lg:top-16">
          <div className="relative">
            <Search className="w-4 h-4 text-slate-400 absolute left-2.5 top-2.5" />
            <input
              type="text"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="キーワード検索（例: MEGA, タイル, GitHub）"
              className="w-full pl-8 pr-3 py-1.5 text-xs border border-slate-300 focus:outline-none focus:border-blue-600"
            />
          </div>

          <div className="text-[11px] font-semibold text-slate-500 px-1">
            目次（{filteredTopics.length} / {manual.topics.length} 章）
          </div>

          <ul className="space-y-1 max-h-[520px] overflow-y-auto pr-1">
            {filteredTopics.map((topic) => {
              const isCurrent = activeTopic?.id === topic.id && viewMode !== 'all';
              return (
                <li key={topic.id}>
                  <button
                    type="button"
                    onClick={() => {
                      setSelectedId(topic.id);
                      if (viewMode === 'all') setViewMode('detail');
                    }}
                    className={`w-full text-left px-2.5 py-2 text-xs transition-colors border-l-2 ${
                      isCurrent
                        ? 'bg-blue-50 border-blue-600 text-blue-900 font-bold'
                        : 'border-transparent text-slate-700 hover:bg-slate-50 hover:text-slate-950'
                    }`}
                  >
                    <span className="mr-1.5 text-slate-500">{topic.numberLabel}</span>
                    <span>{topic.shortTitle}</span>
                  </button>
                </li>
              );
            })}
            {filteredTopics.length === 0 && (
              <li className="text-xs text-slate-500 px-2 py-4 text-center">
                一致する章が見つかりませんでした。
              </li>
            )}
          </ul>

          <div className="border-t border-slate-200 pt-3 text-[11px] text-slate-600 space-y-1.5">
            <div className="font-bold text-slate-800">クレジット・お問合せ</div>
            <div>考案：{manual.credits.creator}</div>
            <div>開発：{manual.credits.developer}</div>
            <div className="flex items-center gap-1.5 flex-wrap">
              <span>お問合せ：</span>
              <a
                href={manual.credits.contactUrl}
                target="_blank"
                rel="noopener noreferrer"
                className="inline-flex items-center gap-1 text-blue-700 hover:underline font-semibold"
              >
                {manual.credits.contactHandle}
                <ExternalLink className="w-3 h-3" />
              </a>
              <button
                type="button"
                onClick={handleCopyHandle}
                className="inline-flex items-center gap-1 px-1.5 py-0.5 text-[10px] border border-slate-300 bg-slate-50 hover:bg-slate-100 text-slate-700"
              >
                {copiedHandle ? <Check className="w-3 h-3 text-emerald-600" /> : <Copy className="w-3 h-3" />}
                {copiedHandle ? 'コピー済' : 'コピー'}
              </button>
            </div>
            <div className="text-[10px] text-slate-500">
              更新元：{manual.credits.updateRepo}（github_update.json）
            </div>
          </div>
        </aside>

        <section className="lg:col-span-8 xl:col-span-9 space-y-4">
          <div className="bg-white border border-slate-200 px-4 py-3 flex flex-wrap items-center justify-between gap-2">
            <div className="inline-flex border border-slate-200 bg-slate-100 p-0.5">
              <button
                type="button"
                onClick={() => setViewMode('quick')}
                className={`inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-semibold transition-colors ${
                  viewMode === 'quick' ? 'bg-white text-blue-800 shadow-xs' : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                <Sparkles className="w-3.5 h-3.5" />
                <span>簡易ヘルプ（要点・手順）</span>
              </button>
              <button
                type="button"
                onClick={() => setViewMode('detail')}
                className={`inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-semibold transition-colors ${
                  viewMode === 'detail' ? 'bg-white text-blue-800 shadow-xs' : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                <FileText className="w-3.5 h-3.5" />
                <span>詳細マニュアル（完全説明書）</span>
              </button>
              <button
                type="button"
                onClick={() => setViewMode('all')}
                className={`inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-semibold transition-colors ${
                  viewMode === 'all' ? 'bg-white text-blue-800 shadow-xs' : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                <BookOpen className="w-3.5 h-3.5" />
                <span>全章まとめ読み</span>
              </button>
            </div>

            {viewMode !== 'all' && activeTopic && (
              <button
                type="button"
                onClick={() => setViewMode(viewMode === 'quick' ? 'detail' : 'quick')}
                className="text-xs font-semibold text-blue-700 hover:underline"
              >
                {viewMode === 'quick' ? 'この章の詳細マニュアルを見る →' : '← この章の簡易ヘルプへ戻る'}
              </button>
            )}
          </div>

          {viewMode === 'all' ? (
            <div className="space-y-4">
              {filteredTopics.map((topic) => (
                <article key={topic.id} className="bg-white border border-slate-200 p-6 space-y-4">
                  <h2 className="text-lg font-bold text-slate-900 border-b-2 border-blue-700 pb-2">
                    {topic.numberLabel} {topic.title}
                  </h2>

                  <div className="bg-blue-50 border-l-4 border-blue-600 p-4 space-y-2.5">
                    <div className="text-xs font-bold text-blue-900">簡易ヘルプ（要点・手順）</div>
                    <p className="text-sm text-slate-800 leading-relaxed">{topic.quickSummary}</p>
                    {topic.quickSteps.length > 0 && (
                      <ol className="list-decimal list-inside space-y-1 text-sm text-slate-800">
                        {topic.quickSteps.map((s, idx) => (
                          <li key={idx}>{s}</li>
                        ))}
                      </ol>
                    )}
                    {topic.quickTips.length > 0 && (
                      <div className="pt-1 space-y-1 text-xs text-slate-700">
                        {topic.quickTips.map((tip, idx) => (
                          <div key={idx}>・{tip}</div>
                        ))}
                      </div>
                    )}
                  </div>

                  {topic.detailedSections.map((sec, idx) => (
                    <div key={idx} className="space-y-1.5">
                      <h3 className="text-sm font-bold text-slate-900">■ {sec.heading}</h3>
                      <p className="text-sm text-slate-700 leading-relaxed whitespace-pre-line">{sec.body}</p>
                    </div>
                  ))}
                </article>
              ))}
            </div>
          ) : activeTopic ? (
            <article className="bg-white border border-slate-200 p-6 space-y-5">
              <h2 className="text-xl font-bold text-slate-900 border-b-2 border-blue-700 pb-2.5">
                {activeTopic.numberLabel} {activeTopic.title}
              </h2>

              <div className="bg-blue-50 border-l-4 border-blue-600 p-4 space-y-2">
                <div className="text-xs font-bold text-blue-900">概要</div>
                <p className="text-sm text-slate-800 leading-relaxed">{activeTopic.quickSummary}</p>
              </div>

              {viewMode === 'quick' ? (
                <>
                  {activeTopic.quickSteps.length > 0 && (
                    <div className="space-y-2.5">
                      <h3 className="text-sm font-bold text-teal-800">■ すぐわかる基本手順</h3>
                      <ol className="space-y-2">
                        {activeTopic.quickSteps.map((step, idx) => (
                          <li
                            key={idx}
                            className="flex items-start gap-2.5 bg-slate-50 border border-slate-200 px-3.5 py-2.5 text-sm text-slate-800"
                          >
                            <span className="inline-flex items-center justify-center w-5 h-5 text-xs font-bold bg-blue-600 text-white shrink-0 mt-0.5">
                              {idx + 1}
                            </span>
                            <span className="leading-relaxed">{step}</span>
                          </li>
                        ))}
                      </ol>
                    </div>
                  )}

                  {activeTopic.quickTips.length > 0 && (
                    <div className="bg-amber-50 border border-amber-200 p-4 space-y-1.5">
                      <h3 className="text-xs font-bold text-amber-900">■ ポイント・注意点</h3>
                      {activeTopic.quickTips.map((tip, idx) => (
                        <div key={idx} className="text-sm text-amber-950 leading-relaxed">
                          ・{tip}
                        </div>
                      ))}
                    </div>
                  )}
                </>
              ) : (
                <>
                  <div className="space-y-5">
                    {activeTopic.detailedSections.map((sec, idx) => (
                      <div key={idx} className="space-y-1.5 border-b border-slate-100 pb-4 last:border-b-0">
                        <h3 className="text-base font-bold text-slate-900">■ {sec.heading}</h3>
                        <p className="text-sm text-slate-700 leading-7 whitespace-pre-line">{sec.body}</p>
                      </div>
                    ))}
                  </div>

                  {activeTopic.quickSteps.length > 0 && (
                    <div className="bg-slate-50 border border-slate-200 p-4 space-y-2">
                      <h3 className="text-sm font-bold text-teal-800">■ 操作手順チェックリスト</h3>
                      <ol className="list-decimal list-inside space-y-1.5 text-sm text-slate-800">
                        {activeTopic.quickSteps.map((step, idx) => (
                          <li key={idx}>{step}</li>
                        ))}
                      </ol>
                    </div>
                  )}

                  {activeTopic.quickTips.length > 0 && (
                    <div className="bg-amber-50 border border-amber-200 p-4 space-y-1.5">
                      <h3 className="text-xs font-bold text-amber-900">■ 補足メモ</h3>
                      {activeTopic.quickTips.map((tip, idx) => (
                        <div key={idx} className="text-sm text-amber-950 leading-relaxed">
                          ・{tip}
                        </div>
                      ))}
                    </div>
                  )}
                </>
              )}
            </article>
          ) : null}
        </section>
      </div>
    </div>
  );
}
