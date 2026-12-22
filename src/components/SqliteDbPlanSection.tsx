import { useMemo, useState } from 'react';
import {
  Check,
  CheckCircle2,
  ClipboardCopy,
  Database,
  HardDrive,
  Layers,
  RefreshCw,
  Search,
  ShieldCheck,
  Table2,
} from 'lucide-react';

interface DbColumnSpec {
  name: string;
  type: string;
  key?: 'PK' | 'FK' | 'UNIQUE' | 'INDEX';
  role: string;
}

interface DbTableSpec {
  id: string;
  tableName: string;
  japaneseName: string;
  category: '撮影・フォルダ' | 'モデル・名寄せ' | '送付・定型文';
  summary: string;
  relations: string;
  columns: DbColumnSpec[];
}

interface SyncPolicyRow {
  target: string;
  mode: string;
  behavior: string;
  protection: string;
}

interface PhaseRoadmapItem {
  phase: string;
  title: string;
  summary: string;
  deliverables: string[];
  targetClasses: string;
}

const DB_TABLES: DbTableSpec[] = [
  {
    id: 'shoots',
    tableName: 'shoots',
    japaneseName: '撮影日マスタ',
    category: '撮影・フォルダ',
    summary: '撮影日単位のイベント情報・現在ステージ（作業用/完了後/アーカイブ）および3ルートの親フォルダパスを管理。',
    relations: '1 : N → folders (shoot_date)',
    columns: [
      { name: 'shoot_date', type: 'TEXT', key: 'PK', role: '撮影日キー（YYYY_MM_DD 形式）' },
      { name: 'category', type: 'TEXT', role: '撮影区分（イベント / スタジオ / 個撮 / 併せ 等）' },
      { name: 'event_name', type: 'TEXT', key: 'INDEX', role: '催事名・イベント名・スタジオ名' },
      { name: 'stage', type: 'TEXT', role: '現在の管理段階（作業用 / 作業完了後 / 長期アーカイブ）' },
      { name: 'dev_date_dir', type: 'TEXT', role: '現像後ルートの日付フォルダフルパス' },
      { name: 'raw_date_dir', type: 'TEXT', role: 'RAWルートの日付フォルダフルパス' },
      { name: 'import_date_dir', type: 'TEXT', role: '取込元ルートの日付フォルダフルパス' },
      { name: 'updated_at', type: 'TEXT', role: '最終更新日時（ISO-8601）' },
    ],
  },
  {
    id: 'folders',
    tableName: 'folders',
    japaneseName: '撮影フォルダ',
    category: '撮影・フォルダ',
    summary: '日付直下またはサブフォルダ（01, 02 等）単位のパス・共有URL・RAW/現像後の写真枚数キャッシュ・オフライン保護フラグを管理。',
    relations: 'N : 1 → shoots / 1 : N → folder_persons, delivery_logs',
    columns: [
      { name: 'id', type: 'INTEGER', key: 'PK', role: 'フォルダ内部ID（AUTOINCREMENT）' },
      { name: 'shoot_date', type: 'TEXT', key: 'FK', role: 'shoots.shoot_date への外部キー' },
      { name: 'folder_key', type: 'TEXT', key: 'UNIQUE', role: '日付以降の相対パス（例: 2026_11_23\\01）。移動・アーカイブ後も不変の一意キー' },
      { name: 'dev_path', type: 'TEXT', role: '現像後フォルダの現在パス' },
      { name: 'raw_path', type: 'TEXT', role: 'RAWフォルダの現在パス' },
      { name: 'import_path', type: 'TEXT', role: '取込元フォルダの現在パス' },
      { name: 'archive_path', type: 'TEXT', role: '長期アーカイブ配置先パス（YYYY年\\N期 配下）' },
      { name: 'scene_category', type: 'TEXT', role: 'フォルダ固有の撮影区分（scene.txt 継承値または上書き値）' },
      { name: 'scene_event_name', type: 'TEXT', role: 'フォルダ固有のイベント・場所名' },
      { name: 'mega_url', type: 'TEXT', role: 'MEGA共有リンクURL' },
      { name: 'giga_url', type: 'TEXT', role: 'ギガファイル便ダウンロードURL' },
      { name: 'giga_password', type: 'TEXT', role: 'ギガファイル便 DLパスワード（任意）' },
      { name: 'giga_expiry', type: 'TEXT', role: 'ギガファイル便 保持期限（yyyy/MM/ddまで）' },
      { name: 'raw_photo_count', type: 'INTEGER', role: 'RAW写真枚数キャッシュ（高速一覧表示・未現像進捗把握用）' },
      { name: 'dev_photo_count', type: 'INTEGER', role: '現像後写真枚数キャッシュ（RAW枚数との差分確認用）' },
      { name: 'memo', type: 'TEXT', role: 'フォルダ全体の補足メモ' },
      { name: 'is_missing', type: 'INTEGER', role: '外付けHDD未接続時の保護フラグ（0=存在確認済 / 1=未検出・レコード保護）' },
      { name: 'updated_at', type: 'TEXT', role: '最終更新日時（ISO-8601）' },
    ],
  },
  {
    id: 'models',
    tableName: 'models',
    japaneseName: 'モデルマスタ',
    category: 'モデル・名寄せ',
    summary: '被写体・モデルの最新表示名、正規化済みXアカウント、個別メモ、初回/最終撮影日を統合管理。過去撮影回数や履歴一覧の起点テーブル。',
    relations: '1 : N → model_aliases, folder_persons, delivery_logs',
    columns: [
      { name: 'id', type: 'INTEGER', key: 'PK', role: 'モデル内部ID（AUTOINCREMENT）' },
      { name: 'display_name', type: 'TEXT', key: 'INDEX', role: '現在の標準表示名（NOT NULL）' },
      { name: 'x_handle', type: 'TEXT', key: 'INDEX', role: '正規化済み Xアカウント名（@handle 形式）' },
      { name: 'x_url', type: 'TEXT', role: 'プロフィールURL（https://x.com/...）' },
      { name: 'notes', type: 'TEXT', role: 'モデルごとの個別メモ（掲載条件・好み・連絡時の注意点など）' },
      { name: 'first_shoot_date', type: 'TEXT', role: '初回撮影日（自動集計キャッシュ）' },
      { name: 'last_shoot_date', type: 'TEXT', role: '最新撮影日（自動集計キャッシュ）' },
      { name: 'updated_at', type: 'TEXT', role: '最終更新日時（ISO-8601）' },
    ],
  },
  {
    id: 'model_aliases',
    tableName: 'model_aliases',
    japaneseName: 'モデル名寄せテーブル',
    category: 'モデル・名寄せ',
    summary: 'モデルの改名・別名義・XアカウントID変更を同一の models.id へ紐づけ、旧名や旧IDからでも全過去履歴を漏れなく横断検索可能にする。',
    relations: 'N : 1 → models (model_id)',
    columns: [
      { name: 'id', type: 'INTEGER', key: 'PK', role: 'エイリアスID（AUTOINCREMENT）' },
      { name: 'model_id', type: 'INTEGER', key: 'FK', role: '統合先 models.id への外部キー' },
      { name: 'alias_name', type: 'TEXT', key: 'INDEX', role: '旧名・別名義・表記揺れ名称' },
      { name: 'alias_x_handle', type: 'TEXT', key: 'INDEX', role: '過去のXアカウントID（@old_handle）' },
      { name: 'created_at', type: 'TEXT', role: '名寄せ登録日時（ISO-8601）' },
    ],
  },
  {
    id: 'folder_persons',
    tableName: 'folder_persons',
    japaneseName: 'フォルダ×被写体（複数人対応）',
    category: 'モデル・名寄せ',
    summary: '1フォルダ内の複数被写体（併せ撮影等）を行単位で紐づけ。当時の名前スナップショット・衣装/キャラ・送付状況を保持。',
    relations: 'N : 1 → folders, models',
    columns: [
      { name: 'id', type: 'INTEGER', key: 'PK', role: '紐づけレコードID（AUTOINCREMENT）' },
      { name: 'folder_id', type: 'INTEGER', key: 'FK', role: 'folders.id への外部キー' },
      { name: 'model_id', type: 'INTEGER', key: 'FK', role: 'models.id への外部キー（名寄せ統合対応）' },
      { name: 'person_order', type: 'INTEGER', role: 'フォルダ内の人物連番（1, 2, ... / Excel R列と完全対応）' },
      { name: 'name_snapshot', type: 'TEXT', role: '撮影当時の名前スナップショット（改名前表記の記録維持）' },
      { name: 'x_handle_snapshot', type: 'TEXT', role: '撮影当時のXアカウントスナップショット' },
      { name: 'costume_or_char', type: 'TEXT', key: 'INDEX', role: '衣装・キャラクター名（例: キャラ名（作品名））' },
      { name: 'send_status', type: 'TEXT', key: 'INDEX', role: '送付状況（未送付 / 送付済 / 明示的未送付）' },
      { name: 'sent_at', type: 'TEXT', role: '最終送付日時（ISO-8601）' },
      { name: 'sent_via', type: 'TEXT', role: '主な送付経路（ギガファイル便 / MEGA 等）' },
      { name: 'note', type: 'TEXT', role: '被写体単位の個別コメント' },
    ],
  },
  {
    id: 'delivery_logs',
    tableName: 'delivery_logs',
    japaneseName: '送付履歴ログ',
    category: '送付・定型文',
    summary: 'ギガファイル便送信完了時やメッセージ作成コピー時に「いつ・誰へ・どの経路とURL/パスワード/期限で送ったか」を追記履歴として自動記録。',
    relations: 'N : 1 → folders, models',
    columns: [
      { name: 'id', type: 'INTEGER', key: 'PK', role: '送付ログID（AUTOINCREMENT）' },
      { name: 'folder_id', type: 'INTEGER', key: 'FK', role: 'folders.id への外部キー' },
      { name: 'model_id', type: 'INTEGER', key: 'FK', role: 'models.id への外部キー' },
      { name: 'channel', type: 'TEXT', role: '送付チャネル（ギガファイル便 / MEGA / X DM 等）' },
      { name: 'url', type: 'TEXT', role: '送付した共有URL（再送・期限切れ確認用）' },
      { name: 'password', type: 'TEXT', role: '送付時のDLパスワード' },
      { name: 'expiry_text', type: 'TEXT', role: '有効期限表記（yyyy/MM/ddまで 等）' },
      { name: 'sent_at', type: 'TEXT', key: 'INDEX', role: '送付記録日時（ISO-8601）' },
      { name: 'memo', type: 'TEXT', role: '再送理由・補足メモ' },
    ],
  },
  {
    id: 'message_templates',
    tableName: 'message_templates',
    japaneseName: '定型文テンプレート',
    category: '送付・定型文',
    summary: '現行の message_templates.json から SQLite へ移行する送付メッセージ定型文マスタ。カテゴリ別既定値・並び順・本文を一元管理。',
    relations: '独立マスタ（設定画面・メッセージ作成画面から参照）',
    columns: [
      { name: 'id', type: 'INTEGER', key: 'PK', role: 'テンプレートID（AUTOINCREMENT）' },
      { name: 'name', type: 'TEXT', role: 'テンプレート表示名' },
      { name: 'category', type: 'TEXT', key: 'INDEX', role: '対象撮影区分（イベント / 個撮 / 併せ / 共通 等）' },
      { name: 'is_default', type: 'INTEGER', role: 'カテゴリ内既定フラグ（0 / 1）' },
      { name: 'body', type: 'TEXT', role: '定型文本文（{モデル名}・{データリンク} 等の変数含む）' },
      { name: 'sort_order', type: 'INTEGER', role: '画面表示の並び順' },
      { name: 'updated_at', type: 'TEXT', role: '最終更新日時（ISO-8601）' },
    ],
  },
];

const SYNC_POLICY_ROWS: SyncPolicyRow[] = [
  {
    target: '写真情報.txt / scene.txt',
    mode: 'ハイブリッド（DB＋txt 両方保存）',
    behavior: '被写体プロパティ保存・リネーム・ギガファイル便記録時に SQLite とフォルダ内の txt を両方更新します。',
    protection: '外付けHDDアーカイブ単体での可読性や desktop.ini フォルダ説明との整合性を100%維持します。',
  },
  {
    target: '写真管理一覧.xlsx（撮影台帳）',
    mode: 'DBを正として保存時に自動同期',
    behavior: '保存時はまず SQLite へ即時コミットし、続いて OpenXML 経由で Excel 台帳と閲覧用コピーを自動同期します。',
    protection: 'Excel が開いていてロック中でも DB 保存は確実に成功。保留フラグを立て、次回保存時または手動ボタンで自動再同期します。',
  },
  {
    target: 'message_templates.json',
    mode: 'SQLite へ移行（初回自動取込）',
    behavior: '初回起動時に既存の定型文 JSON を message_templates テーブルへ自動インポートします。',
    protection: '元の JSON ファイルは削除せず保持し、万一の切り戻しやバックアップ確認に使えます。',
  },
  {
    target: 'x_history.json / 全8ルート既存データ',
    mode: '初回自動スキャン取込（非破壊）',
    behavior: '全8ルート（作業用 H: / 完了後 G: / 長期アーカイブ J:, L:）の txt・Excel・X履歴を一括スキャンして初期 DB を構築します。',
    protection: '元ファイルは一切削除・改変せず、未接続の外付けドライブ配下は is_missing フラグで保護します。',
  },
  {
    target: '単一ファイルインストーラー配布',
    mode: 'Microsoft.Data.Sqlite ネイティブ同梱',
    behavior: 'PhotoTools.Core に Microsoft.Data.Sqlite を導入し、ビルド時にネイティブ SQLite (e_sqlite3.dll) を含めて発行します。',
    protection: '-p:IncludeNativeLibrariesForSelfExtract=true または D:\\PhotoTools\\ 同梱配置により追加ランタイム不要で動作します。',
  },
];

const PHASE_ROADMAP: PhaseRoadmapItem[] = [
  {
    phase: 'Phase 1',
    title: 'SQLite 基盤・自動バックアップ・初回移行・ハイブリッド同期',
    summary: 'ローカルDB基盤の構築と、既存データ（txt・Excel・JSON）を壊さない安全な自動移行・二重同期を実現。',
    deliverables: [
      'PhotoTools.Core へ Microsoft.Data.Sqlite 導入、WALモード＆busy_timeout 有効化',
      '全7テーブル＋インデックスの自動マイグレーション（CREATE TABLE IF NOT EXISTS / スキーマバージョン管理）',
      'アプリ起動時 1日1回自動バックアップ（data\\db_backups\\phototools_YYYYMMDD.db / 直近7世代保持）＋手動バックアップ・復元 UI',
      '全8ルート既存 txt・写真管理一覧.xlsx・x_history.json・message_templates.json の非破壊自動初期取り込み',
      '保存時の SQLite＋txt ハイブリッド書込＆Excel 自動同期（ロック時は同期保留フラグで次回自動再同期）',
    ],
    targetClasses: 'SqliteDbService.vb / SqliteBackupService.vb / DbMigrationService.vb / HybridSyncService.vb',
  },
  {
    phase: 'Phase 2',
    title: '高速横断検索・モデル管理＆名寄せ・送付履歴自動記録 UI',
    summary: 'ユーザー要望の中心となる「横断検索」「モデル別履歴」「名寄せ・個別メモ」「送付履歴ログ」を専用画面＆既存画面に実装。',
    deliverables: [
      '台帳ビューア（LedgerViewerForm）を SQLite クエリ基盤へ刷新：モデル名（旧名・旧ID含む）・衣装・イベント・撮影区分・未送付・期間の瞬時横断検索',
      'モデル管理画面（ModelManagerForm）新設：モデル別撮影回数・初回/最新撮影日・過去撮影/衣装履歴一覧・個別メモ編集・改名/ID変更の名寄せ統合',
      'ギガファイル便送信完了時およびメッセージ作成コピー時に delivery_logs へ URL・パスワード・期限・日時を自動記録し履歴閲覧可能に',
      '定型文テンプレートの読み書き先を message_templates テーブルへ切替（設定画面の編集UIから直接DB更新）',
    ],
    targetClasses: 'ModelRepository.vb / DeliveryLogRepository.vb / ModelManagerForm.vb / LedgerViewerForm.vb',
  },
  {
    phase: 'Phase 3',
    title: 'マスター画面キャッシュ高速化・写真枚数表示・進捗フィルタ強化',
    summary: '毎回の全フォルダ再走査待ちをなくし、RAW/現像後の枚数差分や未送付・処理待ちを一目で把握できる進捗管理へ進化。',
    deliverables: [
      'MasterForm の一覧表示を SQLite キャッシュ読込で即時表示化（起動・タブ切替の待機時間を大幅短縮）',
      'フォルダごとの RAW 枚数（raw_photo_count）と現像後枚数（dev_photo_count）のキャッシュ更新＆一覧列表示',
      '未送付・現像待ち（RAWあり／現像後0枚）・処理中ステージなどのワンクリック進捗フィルタ追加',
      '「全ルート再スキャン＆DB同期」ボタンでファイルシステム上の手動変更や外付けドライブ再接続を安全に再反映',
    ],
    targetClasses: 'MasterForm.vb / FolderCountCacheService.vb / DbMigrationService.vb / SettingsForm.vb',
  },
];

const GOALS = [
  {
    number: '01',
    title: 'モデル・衣装・イベントの横断検索を高速化',
    detail: 'フォルダ走査やExcel全行パースを待たず、インデックス付き SQLite クエリで旧名義・衣装・イベント名・期間・未送付条件を瞬時に絞り込みます。',
  },
  {
    number: '02',
    title: 'モデル別の過去撮影回数・履歴を一覧表示',
    detail: '改名やXアカウント変更を名寄せ統合したうえで、モデルごとの総撮影回数・初回/最終撮影日・過去の衣装とイベント履歴・個別メモを1画面で確認できます。',
  },
  {
    number: '03',
    title: '未送付・処理待ちの進捗管理を強化',
    detail: 'フォルダごとの RAW 枚数・現像後枚数のキャッシュと送付履歴ログ（いつ・どのURLで送付したか）により、未現像・未送付・期限切れ再送を漏れなく管理します。',
  },
  {
    number: '04',
    title: 'Excel台帳のロックや手編集ズレを解消',
    detail: 'SQLite を正データとして即時保存しつつ Excel 台帳へ自動同期。Excel が開いてロック中でも作業を止めず、保留フラグで次回自動再同期します。',
  },
];

function buildPlainTextSpec(): string {
  const lines: string[] = [
    'PhotoTools SQLite ローカルDB化 実装仕様書 (v1.3.0)',
    'ステータス: 実装完了（v1.3.0 / Phase 1〜3 一括反映済）',
    '================================================================',
    '',
    '【基本方針】',
    '- DBエンジン: SQLite (Microsoft.Data.Sqlite v9.0.0 / WALモード有効 / ローカル1台完結)',
    '- 配置先: D:\\PhotoTools\\data\\phototools.db (settings.ini の DataDir に追従)',
    '- バックアップ: アプリ起動時に1日1回自動バックアップ (data\\db_backups\\phototools_YYYYMMDD.db / 直近7世代保持) + 手動バックアップ/整合性検証付き復元',
    '- photo_info.txt / scene.txt: ハイブリッド（DBとtxtの両方に保存）',
    '- 撮影台帳.xlsx (写真管理一覧.xlsx): DBを正とし保存時に自動同期（ロック時は保留フラグで次回自動再同期）',
    '- 定型文テンプレート: message_templates.json から SQLite (message_templates) へ移行（元JSON非破壊保護）',
    '- 実装状況: Phase 1〜3 全機能実装・自動テスト全23項目対応済み',
    '',
    '【全7テーブル設計】',
  ];

  for (const t of DB_TABLES) {
    lines.push(`■ ${t.tableName}（${t.japaneseName}）: ${t.summary}`);
    lines.push(`  リレーション: ${t.relations}`);
    for (const c of t.columns) {
      const keyStr = c.key ? ` [${c.key}]` : '';
      lines.push(`  - ${c.name} (${c.type}${keyStr}): ${c.role}`);
    }
    lines.push('');
  }

  lines.push('【実装済みスコープ（Phase 1〜3 完了）】');
  for (const p of PHASE_ROADMAP) {
    lines.push(`${p.phase}: ${p.title}`);
    for (const d of p.deliverables) {
      lines.push(`  - ${d}`);
    }
    lines.push('');
  }

  return lines.join('\r\n');
}

export default function SqliteDbPlanSection() {
  const [categoryFilter, setCategoryFilter] = useState<'すべて' | DbTableSpec['category']>('すべて');
  const [selectedTableId, setSelectedTableId] = useState<string>('ALL');
  const [searchQuery, setSearchQuery] = useState('');
  const [copiedSpec, setCopiedSpec] = useState(false);

  const totalColumns = useMemo(
    () => DB_TABLES.reduce((sum, table) => sum + table.columns.length, 0),
    []
  );

  const filteredTables = useMemo(() => {
    const q = searchQuery.trim().toLowerCase();
    return DB_TABLES.filter((table) => {
      if (categoryFilter !== 'すべて' && table.category !== categoryFilter) return false;
      if (selectedTableId !== 'ALL' && table.id !== selectedTableId) return false;
      if (!q) return true;
      return (
        table.tableName.toLowerCase().includes(q) ||
        table.japaneseName.toLowerCase().includes(q) ||
        table.summary.toLowerCase().includes(q) ||
        table.columns.some(
          (c) => c.name.toLowerCase().includes(q) || c.role.toLowerCase().includes(q)
        )
      );
    });
  }, [categoryFilter, selectedTableId, searchQuery]);

  const handleCopySpec = async () => {
    try {
      await navigator.clipboard.writeText(buildPlainTextSpec());
      setCopiedSpec(true);
      window.setTimeout(() => setCopiedSpec(false), 2500);
    } catch {
      // ignore clipboard errors
    }
  };

  return (
    <div className="space-y-6">
      {/* 1. ステータス＆設計確定サマリー */}
      <section className="bg-white border border-slate-200">
        <div className="p-6 border-b border-slate-200 flex flex-col lg:flex-row lg:items-start justify-between gap-4">
          <div className="space-y-2 max-w-4xl">
            <div className="flex flex-wrap items-center gap-x-2.5 gap-y-1 text-xs">
              <span className="inline-flex items-center gap-1 font-semibold text-emerald-700">
                <CheckCircle2 className="w-3.5 h-3.5 shrink-0" />
                <span>ステータス: 実装完了（v1.3.0 / Phase 1〜3 一括反映済）</span>
              </span>
              <span className="text-slate-300" aria-hidden="true">·</span>
              <span className="font-mono text-slate-600">phototools_net/ 反映済</span>
              <span className="text-slate-300" aria-hidden="true">·</span>
              <span className="font-mono tabular-nums text-slate-600">
                全 {DB_TABLES.length} テーブル / {totalColumns} カラム
              </span>
            </div>

            <h2 className="text-lg font-bold text-slate-900">
              SQLite ローカルDB化 実装仕様書（v1.3.0 実装完了）
            </h2>

            <p className="text-xs text-slate-600 leading-relaxed">
              合意した SQLite データベース化仕様（Phase 1〜3）を{' '}
              <code className="font-mono text-slate-800">phototools_net/</code>{' '}
              （v1.3.0）へ一括実装しました。既存の <code className="font-mono text-slate-800">写真情報.txt</code>・
              <code className="font-mono text-slate-800">写真管理一覧.xlsx</code>・JSON ファイルを壊さず共存しながら、
              高速横断検索・モデル管理＆名寄せ・送付履歴自動記録・マスター画面の即時表示と写真枚数キャッシュが動作します。
            </p>
          </div>

          <button
            type="button"
            onClick={handleCopySpec}
            className="inline-flex items-center gap-1.5 px-3.5 py-2 text-xs font-medium border border-slate-300 bg-white text-slate-800 hover:bg-slate-50 whitespace-nowrap shrink-0 self-start transition-colors"
          >
            {copiedSpec ? (
              <>
                <Check className="w-3.5 h-3.5 text-emerald-600" />
                <span>設計仕様をコピーしました</span>
              </>
            ) : (
              <>
                <ClipboardCopy className="w-3.5 h-3.5 text-slate-500" />
                <span>設計仕様をテキストコピー</span>
              </>
            )}
          </button>
        </div>

        {/* 基本仕様4項目ストリップ（入れ子カードなし・1px区切り） */}
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 divide-y md:divide-y-0 md:divide-x divide-slate-200 bg-slate-50/60">
          <div className="p-4 space-y-1">
            <div className="text-[11px] font-medium text-slate-500">DBエンジン・構成</div>
            <div className="text-sm font-bold text-slate-900">SQLite（WALモード）</div>
            <p className="text-xs text-slate-600 leading-relaxed">
              NuGet <code className="font-mono text-[11px]">Microsoft.Data.Sqlite</code> v9.0.0 を導入済み。サーバー不要・オフライン完全動作・ローカル1台完結。
            </p>
          </div>

          <div className="p-4 space-y-1">
            <div className="text-[11px] font-medium text-slate-500">DBファイル配置先</div>
            <div className="text-sm font-bold font-mono text-slate-900 break-all">
              data\phototools.db
            </div>
            <p className="text-xs text-slate-600 leading-relaxed">
              既定は <code className="font-mono text-[11px]">D:\PhotoTools\data\phototools.db</code>。<code className="font-mono text-[11px]">settings.ini</code> の <code className="font-mono text-[11px]">DataDir</code> に追従。
            </p>
          </div>

          <div className="p-4 space-y-1">
            <div className="text-[11px] font-medium text-slate-500">自動バックアップ方針</div>
            <div className="text-sm font-bold text-slate-900 tabular-nums">
              1日1回自動 · 直近7世代
            </div>
            <p className="text-xs text-slate-600 leading-relaxed">
              起動時に <code className="font-mono text-[11px]">data\db_backups\phototools_YYYYMMDD.db</code> を安全生成。設定画面から手動バックアップ・整合性検証付き復元も実行可能。
            </p>
          </div>

          <div className="p-4 space-y-1">
            <div className="text-[11px] font-medium text-slate-500">実装ステータス</div>
            <div className="text-sm font-bold text-emerald-700 tabular-nums">
              Phase 1〜3 実装完了
            </div>
            <p className="text-xs text-slate-600 leading-relaxed">
              DB基盤・非破壊初回移行・ハイブリッド同期・横断検索・モデル名寄せ・送付履歴・枚数キャッシュ・自動テスト全23項目を反映済み。
            </p>
          </div>
        </div>
      </section>

      {/* 2. DB化で実現する4つの目的 */}
      <section className="bg-white border border-slate-200">
        <div className="px-6 py-4 border-b border-slate-200 flex items-center gap-2">
          <Database className="w-4 h-4 text-teal-700 shrink-0" />
          <div>
            <h3 className="text-sm font-bold text-slate-900">1. DB化で実現する目的・解決する課題（決定事項）</h3>
            <p className="text-xs text-slate-500 mt-0.5">
              別PC・スマホ間のクラウド同期は不要とし、ローカルWindows環境での高速性・検索性・進捗管理精度に集中します。
            </p>
          </div>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 divide-y md:divide-y-0 md:divide-x divide-slate-200">
          <div className="divide-y divide-slate-200">
            {GOALS.slice(0, 2).map((goal) => (
              <div key={goal.number} className="p-5 flex gap-4">
                <div className="font-mono text-xs font-bold text-teal-800 tabular-nums shrink-0 pt-0.5">
                  {goal.number}
                </div>
                <div className="space-y-1">
                  <h4 className="text-xs font-bold text-slate-900">{goal.title}</h4>
                  <p className="text-xs text-slate-600 leading-relaxed">{goal.detail}</p>
                </div>
              </div>
            ))}
          </div>
          <div className="divide-y divide-slate-200">
            {GOALS.slice(2, 4).map((goal) => (
              <div key={goal.number} className="p-5 flex gap-4">
                <div className="font-mono text-xs font-bold text-teal-800 tabular-nums shrink-0 pt-0.5">
                  {goal.number}
                </div>
                <div className="space-y-1">
                  <h4 className="text-xs font-bold text-slate-900">{goal.title}</h4>
                  <p className="text-xs text-slate-600 leading-relaxed">{goal.detail}</p>
                </div>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* 3. 既存ファイルとの役割分担・同期方針 */}
      <section className="bg-white border border-slate-200">
        <div className="px-6 py-4 border-b border-slate-200 flex items-center gap-2">
          <RefreshCw className="w-4 h-4 text-teal-700 shrink-0" />
          <div>
            <h3 className="text-sm font-bold text-slate-900">2. 既存ファイルとの役割分担・データ同期＆移行方針</h3>
            <p className="text-xs text-slate-500 mt-0.5">
              フォルダ単体での扱いやすさや既存 Excel 台帳・設定ファイル資産を壊さず共存させるハイブリッド設計です。
            </p>
          </div>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="bg-slate-50 border-b border-slate-200 text-[11px] font-semibold text-slate-600">
                <th className="py-2.5 px-4 w-52">対象資産</th>
                <th className="py-2.5 px-4 w-52">決定方針</th>
                <th className="py-2.5 px-4">動作・同期フロー</th>
                <th className="py-2.5 px-4 w-72">安全対策・データ保護</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200 text-xs">
              {SYNC_POLICY_ROWS.map((row) => (
                <tr key={row.target} className="hover:bg-slate-50/70 align-top">
                  <td className="py-3 px-4 font-mono text-[11px] font-semibold text-slate-900">
                    {row.target}
                  </td>
                  <td className="py-3 px-4 font-semibold text-teal-800">{row.mode}</td>
                  <td className="py-3 px-4 text-slate-700 leading-relaxed">{row.behavior}</td>
                  <td className="py-3 px-4 text-slate-600 leading-relaxed">{row.protection}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      {/* 4. 全7テーブル詳細スキーマ */}
      <section className="bg-white border border-slate-200">
        <div className="px-6 py-4 border-b border-slate-200 flex flex-col lg:flex-row lg:items-center justify-between gap-3">
          <div className="flex items-start gap-2">
            <Table2 className="w-4 h-4 text-teal-700 shrink-0 mt-0.5" />
            <div>
              <h3 className="text-sm font-bold text-slate-900">
                3. SQLite テーブル詳細設計（全 {DB_TABLES.length} テーブル · {totalColumns} カラム）
              </h3>
              <p className="text-xs text-slate-500 mt-0.5">
                基本4テーブルに加え、モデル名寄せ・送付履歴ログ・写真枚数キャッシュ・定型文テンプレート移行を包含した確定スキーマです。
              </p>
            </div>
          </div>

          <div className="relative w-full lg:w-72 shrink-0">
            <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
            <input
              type="text"
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              placeholder="テーブル名・カラム名・役割で検索..."
              className="w-full pl-8 pr-3 py-1.5 text-xs bg-white border border-slate-300 text-slate-900 placeholder:text-slate-400 focus:outline-none focus:border-slate-900"
            />
          </div>
        </div>

        {/* カテゴリ & 個別テーブル切替バー */}
        <div className="px-6 py-3 border-b border-slate-200 bg-slate-50/60 flex flex-col gap-2.5">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div className="flex flex-wrap items-center gap-1 p-1 bg-slate-200/70">
              {(['すべて', '撮影・フォルダ', 'モデル・名寄せ', '送付・定型文'] as const).map((cat) => (
                <button
                  key={cat}
                  type="button"
                  onClick={() => {
                    setCategoryFilter(cat);
                    setSelectedTableId('ALL');
                  }}
                  className={`px-3 py-1 text-xs font-medium whitespace-nowrap shrink-0 transition-colors ${
                    categoryFilter === cat
                      ? 'bg-white text-slate-900 font-semibold shadow-2xs'
                      : 'text-slate-600 hover:text-slate-900'
                  }`}
                >
                  {cat}
                </button>
              ))}
            </div>

            <div className="text-xs text-slate-500 font-mono tabular-nums">
              表示中: {filteredTables.length} / {DB_TABLES.length} テーブル
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-1">
            <button
              type="button"
              onClick={() => setSelectedTableId('ALL')}
              className={`px-2.5 py-1 text-xs font-mono whitespace-nowrap shrink-0 border transition-colors ${
                selectedTableId === 'ALL'
                  ? 'border-slate-900 bg-slate-900 text-white'
                  : 'border-slate-200 bg-white text-slate-600 hover:text-slate-900'
              }`}
            >
              すべて表示
            </button>
            {DB_TABLES.map((t) => (
              <button
                key={t.id}
                type="button"
                onClick={() => {
                  setCategoryFilter('すべて');
                  setSelectedTableId(t.id);
                }}
                className={`px-2.5 py-1 text-xs font-mono whitespace-nowrap shrink-0 border transition-colors ${
                  selectedTableId === t.id
                    ? 'border-slate-900 bg-slate-900 text-white'
                    : 'border-slate-200 bg-white text-slate-700 hover:text-slate-900'
                }`}
              >
                {t.tableName}
              </button>
            ))}
          </div>
        </div>

        {/* テーブル定義本体 */}
        {filteredTables.length === 0 ? (
          <div className="px-6 py-10 text-center space-y-3">
            <p className="text-xs text-slate-600">
              条件に一致するテーブルまたはカラムが見つかりませんでした。
            </p>
            <button
              type="button"
              onClick={() => {
                setCategoryFilter('すべて');
                setSelectedTableId('ALL');
                setSearchQuery('');
              }}
              className="px-3.5 py-1.5 text-xs font-medium bg-slate-900 text-white hover:bg-slate-800 transition-colors"
            >
              絞り込みをリセット
            </button>
          </div>
        ) : (
          <div className="divide-y divide-slate-200">
            {filteredTables.map((table, idx) => (
              <div key={table.id} className="p-6 space-y-3">
                <div className="flex flex-col md:flex-row md:items-baseline justify-between gap-2">
                  <div className="space-y-1">
                    <div className="flex flex-wrap items-center gap-x-2 gap-y-0.5">
                      <span className="font-mono text-xs font-bold text-slate-400 tabular-nums">
                        {String(idx + 1).padStart(2, '0')}
                      </span>
                      <h4 className="text-sm font-bold font-mono text-slate-900">
                        {table.tableName}
                      </h4>
                      <span className="text-xs font-semibold text-slate-700">
                        （{table.japaneseName}）
                      </span>
                      <span className="text-slate-300" aria-hidden="true">·</span>
                      <span className="text-xs text-slate-500">{table.category}</span>
                      <span className="text-slate-300" aria-hidden="true">·</span>
                      <span className="text-xs font-mono tabular-nums text-slate-500">
                        {table.columns.length} カラム
                      </span>
                    </div>
                    <p className="text-xs text-slate-600 leading-relaxed">{table.summary}</p>
                  </div>

                  <div className="text-[11px] font-mono text-teal-800 whitespace-nowrap shrink-0">
                    {table.relations}
                  </div>
                </div>

                <div className="overflow-x-auto border border-slate-200">
                  <table className="w-full text-left border-collapse">
                    <thead>
                      <tr className="bg-slate-50 border-b border-slate-200 text-[11px] font-semibold text-slate-600">
                        <th className="py-2 px-3.5 w-48">カラム名</th>
                        <th className="py-2 px-3.5 w-28">型</th>
                        <th className="py-2 px-3.5 w-24">制約・索引</th>
                        <th className="py-2 px-3.5">役割・格納内容</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-200 text-xs">
                      {table.columns.map((col) => (
                        <tr key={col.name} className="hover:bg-slate-50/70 align-top">
                          <td className="py-2 px-3.5 font-mono text-[11px] font-semibold text-slate-900">
                            {col.name}
                          </td>
                          <td className="py-2 px-3.5 font-mono text-[11px] text-slate-600">
                            {col.type}
                          </td>
                          <td className="py-2 px-3.5 font-mono text-[11px] text-teal-800">
                            {col.key ?? '—'}
                          </td>
                          <td className="py-2 px-3.5 text-slate-700 leading-relaxed">{col.role}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            ))}
          </div>
        )}
      </section>

      {/* 5. バックアップ・安全制御・保守運用 */}
      <section className="bg-white border border-slate-200">
        <div className="px-6 py-4 border-b border-slate-200 flex items-center gap-2">
          <ShieldCheck className="w-4 h-4 text-teal-700 shrink-0" />
          <div>
            <h3 className="text-sm font-bold text-slate-900">4. バックアップ・ロック耐性・障害保護設計</h3>
            <p className="text-xs text-slate-500 mt-0.5">
              長年の撮影データを安全に守り、外付けHDDの着脱や Excel 同時閲覧でも壊れない運用ルールです。
            </p>
          </div>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-3 divide-y md:divide-y-0 md:divide-x divide-slate-200 text-xs">
          <div className="p-5 space-y-2">
            <div className="flex items-center gap-2 font-bold text-slate-900">
              <HardDrive className="w-4 h-4 text-teal-700 shrink-0" />
              <span>1日1回自動バックアップ（7世代保持）</span>
            </div>
            <p className="text-slate-600 leading-relaxed">
              アプリ起動時に当日分のファイルが無い場合のみ、SQLite Online Backup API で{' '}
              <code className="font-mono text-[11px] text-slate-800">data\db_backups\phototools_YYYYMMDD.db</code>{' '}
              を安全生成。8世代目以降の古いファイルは自動整理します。設定画面から手動バックアップ・復元も実行できます。
            </p>
          </div>

          <div className="p-5 space-y-2">
            <div className="flex items-center gap-2 font-bold text-slate-900">
              <RefreshCw className="w-4 h-4 text-teal-700 shrink-0" />
              <span>WALモード＆Excelロック時リトライ</span>
            </div>
            <p className="text-slate-600 leading-relaxed">
              SQLite 側は <code className="font-mono text-[11px] text-slate-800">PRAGMA journal_mode=WAL</code> と{' '}
              <code className="font-mono text-[11px] text-slate-800">busy_timeout=5000</code> により複数フォーム・単体ギガ便EXE間の同時読み書きを安定化。
              Excel 台帳がロック中の場合は DB 確定後に保留フラグを立て、次回同期で自動追従します。
            </p>
          </div>

          <div className="p-5 space-y-2">
            <div className="flex items-center gap-2 font-bold text-slate-900">
              <ShieldCheck className="w-4 h-4 text-teal-700 shrink-0" />
              <span>外付けドライブ未接続保護＆非破壊移行</span>
            </div>
            <p className="text-slate-600 leading-relaxed">
              長期アーカイブ用ドライブ（J:, L: 等）が一時的に未接続のまま再スキャンしてもレコードを消去せず{' '}
              <code className="font-mono text-[11px] text-slate-800">is_missing=1</code> で保全。
              既存の <code className="font-mono text-[11px] text-slate-800">写真情報.txt</code>・JSON・Excel は削除せず維持します。
            </p>
          </div>
        </div>
      </section>

      {/* 6. 実装再開時のロードマップ（Phase 1〜3 一括実装予定） */}
      <section className="bg-white border border-slate-200">
        <div className="px-6 py-4 border-b border-slate-200 flex flex-col sm:flex-row sm:items-center justify-between gap-2">
          <div className="flex items-center gap-2">
            <Layers className="w-4 h-4 text-teal-700 shrink-0" />
            <div>
              <h3 className="text-sm font-bold text-slate-900">
                5. 実装済みスコープ（Phase 1〜3 全機能一括実装完了）
              </h3>
              <p className="text-xs text-slate-500 mt-0.5">
                以下の3領域すべてを PhotoTools v1.3.0 に組み込み、自動検証テスト（#21〜#23）まで実装済みです。
              </p>
            </div>
          </div>
          <span className="font-mono text-xs text-emerald-700 font-semibold whitespace-nowrap">
            v1.3.0 実装完了
          </span>
        </div>

        <div className="divide-y divide-slate-200">
          {PHASE_ROADMAP.map((item) => (
            <div key={item.phase} className="p-5 grid grid-cols-1 lg:grid-cols-12 gap-4">
              <div className="lg:col-span-4 space-y-1.5">
                <div className="font-mono text-xs font-bold text-emerald-700">{item.phase} · 完了</div>
                <h4 className="text-sm font-bold text-slate-900 leading-snug">{item.title}</h4>
                <p className="text-xs text-slate-600 leading-relaxed">{item.summary}</p>
                <div className="pt-1 font-mono text-[11px] text-slate-500 break-words">
                  実装クラス: {item.targetClasses}
                </div>
              </div>

              <div className="lg:col-span-8">
                <ul className="space-y-1.5 text-xs text-slate-700 leading-relaxed list-disc list-inside">
                  {item.deliverables.map((d) => (
                    <li key={d}>{d}</li>
                  ))}
                </ul>
              </div>
            </div>
          ))}
        </div>
      </section>
    </div>
  );
}
