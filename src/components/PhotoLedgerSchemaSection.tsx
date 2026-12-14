import { useMemo, useState } from 'react';
import { FileSpreadsheet, Search } from 'lucide-react';

export type LedgerColumnCategory =
  | '撮影情報'
  | '被写体・SNS'
  | '送付・リンク'
  | 'フォルダ・同期キー'
  | 'フォルダリンク';

export interface PhotoLedgerColumnSpec {
  index: number;
  colLetter: string;
  name: string;
  category: LedgerColumnCategory;
  source: string;
  autoBehavior: string;
  role: string;
  legacyAliases?: string;
}

export const PHOTO_LEDGER_COLUMNS: PhotoLedgerColumnSpec[] = [
  {
    index: 1,
    colLetter: 'A',
    name: '撮影日',
    category: '撮影情報',
    source: 'フォルダ名 / 写真情報.txt',
    autoBehavior: '代替突合キー要素',
    role: '撮影日を YYYY_MM_DD 等で記録。時系列ソート・期間検索の基準となり、相対パスや現像後フルパスが一致しない場合の代替突合キー（撮影日|フォルダ名|人物連番）にも使用。',
  },
  {
    index: 2,
    colLetter: 'B',
    name: '撮影区分',
    category: '撮影情報',
    source: 'scene.txt / 写真情報.txt',
    autoBehavior: '空欄時は「イベント」補完',
    role: 'イベント・スタジオ・個撮・併せなどの撮影種別を記録。送付メッセージ作成時のカテゴリ別定型文の自動選択や台帳フィルタリングに使用。',
  },
  {
    index: 3,
    colLetter: 'C',
    name: '催事・場所名',
    category: '撮影情報',
    source: 'scene.txt / 写真情報.txt',
    autoBehavior: '旧列名自動互換',
    role: 'イベント名・スタジオ名などの撮影場所を記録。ギガファイル便ZIPファイル名の自動提案や、送付メッセージ本文の {イベント名} 置換に使用。',
    legacyAliases: 'イベント名 / イベント・場所',
  },
  {
    index: 4,
    colLetter: 'D',
    name: '衣装・キャラ名',
    category: '被写体・SNS',
    source: '写真情報.txt / AIキャラ検索',
    autoBehavior: '同日衣装補完と連動',
    role: '撮影時の衣装・キャラクター名（既定書式「キャラ名（作品名）」等）を記録。複数人撮影メッセージの共演者表記「名前（キャラ名）」の生成や同日補完に使用。',
    legacyAliases: '衣装・キャラ',
  },
  {
    index: 5,
    colLetter: 'E',
    name: 'モデル名',
    category: '被写体・SNS',
    source: '写真情報.txt / X履歴',
    autoBehavior: '人物別検索・まとめ対象',
    role: '被写体・モデルの名前を記録。モデル単位の過去撮影検索、ZIP自動命名、送付メッセージの宛名生成および同日まとめ送付の対象抽出に使用。',
    legacyAliases: '名前',
  },
  {
    index: 6,
    colLetter: 'F',
    name: 'Xアカウント',
    category: '被写体・SNS',
    source: '写真情報.txt / X履歴',
    autoBehavior: '@アカウント名へ正規化',
    role: '@アカウント名 形式で正規化された X (Twitter) ID を保持。x_history.json からのモデル名・過去撮影日の自動補完や同一モデル判定に使用。',
  },
  {
    index: 7,
    colLetter: 'G',
    name: 'X_URL',
    category: '被写体・SNS',
    source: 'Xアカウントから自動生成',
    autoBehavior: '空欄時に自動補完',
    role: 'https://x.com/<アカウント名> 形式のプロフィールURLを記録。空欄時は F列の Xアカウントから自動補完され、台帳から直接プロフィールを開ける。',
  },
  {
    index: 8,
    colLetter: 'H',
    name: '複数フォルダ',
    category: '被写体・SNS',
    source: '同日モデル検索で自動判定',
    autoBehavior: '同日複数件時に自動記録',
    role: '同日に同じモデルを複数サブフォルダ（複数衣装・併せ等）で撮影した場合に「複数あり (N件)」等を記録。まとめ送付や送付漏れ防止の目印として機能。',
  },
  {
    index: 9,
    colLetter: 'I',
    name: 'データ送付状況',
    category: '送付・リンク',
    source: '写真情報.txt / メッセージ作成',
    autoBehavior: '送付済み / 未送付に統一',
    role: '「送付済み」または「未送付」を管理（旧表記「送付済」は自動正規化）。明示された「未送付」はURLがあっても自動上書きせず、メッセージコピー時の自動更新と連動。',
    legacyAliases: '送付状況 / 送付済み / 送付済 / データ送付済み',
  },
  {
    index: 10,
    colLetter: 'J',
    name: 'コメント',
    category: '送付・リンク',
    source: '写真情報.txt（人物コメント/メモ）',
    autoBehavior: '自由記述をそのまま保持',
    role: '被写体ごとの補足コメントや撮影メモを保持。納品時の注意点・掲載確認事項などの備忘録として参照。',
    legacyAliases: 'メモ',
  },
  {
    index: 11,
    colLetter: 'K',
    name: 'MEGAリンク',
    category: '送付・リンク',
    source: 'MEGAcmd 自動取得 / 手動入力',
    autoBehavior: 'メッセージ作成と連動',
    role: '現像後フォルダの MEGA 共有URLを記録。送付メッセージ作成ダイアログで MEGA 選択時に {データリンク} へ自動展開。',
    legacyAliases: 'MEGA共有URL',
  },
  {
    index: 12,
    colLetter: 'L',
    name: 'ギガファイル便リンク',
    category: '送付・リンク',
    source: 'ギガファイル便送信 / 手動入力',
    autoBehavior: '送信完了時に自動記録',
    role: 'ギガファイル便のダウンロードURLを記録。送付状況が空欄時の初期判定材料およびメッセージ作成時の {データリンク} 展開元として使用。',
    legacyAliases: 'ギガファイル便URL',
  },
  {
    index: 13,
    colLetter: 'M',
    name: '相対パス',
    category: 'フォルダ・同期キー',
    source: 'フォルダ構造から自動算出',
    autoBehavior: '最優先キー / リンク結合元',
    role: '日付以降の相対パス（例: 2026_11_23\\01）。アーカイブ年\\期は含めず各段階共通に保持。最優先一意キー（相対パス|人物連番）兼 T〜V列ハイパーリンクの結合元として機能。',
  },
  {
    index: 14,
    colLetter: 'N',
    name: 'フォルダ名',
    category: 'フォルダ・同期キー',
    source: '対象フォルダ末尾名',
    autoBehavior: 'リネーム同期時に自動追従',
    role: '仕分けサブフォルダ名（例: 01_モデル名）または1日1人時の日付フォルダ名を記録。子フォルダ名変更同期時に追従し、代替突合キーの一部にも使用。',
  },
  {
    index: 15,
    colLetter: 'O',
    name: '取込フォルダ',
    category: 'フォルダ・同期キー',
    source: 'ペア解決 / 移動追従',
    autoBehavior: 'ベースフォルダのみ保持',
    role: 'カメラ取り込み元のベースフォルダのみ記録（相対パス部分は除外。例: G:\\写真\\eos や J:\\写真2\\eos\\2026年\\4期）。段階移動時に自動更新され T列リンクの親パスとして使用。',
    legacyAliases: '取込フォルダパス / カメラ取り込み元',
  },
  {
    index: 16,
    colLetter: 'P',
    name: '現像後フォルダ',
    category: 'フォルダ・同期キー',
    source: 'ペア解決 / 移動追従',
    autoBehavior: 'ベースフォルダのみ保持',
    role: '現像後フォルダのベースパスのみ記録（相対パス部分は除外。例: G:\\写真\\現像後 や J:\\写真2\\現像後\\2026年\\4期）。M列と結合して第2突合キー兼 U列リンクの親パスとして使用。',
    legacyAliases: '現像後フォルダパス',
  },
  {
    index: 17,
    colLetter: 'Q',
    name: 'RAWフォルダ',
    category: 'フォルダ・同期キー',
    source: 'ペア解決 / 移動追従',
    autoBehavior: 'ベースフォルダのみ保持',
    role: 'RAW保存先のベースフォルダのみ記録（相対パス部分は除外。例: G:\\写真raw や L:\\2026年\\4期）。作業用・完了後・長期アーカイブ移動時に自動追従し V列リンクの親パスとして使用。',
    legacyAliases: 'RAWフォルダパス',
  },
  {
    index: 18,
    colLetter: 'R',
    name: '人物連番',
    category: 'フォルダ・同期キー',
    source: '写真情報.txt 人物ブロック順',
    autoBehavior: '複合キー要素（既定: 1）',
    role: '1フォルダ内に複数モデル（併せ撮影等）がいる場合の連番（1, 2, ...）。同一フォルダに紐づく複数人のレコードを重複させず一意管理するための複合キー要素。',
    legacyAliases: '枠番号',
  },
  {
    index: 19,
    colLetter: 'S',
    name: '最終更新日時',
    category: 'フォルダ・同期キー',
    source: '台帳書込時に自動刻印',
    autoBehavior: '更新・移動・同期時に自動更新',
    role: 'yyyy/MM/dd HH:mm:ss 形式の最終更新日時。写真情報保存・段階移動パス追従・子フォルダリネーム同期・台帳一括補完のたびに自動で最新日時へ更新。',
  },
  {
    index: 20,
    colLetter: 'T',
    name: '取込リンク',
    category: 'フォルダリンク',
    source: 'O列(取込フォルダ) + M列(相対パス)',
    autoBehavior: 'Excel HYPERLINK 数式自動生成',
    role: 'O列と M列を結合したクリック可能な Excel ハイパーリンク（=IF(AND(O行<>"",M行<>""),HYPERLINK(...),"")）。フォルダ移動やリネーム後もクリック1回で取込フォルダを開ける。',
  },
  {
    index: 21,
    colLetter: 'U',
    name: '現像後リンク',
    category: 'フォルダリンク',
    source: 'P列(現像後フォルダ) + M列(相対パス)',
    autoBehavior: 'Excel HYPERLINK 数式自動生成',
    role: 'P列と M列を結合したクリック可能な Excel ハイパーリンク（=IF(AND(P行<>"",M行<>""),HYPERLINK(...),"")）。アーカイブ移動後も台帳から現像後フォルダを直接開ける。',
  },
  {
    index: 22,
    colLetter: 'V',
    name: 'RAWリンク',
    category: 'フォルダリンク',
    source: 'Q列(RAWフォルダ) + M列(相対パス)',
    autoBehavior: 'Excel HYPERLINK 数式自動生成',
    role: 'Q列と M列を結合したクリック可能な Excel ハイパーリンク（=IF(AND(Q行<>"",M行<>""),HYPERLINK(...),"")）。作業用・完了後・長期アーカイブ先の RAW フォルダを直接開ける。',
  },
];

const CATEGORY_FILTERS: Array<'すべて' | LedgerColumnCategory> = [
  'すべて',
  '撮影情報',
  '被写体・SNS',
  '送付・リンク',
  'フォルダ・同期キー',
  'フォルダリンク',
];

interface PhotoLedgerSchemaSectionProps {
  onSelectFile?: (filePath: string) => void;
}

export default function PhotoLedgerSchemaSection({ onSelectFile }: PhotoLedgerSchemaSectionProps) {
  const [selectedCategory, setSelectedCategory] = useState<'すべて' | LedgerColumnCategory>('すべて');
  const [searchQuery, setSearchQuery] = useState('');

  const filteredColumns = useMemo(() => {
    const q = searchQuery.trim().toLowerCase();
    return PHOTO_LEDGER_COLUMNS.filter((col) => {
      if (selectedCategory !== 'すべて' && col.category !== selectedCategory) return false;
      if (!q) return true;
      return (
        col.colLetter.toLowerCase().includes(q) ||
        col.name.toLowerCase().includes(q) ||
        col.category.toLowerCase().includes(q) ||
        col.source.toLowerCase().includes(q) ||
        col.autoBehavior.toLowerCase().includes(q) ||
        col.role.toLowerCase().includes(q) ||
        (col.legacyAliases?.toLowerCase().includes(q) ?? false)
      );
    });
  }, [selectedCategory, searchQuery]);

  const categoryCounts = useMemo(() => {
    const map: Record<string, number> = { すべて: PHOTO_LEDGER_COLUMNS.length };
    for (const col of PHOTO_LEDGER_COLUMNS) {
      map[col.category] = (map[col.category] || 0) + 1;
    }
    return map;
  }, []);

  return (
    <section className="bg-white border border-slate-200">
      <div className="px-6 py-4 border-b border-slate-200 bg-slate-50/50 flex flex-col lg:flex-row lg:items-center lg:justify-between gap-3">
        <div className="flex items-start gap-2.5">
          <FileSpreadsheet className="w-5 h-5 text-teal-700 shrink-0 mt-0.5" />
          <div>
            <h2 className="text-base font-bold text-slate-900">
              写真管理一覧.xlsx 全22項目（A列〜V列）と役割一覧
            </h2>
            <p className="text-xs text-slate-600 mt-0.5">
              OpenXML高速エンジン（PhotoToolsFastXlsxV3）で直接読み書きされる台帳スキーマ定義です。O〜Q列はベースフォルダのみ保持し、T〜V列で M列(相対パス)と結合した HYPERLINK 数式を自動出力します。
            </p>
          </div>
        </div>

        {onSelectFile && (
          <button
            type="button"
            onClick={() => onSelectFile('common/ExcelHelper.ps1')}
            className="self-start lg:self-center px-3 py-1.5 text-xs font-medium text-teal-800 bg-teal-50 border border-teal-200 hover:bg-teal-100 whitespace-nowrap shrink-0 transition-colors"
          >
            common/ExcelHelper.ps1 を開く
          </button>
        )}
      </div>

      {/* フィルタ＆検索バー */}
      <div className="px-6 py-3 border-b border-slate-200 flex flex-col md:flex-row md:items-center md:justify-between gap-3">
        <div className="flex items-center gap-1 p-1 bg-slate-100 overflow-x-auto">
          {CATEGORY_FILTERS.map((cat) => {
            const active = selectedCategory === cat;
            return (
              <button
                key={cat}
                type="button"
                onClick={() => setSelectedCategory(cat)}
                className={`px-3 py-1.5 text-xs font-medium whitespace-nowrap shrink-0 transition-colors ${
                  active
                    ? 'bg-white text-slate-900 shadow-xs'
                    : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                {cat}
                <span className="ml-1.5 font-mono tabular-nums text-[11px] text-slate-500">
                  {categoryCounts[cat] ?? 0}
                </span>
              </button>
            );
          })}
        </div>

        <div className="relative w-full md:w-72 shrink-0">
          <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="項目名・列名・役割で絞り込み..."
            className="w-full pl-8 pr-3 py-1.5 text-xs bg-white border border-slate-300 text-slate-900 placeholder:text-slate-400 focus:outline-none focus:border-slate-900"
          />
        </div>
      </div>

      {/* 22列スキーマ一覧テーブル */}
      {filteredColumns.length === 0 ? (
        <div className="px-6 py-10 text-center space-y-3">
          <p className="text-xs text-slate-600">
            条件に一致する項目が見つかりませんでした。
          </p>
          <button
            type="button"
            onClick={() => {
              setSelectedCategory('すべて');
              setSearchQuery('');
            }}
            className="px-3.5 py-1.5 text-xs font-medium text-white bg-slate-900 hover:bg-slate-800 transition-colors"
          >
            絞り込みをリセット
          </button>
        </div>
      ) : (
        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="bg-slate-100/80 border-b border-slate-200 text-[11px] font-semibold text-slate-600">
                <th className="py-2.5 px-4 w-16 text-center">列</th>
                <th className="py-2.5 px-4 w-40">項目名</th>
                <th className="py-2.5 px-4 w-36">区分</th>
                <th className="py-2.5 px-4 w-56">主な入力・取得元</th>
                <th className="py-2.5 px-4">役割・システム上の使われ方</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200 text-xs">
              {filteredColumns.map((col) => (
                <tr key={col.colLetter} className="hover:bg-slate-50/80 align-top">
                  <td className="py-3 px-4 text-center font-mono tabular-nums whitespace-nowrap">
                    <span className="font-bold text-slate-900">{col.colLetter}</span>
                    <span className="ml-1 text-[11px] text-slate-400">
                      {String(col.index).padStart(2, '0')}
                    </span>
                  </td>
                  <td className="py-3 px-4">
                    <div className="font-semibold text-slate-900 whitespace-nowrap">{col.name}</div>
                    {col.legacyAliases && (
                      <div className="mt-0.5 text-[11px] text-slate-500">
                        旧列名互換: {col.legacyAliases}
                      </div>
                    )}
                  </td>
                  <td className="py-3 px-4 text-slate-600 whitespace-nowrap">{col.category}</td>
                  <td className="py-3 px-4 text-slate-700">
                    <div>{col.source}</div>
                    <div className="mt-0.5 text-[11px] text-teal-800">{col.autoBehavior}</div>
                  </td>
                  <td className="py-3 px-4 text-slate-700 leading-relaxed">{col.role}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* ベースパス分離・HYPERLINK・全ルート補完＆同時アクセス安全化の補足仕様 */}
      <div className="px-6 py-4 border-t border-slate-200 bg-slate-50/70 grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6 text-xs text-slate-700">
        <div className="space-y-1">
          <div className="font-semibold text-slate-900">ベースフォルダ分離 & HYPERLINK 数式</div>
          <p className="leading-relaxed text-slate-600">
            <span className="font-mono text-slate-800">O(取込)・P(現像後)・Q(RAW)</span> は相対パスを含まないベースフォルダのみ保持（アーカイブ時は{' '}
            <span className="font-mono text-slate-800">YYYY年\N期</span> を含む）。
            <span className="font-mono text-slate-800">T・U・V列</span> で M列と結合した青字下線{' '}
            <span className="font-mono text-slate-800">=HYPERLINK(...)</span> を自動出力します。
          </p>
        </div>
        <div className="space-y-1">
          <div className="font-semibold text-slate-900">全8ルート横断補完 & リンク切れ修復</div>
          <p className="leading-relaxed text-slate-600">
            現像後・取込元・RAWの全8ルート（作業用/完了後/長期アーカイブ年\期）を横断スキャン。未現像フォルダの補完登録に加え、既存行の空欄補完やリンク切れパスの実在フォルダ自動修復を行います（未接続ドライブは既存値保全）。
          </p>
        </div>
        <div className="space-y-1">
          <div className="font-semibold text-slate-900">同時アクセス安全化 & 閲覧用コピー</div>
          <p className="leading-relaxed text-slate-600">
            ツール間は名前付き Mutex で直列化し、ファイルロック時は最大10回自動リトライ。本体へ読み取り専用推奨フラグを付与し、更新成功のたびに{' '}
            <span className="font-mono text-slate-800">写真管理一覧_閲覧用.xlsx</span> を自動出力するため、閲覧用を開きながら裏で安全に更新できます。
          </p>
        </div>
        <div className="space-y-1">
          <div className="font-semibold text-slate-900">旧18列台帳からの自動移行・文字安全化</div>
          <p className="leading-relaxed text-slate-600">
            既存の旧18列（フルパス格納）台帳も次回更新・同期時に自動で22列へ拡張し、O・P列から相対パスを分離して T〜V列リンクを再構築します。孤立サロゲート・制御文字も自動除去します。
          </p>
        </div>
      </div>
    </section>
  );
}
