import { useState } from 'react';
import {
  Cpu,
  FileText,
  FolderTree,
  Layers,
  Monitor,
  Settings,
  ShieldCheck,
} from 'lucide-react';
import PhotoLedgerSchemaSection from './PhotoLedgerSchemaSection';
import SqliteDbPlanSection from './SqliteDbPlanSection';
import { REPAIR_HISTORY } from '../data/repairData';

interface SystemSpecTabProps {
  onSelectFile?: (filePath: string) => void;
}

interface ModuleSpecRow {
  category: string;
  name: string;
  file: string;
  spec: string;
}

const MODULE_SPECS: ModuleSpecRow[] = [
  {
    category: '起動・常駐',
    name: 'エントリーポイント・トレイ常駐',
    file: 'PhotoTools.App/Program.vb / Infrastructure/AppWindowManager.vb',
    spec: 'CLI 引数（--open / --workflow / --editor / --settings / --gigafile / --protocol / --tray / --uninstall）を解析して各画面へルーティング。システムトレイ常駐と Windows 起動時自動起動（HKCU Run）に対応。',
  },
  {
    category: '総合管理',
    name: 'マスター画面（3段階管理・進捗フィルタ）',
    file: 'PhotoTools.App/Forms/MasterForm.vb',
    spec: '作業用・作業完了後・長期アーカイブの3段階を SQLite キャッシュ＋自動監視（更新インターバル制御付き）で一覧管理。配布モード時は OFF 機能（RAW・現像・アーカイブ）のボタン・入力欄を非表示化しレイアウトを詰めて表示。',
  },
  {
    category: '日次ワークフロー',
    name: '日別ワークフロー（Step 1〜7）',
    file: 'PhotoTools.App/Forms/DailyWorkflowForm.vb / PhotoTools.Core/Services/WorkflowStepsService.vb',
    spec: '連番作成・高速仕分け（ImportSortDialog）・RAW分離・現像起動（通常版のみ）・現像後自動振分/完了監視・現像比較削除・次段階移動までを一貫実行。配布モード時は非対応・OFF 機能のステップボタンを非表示化。',
  },
  {
    category: '情報編集・送付',
    name: '被写体プロパティ編集 ＆ 送付メッセージ作成',
    file: 'PhotoTools.App/Forms/PhotoInfoEditorForm.vb / MessageComposerForm.vb',
    spec: '写真情報.txt・SQLite DB・Excel 台帳の同期保存、同日フォルダ切替、AI キャラ検索（顔マスク・縮小・Exif 除去必須）、複数フォルダまとめ送付・統一 {データリンク} 整形・タイル写真確認・X DM 自動貼付に対応。',
  },
  {
    category: '配布・外部連携',
    name: 'ギガファイル便 / Picolin / MEGA / Discord / GitHub 更新',
    file: 'PhotoTools.Core/Services/GigaFileService.vb / PicolinService.vb / MegaService.vb / GitHubUpdateService.vb',
    spec: 'ギガファイル便 ZIP 圧縮アップロード＆自動記録、Picolin クリップボード自動取込、通常版向け MEGA バックグラウンド自動取得、現像完了 Discord 通知、および GitHub Releases からの単一インストーラー自動更新に対応。',
  },
  {
    category: '台帳・履歴',
    name: 'SQLite ローカル DB ＆ 22列 OpenXML Excel 台帳',
    file: 'PhotoTools.Core/Services/SqliteDbService.vb / ExcelLedgerService.vb',
    spec: 'WAL モード SQLite DB（1日1回/7世代自動バックアップ＋整合性検証付き復元）、モデル名寄せ管理、および Excel COM 非依存の22列 OpenXML 台帳（HYPERLINK 数式・閲覧用コピー自動出力・Mutex 保護）を搭載。',
  },
  {
    category: '配布・更新基盤',
    name: '単一ファイルインストーラー ＆ アップデータ',
    file: 'PhotoTools.Installer/ / updater/PhotoToolsNetUpdater.ps1 / BuildSingleFileInstaller.ps1',
    spec: '通常版（PhotoTools_Setup.exe）・配布版（PhotoTools_Public_Setup.exe）・ギガ便単体（GigaFileUploader_Setup.exe）の単一 EXE インストーラー生成と、ZIP 差分適用・バックアップ対応のアップデータを提供。',
  },
];

export default function SystemSpecTab({ onSelectFile }: SystemSpecTabProps) {
  const [specView, setSpecView] = useState<'overview' | 'ledger' | 'dbplan'>('overview');

  return (
    <div className="space-y-6 pb-12">
      <section className="bg-slate-900 text-white p-6 border border-slate-800">
        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
          <div className="space-y-2">
            <div className="flex items-center gap-2 text-xs text-teal-300 font-mono">
              <span>phototools_net/</span>
              <span aria-hidden="true">·</span>
              <span>.NET 11.0 / VB.NET WinForms / SQLite / OpenXML</span>
            </div>
            <h1 className="text-xl md:text-2xl font-bold tracking-tight text-white">
              PhotoTools 全体仕様・アーキテクチャ
            </h1>
            <p className="text-xs text-slate-300 max-w-4xl leading-relaxed">
              撮影データの取込・仕分け・現像管理・被写体情報登録・共有リンク作成（ギガファイル便 / Picolin / MEGA）・送付メッセージ生成・SQLite＋22列 Excel 台帳・長期アーカイブ・単一ファイルインストーラー配布までを一気通貫で支援する Windows アプリケーションの全体仕様です。
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-1 p-1 bg-slate-800 border border-slate-700 rounded-md self-start lg:self-center shrink-0">
            <button
              type="button"
              onClick={() => setSpecView('overview')}
              className={`px-3.5 py-2 text-xs font-semibold rounded-sm whitespace-nowrap shrink-0 transition-colors ${
                specView === 'overview'
                  ? 'bg-white text-slate-900'
                  : 'text-slate-300 hover:text-white'
              }`}
            >
              全体構成・配布モード仕様
            </button>
            <button
              type="button"
              onClick={() => setSpecView('ledger')}
              className={`px-3.5 py-2 text-xs font-semibold rounded-sm whitespace-nowrap shrink-0 transition-colors ${
                specView === 'ledger'
                  ? 'bg-white text-slate-900'
                  : 'text-slate-300 hover:text-white'
              }`}
            >
              写真管理一覧の項目 (22列)
            </button>
            <button
              type="button"
              onClick={() => setSpecView('dbplan')}
              className={`px-3.5 py-2 text-xs font-semibold rounded-sm whitespace-nowrap shrink-0 transition-colors ${
                specView === 'dbplan'
                  ? 'bg-teal-400 text-slate-950'
                  : 'text-slate-300 hover:text-white'
              }`}
            >
              SQLite DB 構成
            </button>
          </div>
        </div>
      </section>

      {specView === 'ledger' ? (
        <PhotoLedgerSchemaSection onSelectFile={onSelectFile} />
      ) : specView === 'dbplan' ? (
        <SqliteDbPlanSection />
      ) : (
        <div className="space-y-8">
          <section className="bg-white border border-slate-200 p-6 space-y-6 shadow-xs">
            <div className="flex items-center gap-2 border-b border-slate-200 pb-4">
              <Cpu className="w-5 h-5 text-teal-700 shrink-0" />
              <div>
                <h2 className="text-base font-bold text-slate-900">システムアーキテクチャ ＆ 配布モード仕様</h2>
                <p className="text-xs text-slate-500 mt-0.5">
                  Core / App / GigaFile / LegacyScanner / Installer / Tests のソリューション構成と通常版・配布版の仕様
                </p>
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
              <div className="bg-slate-50 border border-slate-200 p-4 space-y-3">
                <div className="flex items-center gap-2 text-teal-800 font-bold text-sm">
                  <Layers className="w-4 h-4" />
                  <span>ネイティブ WinForms (.NET 11.0)</span>
                </div>
                <p className="text-xs text-slate-600 leading-relaxed">
                  VB.NET（<code className="font-mono">Option Strict On</code>）で全画面を <code className="font-mono">.vb</code> と <code className="font-mono">.Designer.vb</code> に分離実装。Visual Studio 2026 でそのままフォーム編集・ビルド・単一インストーラー生成が可能です。
                </p>
                <div className="text-[11px] font-mono text-teal-900 bg-teal-50 p-2 border border-teal-200">
                  PhotoTools.sln（全6プロジェクト）
                </div>
              </div>

              <div className="bg-slate-50 border border-slate-200 p-4 space-y-3">
                <div className="flex items-center gap-2 text-teal-800 font-bold text-sm">
                  <ShieldCheck className="w-4 h-4" />
                  <span>通常版と配布版（配布モード）</span>
                </div>
                <p className="text-xs text-slate-600 leading-relaxed">
                  配布モード動作時は MEGA・Luminar の非対応 UI に加え、機能設定で OFF にした RAW・現像・アーカイブのボタン・入力欄もすべて非表示になります。通常版でテスト切替時のみ各画面タイトル末尾に <code className="font-mono">[配布モード]</code> を表記します。
                </p>
                <div className="text-[11px] font-mono text-teal-900 bg-teal-50 p-2 border border-teal-200">
                  PhotoTools_Setup.exe / PhotoTools_Public_Setup.exe
                </div>
              </div>

              <div className="bg-slate-50 border border-slate-200 p-4 space-y-3">
                <div className="flex items-center gap-2 text-teal-800 font-bold text-sm">
                  <Settings className="w-4 h-4" />
                  <span>データ保護 ＆ 非破壊切替</span>
                </div>
                <p className="text-xs text-slate-600 leading-relaxed">
                  配布パッケージに個人データ・APIキーは一切含まれません。APIキー等は Windows DPAPI でローカル暗号化保存され、機能 OFF や配布モード切替でも既存のパス・リンク・定型文・台帳データは消去せず保全します。
                </p>
                <div className="text-[11px] font-mono text-teal-900 bg-teal-50 p-2 border border-teal-200">
                  SQLite (WAL) + OpenXML 22列台帳 + DPAPI
                </div>
              </div>
            </div>
          </section>

          <section className="bg-white border border-slate-200 p-6 space-y-6 shadow-xs">
            <div className="flex items-center gap-2 border-b border-slate-200 pb-4">
              <FolderTree className="w-5 h-5 text-teal-700 shrink-0" />
              <div>
                <h2 className="text-base font-bold text-slate-900">日次ワークフロー（Step 1〜7）</h2>
                <p className="text-xs text-slate-500 mt-0.5">
                  取り込みから仕分け・現像・比較整理・被写体情報登録・送付・アーカイブまでの標準フロー（不要機能は設定で OFF / 配布モードでは非表示）
                </p>
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-4 gap-4">
              <div className="bg-slate-50 border border-slate-200 p-4 space-y-2">
                <div className="text-xs font-mono font-bold text-teal-700">STEP 1 - 2</div>
                <h3 className="text-sm font-bold text-slate-900">連番作成 ＆ 高速仕分け</h3>
                <p className="text-xs text-slate-600 leading-relaxed">
                  連番サブフォルダを作成し、サムネイル一覧とキーボード操作で人物・キャラごとに高速仕分け（同名 RAW も自動連動）。
                </p>
              </div>
              <div className="bg-slate-50 border border-slate-200 p-4 space-y-2">
                <div className="text-xs font-mono font-bold text-teal-700">STEP 3 - 4</div>
                <h3 className="text-sm font-bold text-slate-900">RAW 分離 ＆ 現像連携</h3>
                <p className="text-xs text-slate-600 leading-relaxed">
                  RAW ファイルを階層構造ごと RAW ルートへ分離移動。通常版では Luminar 起動補助にも対応（RAW/現像 OFF 時はスキップ可）。
                </p>
              </div>
              <div className="bg-slate-50 border border-slate-200 p-4 space-y-2">
                <div className="text-xs font-mono font-bold text-teal-700">STEP 5 - 6</div>
                <h3 className="text-sm font-bold text-slate-900">現像後自動振分 ＆ 比較整理</h3>
                <p className="text-xs text-slate-600 leading-relaxed">
                  書き出した JPEG を元階層へ自動振分し、Canon 8文字ベース名正規化を含む取込元との比較で重複データを安全整理。
                </p>
              </div>
              <div className="bg-slate-50 border border-slate-200 p-4 space-y-2">
                <div className="text-xs font-mono font-bold text-teal-700">STEP 7 + 送付</div>
                <h3 className="text-sm font-bold text-slate-900">情報登録・送付・アーカイブ</h3>
                <p className="text-xs text-slate-600 leading-relaxed">
                  被写体登録・ギガファイル便/Picolin/MEGA リンク作成・まとめ送付メッセージ生成後、完了後／年別長期アーカイブへ安全移動。
                </p>
              </div>
            </div>
          </section>

          <section className="bg-white border border-slate-200 shadow-xs">
            <div className="px-6 py-4 border-b border-slate-200 flex items-center justify-between gap-3 bg-slate-50/50">
              <div className="flex items-center gap-2">
                <FileText className="w-5 h-5 text-teal-700 shrink-0" />
                <div>
                  <h2 className="text-base font-bold text-slate-900">
                    主要モジュール仕様一覧（最新 {REPAIR_HISTORY[0]?.rev ?? 'v1.9.8.0'}）
                  </h2>
                  <p className="text-xs text-slate-500 mt-0.5">
                    ソリューション内の主要コンポーネント構成と担当領域です。
                  </p>
                </div>
              </div>
              <span className="font-mono text-xs text-slate-500 bg-slate-200/80 px-2.5 py-1 rounded-sm">MODULES</span>
            </div>
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse">
                <thead>
                  <tr className="bg-slate-100/80 border-b border-slate-200 text-[11px] font-semibold text-slate-600 uppercase tracking-wider">
                    <th className="py-3 px-4 w-32">カテゴリ</th>
                    <th className="py-3 px-4 w-48">モジュール名</th>
                    <th className="py-3 px-4 w-64">主要ファイル</th>
                    <th className="py-3 px-4">仕様詳細</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-200 text-xs">
                  {MODULE_SPECS.map((mod, idx) => (
                    <tr key={idx} className="hover:bg-slate-50/70 align-top">
                      <td className="py-3.5 px-4 font-semibold text-slate-900">{mod.category}</td>
                      <td className="py-3.5 px-4 font-medium text-slate-900">{mod.name}</td>
                      <td className="py-3.5 px-4 font-mono text-[11px] text-sky-800">{mod.file}</td>
                      <td className="py-3.5 px-4 text-slate-700 leading-relaxed">{mod.spec}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>

          <section className="bg-white border border-slate-200 p-6 space-y-4 shadow-xs">
            <div className="flex items-center gap-2 border-b border-slate-200 pb-3">
              <Monitor className="w-4 h-4 text-teal-700" />
              <h2 className="text-sm font-bold text-slate-900">ビルド・更新・配布用スクリプト（同梱）</h2>
            </div>
            <ul className="space-y-2 text-xs text-slate-700 leading-relaxed">
              <li>
                <strong><code className="font-mono">StartUpdater.bat</code> / <code className="font-mono">updater\PhotoToolsNetUpdater.ps1</code></strong>：ダウンロード済み ZIP や GitHub 最新版の自動検出・バックアップ・差分適用・ビルド・単一インストーラー生成を行う PowerShell 製アップデータツールです。
              </li>
              <li>
                <strong><code className="font-mono">publish_installer.bat</code> / <code className="font-mono">publish_public_installer.bat</code></strong>：通常版（<code className="font-mono">PhotoTools_Setup.exe</code>）・配布版（<code className="font-mono">PhotoTools_Public_Setup.exe</code>）・ギガ便単体（<code className="font-mono">GigaFileUploader_Setup.exe</code>）の単一ファイルインストーラーを生成します。
              </li>
              <li>
                <strong><code className="font-mono">build_check.bat</code></strong>：キャッシュ初期化・復元・ビルド・自動テストスイート（<code className="font-mono">PhotoTools.Tests</code>）を一括検証します。
              </li>
            </ul>
          </section>
        </div>
      )}
    </div>
  );
}